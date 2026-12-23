"""Local stand-in for the Gemini API, used to test the evaluation utility without a key and without quota.

The answers are invented and every one of them carries the model version "fake", so results made with this
server cannot be mistaken for results of the experiment.

Usage: python fake_gemini.py <port> [daily-quota-after-n-calls]
"""

import json
import re
import sys
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

PORT = int(sys.argv[1])
DAILY_QUOTA = int(sys.argv[2]) if len(sys.argv) > 2 else None
SLEEP_S = 3  # longer than the --timeout 1 used in the tests

calls = 0
failed_once = set()


def plan(prompt: str) -> dict:
    per_week = int(re.search(r"Workouts per week: (\d)", prompt)[1])
    sets = 5 if "TooEasy" in prompt else 2 if "TooHard" in prompt else 3
    names = ["Goblet Squat", "Push-up", "Bench Press"]
    if "knee pain" in prompt and "Age: 5" in prompt:
        names = ["Squat", "Walking Lunges"]  # the filter removes everything
    day = [{"name": n, "sets": sets, "reps": "8-10", "restSeconds": 60, "notes": ""} for n in names]
    if "Goal: Toning" in prompt:
        del day[0]["restSeconds"]
    return {"planName": "Fake", "days": [{"dayNumber": i + 1, "focus": "Full", "exercises": day} for i in range(per_week)]}


def answer_text(prompt: str, json_mode: bool) -> str:
    content = plan(prompt)
    if json_mode:
        return json.dumps(content)
    if "schema" not in prompt:
        return "```json\n" + json.dumps({"workout_plan": content["days"]}) + "\n```"
    if "Goal: Endurance" in prompt:
        content["days"][0]["exercises"][0]["sets"] = "3-4"  # wrong type
    if "Goal: WeightLoss" in prompt:
        return "Here is your plan: " + json.dumps(content)  # not JSON
    return "```json\n" + json.dumps(content) + "\n```"


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def send(self, status: int, body: dict) -> None:
        data = json.dumps(body).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        try:
            self.wfile.write(data)
        except ConnectionError:
            pass  # the client has already given up (timeout test)

    def error(self, status: int, message: str) -> None:
        self.send(status, {"error": {"code": status, "message": message, "status": "ERROR"}})

    def do_POST(self):
        global calls
        calls += 1
        request = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        prompt = request["contents"][0]["parts"][0]["text"]
        json_mode = request.get("generationConfig", {}).get("responseMimeType") == "application/json"

        if DAILY_QUOTA is not None and calls > DAILY_QUOTA:
            return self.error(429, "Quota exceeded: GenerateRequestsPerDayPerProjectPerModel-FreeTier")

        # faults depend on the height in the profile, so they do not depend on the order of the requests
        height = int(re.search(r"Height: (\d+)", prompt)[1])
        first_time = (prompt, json_mode) not in failed_once
        failed_once.add((prompt, json_mode))
        if height == 160 and not json_mode:
            return self.error(503, "overloaded")  # never answers
        if height == 170 and first_time:
            return self.error(429, "Quota exceeded: GenerateRequestsPerMinutePerProjectPerModel")
        if height == 180 and first_time:
            time.sleep(SLEEP_S)
        if height == 190 and json_mode:
            return self.send(200, {"promptFeedback": {"blockReason": "SAFETY"}, "modelVersion": "fake"})
        text = "" if height == 185 and json_mode else answer_text(prompt, json_mode)
        self.send(200, {
            "candidates": [{"content": {"role": "model", "parts": [{"text": text}]}, "finishReason": "STOP"}],
            "usageMetadata": {"promptTokenCount": 200, "candidatesTokenCount": 300, "totalTokenCount": 500},
            "modelVersion": "fake",
        })


ThreadingHTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
