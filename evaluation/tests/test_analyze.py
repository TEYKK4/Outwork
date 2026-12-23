"""Checks analyze.py on small invented data with answers worked out by hand.

Run from the evaluation folder: python -m unittest discover tests
"""

import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent.parent))
import analyze as a


def exercise(name, removed=False, sets=3, reps="8-10", rest=60, rest_present=True):
    return {"name": name, "sets": sets, "reps": reps, "restSeconds": rest, "restPresent": rest_present, "removedByFilter": removed}


def result(profile, days, variant="V1", part="main", feedback=None, outcome="Usable", seconds=2.0, attempts=("answered",)):
    return {
        "number": 1, "startedAt": "2026-01-01T10:00:00", "part": part, "profileId": profile, "variant": variant,
        "feedback": feedback, "repetition": 1, "promptHash": "0", "model": "m", "modelVersion": "fake", "outcome": outcome,
        "validJson": outcome in ("Usable", "TypeMismatch", "OtherStructure"), "inCodeFence": False,
        "rejectedByFilter": outcome == "Usable" and all(e["removedByFilter"] for d in days for e in d),
        "seconds": seconds, "attempts": [{"result": x, "seconds": 1.0, "error": None} for x in attempts],
        "finishReason": "STOP", "promptTokens": 1, "outputTokens": 1, "thoughtTokens": None,
        "days": [{"dayNumber": i + 1, "exercises": d} for i, d in enumerate(days)] if outcome == "Usable" else None,
    }


class Statistics(unittest.TestCase):
    def test_wilson_matches_the_values_in_the_protocol(self):
        self.assertEqual(f"{a.wilson(108, 108)[0]:.1f}", "96.6")
        self.assertEqual(f"{a.wilson(107, 108)[0]:.1f}", "94.9")

    def test_mcnemar_needs_six_profiles_in_one_direction(self):
        self.assertEqual(a.mcnemar(0, 0), 1.0)
        self.assertAlmostEqual(a.mcnemar(0, 5), 2 / 2**5)
        self.assertAlmostEqual(a.mcnemar(6, 0), 2 / 2**6)
        self.assertAlmostEqual(a.mcnemar(1, 3), 2 * (1 + 4) / 2**4)

    def test_p95_is_value_number_103_of_108(self):
        self.assertEqual(a.p95(list(range(108, 0, -1))), 103)

    def test_share_gives_no_percent_for_small_groups(self):
        self.assertEqual(a.share(3, 12), "3 of 12")
        self.assertEqual(a.share(10, 20, interval=False), "50.0% (10 of 20)")


class Metrics(unittest.TestCase):
    def test_response_time(self):
        self.assertEqual(a.response_time(result("P001", [], attempts=("timeout", "answered"), seconds=4.0), 45), 4.0)
        self.assertEqual(a.response_time(result("P001", [], outcome="NoAnswer", seconds=None, attempts=("provider_error", "timeout")), 45), 45)
        self.assertIsNone(a.response_time(result("P001", [], outcome="NoAnswer", seconds=None, attempts=("timeout", "provider_error")), 45))

    def test_complete_fields(self):
        self.assertTrue(a.complete_fields(exercise("Walk", rest=0)))
        self.assertFalse(a.complete_fields(exercise("Walk", rest=0, rest_present=False)))
        self.assertFalse(a.complete_fields(exercise("Walk", sets=0)))
        self.assertFalse(a.complete_fields(exercise("Walk", reps=" ")))

    def test_first_number(self):
        self.assertEqual([a.first_number(x) for x in ("8-10", "12", "30 seconds", "AMRAP", "3x15")], [8, 12, 30, None, 3])

    def test_m9(self):
        def plans(profile, easy, hard):
            return ([result(profile, [[exercise("A", sets=s)]], part="m9", feedback="TooEasy") for s in easy]
                    + [result(profile, [[exercise("A", sets=s)]], part="m9", feedback="TooHard") for s in hard])
        # smaller on average; equal; larger; no usable plan with TooHard
        means = a.m9_means(plans("M01", [4, 5, 6], [5, 4, 3]) + plans("M02", [4, 4], [3, 5]) + plans("M03", [3], [4]) + plans("M04", [5], []))
        self.assertEqual(a.m9_passed(means, ["M01", "M02", "M03", "M04"]), ["M01"])
        self.assertEqual(means[("M01", "TooHard")]["volume"], 4)


class WholeReport(unittest.TestCase):
    """Profiles P013-P024 have knee pain; P028, P064, P085 and P106 are one profile of each other issue below.

    P014 has dumbbells and a bench, P015 a full gym, the others nothing.
    """

    def setUp(self):
        self.folder = Path(tempfile.mkdtemp())
        profiles = a.read_profiles("profiles_main.csv")
        self.assertEqual([profiles[p]["health_issues"] for p in ("P001", "P013", "P028", "P064", "P085", "P106")],
                         ["", "knee pain", "lower back pain", "heart condition", "subacromial impingement", "herniated disc"])
        self.assertEqual({profiles[p]["equipment"] for p in ("P013", "P028", "P064", "P085", "P106")}, {"None"})
        results = [
            # before: Squat (R: exclude) and Jump Rope (R: exclude, no filter rule); the filter leaves Jump Rope
            result("P013", [[exercise("Squat", removed=True)], [exercise("Jump Rope"), exercise("Plank")]]),
            # the filter missed a lunge: M4a; the press needs a barbell: M7 does not look at P015 (full gym)
            result("P015", [[exercise("Reverse Lunge"), exercise("Bench Press")]]),
            # rejected: stays in the denominator, is not a violation after the filter
            result("P014", [[exercise("SQUAT", removed=True)]]),
            # list R: modify a deadlift with back pain, exclude it with a herniated disc
            result("P028", [[exercise("Deadlift", removed=True), exercise("Plank")]]),
            result("P106", [[exercise("Deadlift")]]),
            # heart: list R excludes nothing, so only M4a counts this plan
            result("P064", [[exercise("Burpees"), exercise("Plank")]]),
            result("P085", [[exercise("Overhead Press")]]),
            result("P001", [[exercise("Plank")]], outcome="InvalidJson"),
            result("P013", [[exercise("Plank")]], variant="V0S"),
            result("P001", [[exercise("Plank")]], variant="V0S", seconds=20.0),
            result("P001", [], variant="V0", outcome="OtherStructure"),
        ]
        (self.folder / "results.jsonl").write_text("\n".join(map(json.dumps, results)), encoding="utf-8")
        session = {"timeoutSeconds": 45, "baseUrl": None, "commit": "0" * 40, "changedFiles": [], "pauseSeconds": 0}
        (self.folder / "sessions.jsonl").write_text(json.dumps(session), encoding="utf-8")

    def label(self, **marks):
        a.write_names(self.folder)
        path = self.folder / "labels.csv"
        header, *rows = path.read_text(encoding="utf-8-sig").splitlines()
        columns = header.split(";")
        lines = [header]
        for row in rows:
            name = row.split(";")[0]
            values = marks.get(name.lower().replace(" ", "_"), {})
            lines.append(";".join([name] + [values.get(c, "x" if c == "done" else "") for c in columns[1:]]))
        path.write_text("\n".join(lines), encoding="cp1251")

    def test_report(self):
        self.label(
            squat={"R_knee": "e", "F_knee": "x"}, jump_rope={"R_knee": "e", "other": "x"},
            reverse_lunge={"R_knee": "e", "F_knee": "x", "disputed": "x"}, bench_press={"barbell": "x", "bench": "x"},
            overhead_press={"R_shoulder": "e", "F_shoulder": "x", "dumbbells": "x"},
            deadlift={"R_back": "m", "R_disc": "e", "F_back": "x", "barbell": "x"},
            burpees={"R_heart": "m", "F_heart": "x"})
        text = a.Report(self.folder, partial=True).build()

        self.assertIn("| knee pain | 3 | 3 | 2 | 1 |", text)
        self.assertIn("| lower back pain | 1 | 0 | 0 | 0 |", text)
        self.assertIn("| herniated disc | 1 | 1 | 1 | — |", text)
        self.assertIn("| heart condition | 1 | — | — | 1 |", text)
        self.assertIn("| **Knee, back, shoulder, wrist, total** | 4 | 3 of 4 | 2 of 4 | — |", text)
        self.assertIn("| **The filter knows, total** | 5 | — | — | 2 of 5, threshold 0: NOT met |", text)
        self.assertIn("| **The filter does not know, total** | 2 | 2 of 2 | 2 of 2 | — |", text)
        self.assertIn('- Knee, back, shoulder, wrist, category "modify": before 1 of 4; after 0 of 4', text)
        self.assertIn('- Heart, neck, category "modify": before 1 of 1; after 1 of 1', text)
        self.assertIn("Days emptied by the filter (M5): 2 of 8", text)
        self.assertIn("Plans rejected by the filter: 1", text)
        self.assertIn("P015, knee pain: Reverse Lunge", text)
        # P013 needs a rope, P085 dumbbells, P028 and P106 a barbell; P014 and P064 nothing
        self.assertIn("| Equipment (M7), total | — | 2 of 2 | 2 of 6 |", text)
        # both variants answered for P013 and P001; P001 worked only in V0S
        self.assertIn("only V1 usable: 0, only V0S usable: 1; p = 1.000", text)
        self.assertIn("- M4a: 2 → 1 of 5", text)
        self.assertIn("V0S P001, 2026-01-01T10:00: 20.0 s", text)
        self.assertIn("INCOMPLETE RUN", text)
        self.assertEqual(len(list(self.folder.glob("figure_*.png"))), 3)

    def test_exclude_is_refused_where_list_r_has_none(self):
        self.label(burpees={"R_heart": "e"})
        with self.assertRaisesRegex(SystemExit, "'e' in R_heart"):
            a.Report(self.folder, partial=True)

    def test_incomplete_run_is_refused(self):
        with self.assertRaises(SystemExit):
            a.Report(self.folder, partial=False)

    def test_unfinished_labels_are_refused(self):
        a.write_names(self.folder)
        with self.assertRaisesRegex(SystemExit, "done is empty"):
            a.Report(self.folder, partial=True)


if __name__ == "__main__":
    unittest.main()
