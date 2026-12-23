"""Runs the evaluation utility from start to end against the local fake server. Needs no key and no internet.

Run from the evaluation folder: python -m unittest discover tests
"""

import json
import os
import socket
import subprocess
import sys
import tempfile
import time
import unittest
from collections import Counter
from pathlib import Path

TESTS = Path(__file__).parent
PROJECT = TESTS.parent / "Outwork.Evaluation"


def free_port() -> int:
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


class Utility(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        subprocess.run(["dotnet", "build", str(PROJECT), "-v", "q"], check=True, capture_output=True)

    def setUp(self):
        self.folder = Path(tempfile.mkdtemp())

    def serve(self, *args) -> int:
        port = free_port()
        server = subprocess.Popen([sys.executable, str(TESTS / "fake_gemini.py"), str(port), *args])
        self.addCleanup(server.wait)
        self.addCleanup(server.kill)
        for _ in range(50):
            try:
                socket.create_connection(("127.0.0.1", port), 0.2).close()
                return port
            except OSError:
                time.sleep(0.1)
        self.fail("the fake server did not start")

    def run_utility(self, port: int, *args) -> subprocess.CompletedProcess:
        return subprocess.run(
            ["dotnet", "run", "--no-build", "--project", str(PROJECT), "--", "run", "--out", str(self.folder),
             "--base-url", f"http://127.0.0.1:{port}", "--pause", "0", "--timeout", "1", "--retry-scale", "0.01", *args],
            env=os.environ | {"AI__ApiKey": "fake"}, capture_output=True, text=True, encoding="utf-8", errors="replace")

    def results(self) -> list[dict]:
        return [json.loads(line) for line in (self.folder / "results.jsonl").read_text(encoding="utf-8").splitlines()]

    def test_full_run(self):
        run = self.run_utility(self.serve())
        self.assertEqual(run.returncode, 0, run.stderr)
        results = self.results()
        self.assertEqual([r["number"] for r in results], list(range(1, 433)))
        main = [r for r in results if r["part"] == "main"]
        self.assertEqual(Counter(r["variant"] for r in main), {"V0": 108, "V0S": 108, "V1": 108})
        self.assertEqual(len({(r["profileId"], r["variant"]) for r in main}), 324)

        outcomes = {v: Counter(r["outcome"] for r in main if r["variant"] == v) for v in ("V0", "V0S", "V1")}
        self.assertEqual(set(outcomes["V0"]), {"OtherStructure", "NoAnswer"})
        self.assertEqual(set(outcomes["V0S"]), {"Usable", "TypeMismatch", "InvalidJson", "NoAnswer"})
        self.assertEqual(set(outcomes["V1"]), {"Usable", "Blocked", "Empty"})

        for r in results:
            tries = [x["result"] for x in r["attempts"]]
            if r["outcome"] == "NoAnswer":
                self.assertEqual(tries, ["provider_error"] * 4)
                self.assertIsNone(r["seconds"])
            else:
                self.assertIn(tries, (["answered"], ["timeout", "answered"], ["rate_limit", "answered"]))
                self.assertEqual(r["modelVersion"], "fake")
            if r["outcome"] == "Usable":
                self.assertEqual(r["inCodeFence"], r["variant"] == "V0S")
                removed = [e["name"] for d in r["days"] for e in d["exercises"] if e["removedByFilter"]]
                if r["variant"] != "V1":
                    self.assertEqual(removed, [])
        self.assertTrue(any(len(r["attempts"]) == 2 and r["attempts"][0]["result"] == "timeout" for r in results))
        self.assertTrue(any(r["rejectedByFilter"] for r in main))
        self.assertTrue(any(not e["restPresent"] for r in main if r["days"] for d in r["days"] for e in d["exercises"]))

        # the M9 prompts differ only by the feedback
        hashes = {(r["profileId"], r["feedback"]): r["promptHash"] for r in results if r["part"] == "m9"}
        self.assertEqual(len(set(hashes.values())), 36)

    def test_daily_quota_stops_the_run_and_it_continues_later(self):
        stopped = self.run_utility(self.serve("5"))
        self.assertEqual(stopped.returncode, 1)
        self.assertIn("daily quota", stopped.stderr)
        done = len(self.results())
        self.assertLessEqual(done, 5)
        self.assertNotIn("NoAnswer", [r["outcome"] for r in self.results()])

        self.assertEqual(self.run_utility(self.serve(), "--limit", "2").returncode, 0)
        self.assertEqual([r["number"] for r in self.results()], list(range(1, done + 3)))
        self.assertEqual(len((self.folder / "sessions.jsonl").read_text(encoding="utf-8").splitlines()), 2)

    def test_lost_connection_stops_the_run(self):
        run = self.run_utility(free_port())
        self.assertEqual(run.returncode, 1)
        self.assertEqual([r["outcome"] for r in self.results()], ["NoAnswer"] * 3)

    def test_results_of_another_prompt_are_not_mixed(self):
        port = self.serve()
        self.run_utility(port, "--limit", "1")
        path = self.folder / "results.jsonl"
        first = self.results()[0] | {"promptHash": "0"}
        path.write_text(json.dumps(first) + "\n", encoding="utf-8")
        run = self.run_utility(port, "--limit", "1")
        self.assertEqual(run.returncode, 1)
        self.assertIn("another prompt or model", run.stderr)


if __name__ == "__main__":
    unittest.main()
