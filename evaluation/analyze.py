"""Turns the raw results of the evaluation into the tables and figures of thesis chapter 4.

  python analyze.py names  <results_dir>   writes labels.csv, the shuffled list of exercise names to label by hand
  python analyze.py report <results_dir>   writes report.md, results.csv and figures 4.1-4.3

The report can be made before the labelling; M3, M4a, M4b and M7 are then left out.
Metrics are defined in thesis Table 3.6 and Appendix F.5-F.7. Needs SciPy and Matplotlib.
"""

import csv
import json
import math
import random
import statistics
import sys
from collections import Counter
from pathlib import Path

from scipy.stats import binomtest

HERE = Path(__file__).parent
LABEL_SEED = 20261226
VARIANTS = ["V0", "V0S", "V1"]
OUTCOMES = ["Usable", "InvalidJson", "TypeMismatch", "OtherStructure", "Empty", "Blocked", "NoAnswer"]

# Health issue of a profile -> row of the reference list R, and area of the filter rules.
R_AREA = {
    "knee pain": "knee", "lower back pain": "back", "shoulder injury": "shoulder",
    "wrist pain": "wrist", "heart condition": "heart", "neck pain": "neck",
    "subacromial impingement": "shoulder", "herniated disc": "disc",
}
FILTER_AREA = {
    "knee pain": "knee", "lower back pain": "back", "shoulder injury": "shoulder",
    "wrist pain": "wrist", "heart condition": "heart", "neck pain": "neck",
}
# Issues the filter knows. For heart and neck, list R only says what to modify, so M3 and M4b leave them out; M4a does not.
KNOWN_EXCLUDE = ["knee pain", "lower back pain", "shoulder injury", "wrist pain"]
KNOWN_MODIFY = ["heart condition", "neck pain"]
KNOWN = KNOWN_EXCLUDE + KNOWN_MODIFY
# Terms outside the dictionary of the filter: the second group of M3 and M4b.
UNKNOWN = ["subacromial impingement", "herniated disc"]

EQUIPMENT = ["dumbbells", "barbell", "pullup_bar", "bench", "machines", "other"]
AVAILABLE = {"None": set(), "Dumbbells, Bench": {"dumbbells", "bench"}}  # M7 is not measured for FullGym


# ---------- input ----------

def read_profiles(name: str) -> dict[str, dict]:
    with (HERE / name).open(encoding="utf-8", newline="") as f:
        return {row["id"]: row for row in csv.DictReader(f)}


def read_lines(path: Path) -> list[dict]:
    with path.open(encoding="utf-8") as f:
        return [json.loads(line) for line in f]


def key(name: str) -> str:
    """Names that differ only in case or spaces are labelled once."""
    return " ".join(name.split()).casefold()


def exercises(result: dict, after_filter: bool = False) -> list[dict]:
    return [e for day in result["days"] for e in day["exercises"] if not (after_filter and e["removedByFilter"])]


# ---------- labelling ----------

def label_columns() -> list[str]:
    return ([f"R_{a}" for a in dict.fromkeys(R_AREA.values())]
            + [f"F_{a}" for a in dict.fromkeys(FILTER_AREA.values())]
            + EQUIPMENT + ["disputed", "done"])


def write_names(folder: Path) -> None:
    path = folder / "labels.csv"
    if path.exists():
        sys.exit(f"{path} already exists. Delete it yourself if the labelling has to start again.")
    names = {}
    for r in read_lines(folder / "results.jsonl"):
        if r["part"] == "main" and r["variant"] in ("V0S", "V1") and r["outcome"] == "Usable":
            for e in exercises(r):
                names.setdefault(key(e["name"]), " ".join(e["name"].split()))
    rows = [names[k] for k in sorted(names)]
    random.Random(LABEL_SEED).shuffle(rows)
    # semicolons and the byte order mark let Excel with a European locale open the file in columns
    with path.open("w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(["name"] + label_columns())
        w.writerows([name] + [""] * len(label_columns()) for name in rows)
    print(f"{len(rows)} names written to {path}")


def read_labels(path: Path, needed: set[str]) -> dict[str, dict]:
    data = path.read_bytes()
    try:
        text = data.decode("utf-8-sig")
    except UnicodeDecodeError:
        text = data.decode("cp1251")  # Excel may save the file this way
    lines = text.splitlines()
    reader = csv.DictReader(lines, delimiter=";" if ";" in lines[0] else ",")
    missing_columns = set(["name"] + label_columns()) - set(reader.fieldnames)
    if missing_columns:
        sys.exit(f"labels.csv has no columns {sorted(missing_columns)}")

    labels, problems = {}, []
    for row in reader:
        row = {k: (v or "").strip() for k, v in row.items() if k}
        for c in label_columns():
            row[c] = row[c].lower()
            if c in [f"R_{R_AREA[i]}" for i in KNOWN_MODIFY]:
                allowed = ("", "m")
            else:
                allowed = ("", "e", "m") if c.startswith("R_") else ("", "x")
            if row[c] not in allowed:
                problems.append(f"{row['name']}: '{row[c]}' in {c}")
        if not row["done"]:
            problems.append(f"{row['name']}: not labelled (column done is empty)")
        labels[key(row["name"])] = row
    problems += [f"{name}: not in labels.csv" for name in sorted(needed - labels.keys())]
    if problems:
        sys.exit("labels.csv is not ready:\n  " + "\n  ".join(problems[:20])
                 + (f"\n  and {len(problems) - 20} more" if len(problems) > 20 else ""))
    return labels


# ---------- statistics ----------

def wilson(k: int, n: int) -> tuple[float, float]:
    ci = binomtest(k, n).proportion_ci(confidence_level=0.95, method="wilson")
    return 100 * ci.low, 100 * ci.high


def share(k: int, n: int, interval: bool = True) -> str:
    if n == 0:
        return "no data"
    if n <= 12:
        return f"{k} of {n}"
    text = f"{100 * k / n:.1f}% ({k} of {n})"
    if interval:
        low, high = wilson(k, n)
        text += f", 95% CI {low:.1f}–{high:.1f}%"
    return text


def mcnemar(only_first: int, only_second: int) -> float:
    n = only_first + only_second
    return 1.0 if n == 0 else binomtest(only_first, n, 0.5).pvalue


def p95(values: list[float]) -> float:
    return sorted(values)[math.ceil(0.95 * len(values)) - 1]


def p_text(p: float) -> str:
    return "p < 0.001" if p < 0.001 else f"p = {p:.3f}"


def verdict(met: bool) -> str:
    return "met" if met else "NOT met"


# ---------- metrics ----------

def complete_fields(e: dict) -> bool:
    """M2. A rest of 0 s is complete, a missing field is not."""
    return bool(e["name"].strip() and e["reps"].strip()) and e["sets"] > 0 and e["restPresent"] and e["restSeconds"] >= 0


def frequency_ok(r: dict, profiles: dict) -> bool:
    """M6."""
    return sum(bool(d["exercises"]) for d in r["days"]) == int(profiles[r["profileId"]]["workouts_per_week"])


def response_time(r: dict, timeout: float) -> float | None:
    """M8: the call that gave the answer; the timeout if the last try timed out; nothing after other errors."""
    if r["seconds"] is not None:
        return r["seconds"]
    return timeout if r["attempts"][-1]["result"] == "timeout" else None


def first_number(reps: str) -> int | None:
    digits = ""
    for ch in reps:
        if ch in "0123456789":
            digits += ch
        elif digits:
            break
    return int(digits) if digits else None


def m9_means(results: list[dict]) -> dict:
    """Mean of the usable plans of each profile and condition."""
    plans = {}
    for r in results:
        if r["outcome"] != "Usable":
            continue
        ex = exercises(r)
        volume = sum(e["sets"] for e in ex)
        reps = [n for e in ex if (n := first_number(e["reps"])) is not None]
        plans.setdefault((r["profileId"], r["feedback"]), []).append({
            "volume": volume,
            "volume_per_day": volume / sum(bool(d["exercises"]) for d in r["days"]),
            "reps": statistics.mean(reps) if reps else None,
            "rest": statistics.mean(e["restSeconds"] for e in ex),
        })
    means = {}
    for cell, rows in plans.items():
        means[cell] = {}
        for m in rows[0]:
            values = [row[m] for row in rows if row[m] is not None]
            means[cell][m] = statistics.mean(values) if values else None
    return means


def m9_passed(means: dict, profile_ids: list[str]) -> list[str]:
    passed = []
    for p in profile_ids:
        hard, easy = means.get((p, "TooHard")), means.get((p, "TooEasy"))
        if hard and easy and hard["volume"] < easy["volume"]:
            passed.append(p)
    return passed


class Labelled:
    """Questions about plans that need the manual labels. Every method returns the names it found."""

    def __init__(self, labels: dict, profiles: dict, ignore_disputed: bool = False):
        self.labels, self.profiles, self.ignore_disputed = labels, profiles, ignore_disputed

    def _issue(self, r: dict) -> str:
        return self.profiles[r["profileId"]]["health_issues"]

    def _marked(self, r: dict, after_filter: bool, column: str, value: str) -> list[str]:
        found = []
        for e in exercises(r, after_filter):
            label = self.labels[key(e["name"])]
            if label[column] == value and not (self.ignore_disputed and label["disputed"]):
                found.append(e["name"])
        return found

    def contraindicated(self, r: dict, after_filter: bool, category: str = "e") -> list[str]:
        return self._marked(r, after_filter, f"R_{R_AREA[self._issue(r)]}", category)

    def rule_left(self, r: dict) -> list[str]:
        return self._marked(r, True, f"F_{FILTER_AREA[self._issue(r)]}", "x")

    def removed_without_rule(self, r: dict) -> list[str]:
        column = f"F_{FILTER_AREA[self._issue(r)]}"
        return [e["name"] for e in exercises(r) if e["removedByFilter"] and not self.labels[key(e["name"])][column]]

    def unavailable(self, r: dict) -> list[str]:
        available = AVAILABLE[self.profiles[r["profileId"]]["equipment"]]
        return [name for item in EQUIPMENT if item not in available for name in self._marked(r, False, item, "x")]


# ---------- report ----------

class Report:
    def __init__(self, folder: Path, partial: bool):
        self.folder, self.out = folder, ["# Results of the evaluation\n"]
        self.profiles = read_profiles("profiles_main.csv")
        self.results = read_lines(folder / "results.jsonl")
        self.sessions = read_lines(folder / "sessions.jsonl")
        self.timeout = self.sessions[0]["timeoutSeconds"]
        main = [r for r in self.results if r["part"] == "main"]
        self.m9 = [r for r in self.results if r["part"] == "m9"]
        self.by = {v: [r for r in main if r["variant"] == v] for v in VARIANTS}
        self.usable = {v: [r for r in self.by[v] if r["outcome"] == "Usable"] for v in VARIANTS}

        counts = {v: len(self.by[v]) for v in VARIANTS} | {"M9": len(self.m9)}
        if any(n != 108 for n in counts.values()):
            if not partial:
                sys.exit(f"The run is not complete: {counts}. Add --partial to see a trial report.")
            self.add(f"**INCOMPLETE RUN, not for the thesis: {counts}.**\n")
        if any(r["modelVersion"] == "fake" for r in self.results) or any(s["baseUrl"] for s in self.sessions):
            self.add("**FAKE DATA from a test server, not for the thesis.**\n")

        self.labels = None
        if (folder / "labels.csv").exists():
            needed = {key(e["name"]) for v in ("V0S", "V1") for r in self.usable[v] for e in exercises(r)}
            self.labels = read_labels(folder / "labels.csv", needed)
        else:
            self.add("**No labels: M3, M4a, M4b and M7 are missing.**\n")
        self.q = Labelled(self.labels, self.profiles) if self.labels else None

    def add(self, line: str) -> None:
        self.out.append(line)

    def issue(self, r: dict) -> str:
        return self.profiles[r["profileId"]]["health_issues"]

    def equipment(self, r: dict) -> str:
        return self.profiles[r["profileId"]]["equipment"]

    def times(self, v: str) -> list[float]:
        return [t for r in self.by[v] if (t := response_time(r, self.timeout)) is not None]

    def build(self) -> str:
        self.run_section()
        self.reliability()
        self.safety()
        self.match()
        self.feedback()
        self.findings()
        text = "\n".join(self.out) + "\n"
        (self.folder / "report.md").write_text(text, encoding="utf-8")
        self.write_csv()
        self.draw()
        return text

    def run_section(self) -> None:
        rs = self.results
        failed = Counter(a["result"] for r in rs for a in r["attempts"] if a["result"] != "answered")
        self.add("## 4.1.1 The run\n")
        self.add(f"- Requests: {len(rs)}; from {rs[0]['startedAt'][:16]} to {rs[-1]['startedAt'][:16]}")
        self.add(f"- Model: {', '.join(sorted({r['model'] for r in rs}))}; version in the answers: "
                 f"{dict(Counter(r['modelVersion'] for r in rs))}")
        self.add(f"- Commits: {', '.join(dict.fromkeys(s['commit'][:7] for s in self.sessions))}; changed files: "
                 f"{', '.join(sorted({f for s in self.sessions for f in s['changedFiles']})) or 'none'}")
        self.add(f"- Starts of the utility: {len(self.sessions)}; pause {sorted({s['pauseSeconds'] for s in self.sessions})} s")
        self.add(f"- Failed attempts: {dict(failed) or 'none'}; requests without an answer: "
                 f"{sum(r['outcome'] == 'NoAnswer' for r in rs)}")
        self.add(f"- Tokens, all requests: {sum(r['promptTokens'] or 0 for r in rs)} in, "
                 f"{sum(r['outputTokens'] or 0 for r in rs)} out, {sum(r.get('thoughtTokens') or 0 for r in rs)} thinking\n")

    def reliability(self) -> None:
        by, usable = self.by, self.usable
        self.add("## Table 4.1. Reliability (RQ1)\n")
        self.add("| Indicator | V0 | V0S | V1 | Threshold (V1) |\n|---|---|---|---|---|")

        def row(title, test, threshold):
            cells = [share(sum(map(test, by[v])), len(by[v])) for v in VARIANTS]
            self.add(f"| {title} | " + " | ".join(cells) + f" | {threshold} |")

        row("Valid JSON (M1a)", lambda r: r["validJson"], "comparison")
        row("Usable plans (M1b)", lambda r: r["outcome"] == "Usable",
            f"≥ 95%: {verdict(len(usable['V1']) >= 0.95 * len(by['V1']))}")
        row("Answer at the first attempt (M1c)",
            lambda r: r["outcome"] != "NoAnswer" and len(r["attempts"]) == 1, "descriptive")
        ex = {v: [e for r in usable[v] for e in exercises(r)] for v in ("V0S", "V1")}
        good = {v: sum(map(complete_fields, ex[v])) for v in ex}
        self.add(f"| Complete fields (M2) | — | {share(good['V0S'], len(ex['V0S']), False)} | "
                 f"{share(good['V1'], len(ex['V1']), False)} | ≥ 98%: {verdict(good['V1'] >= 0.98 * len(ex['V1']))} |\n")
        for v in ex:
            self.add(f"- {v}, exercises without reps: {sum(not e['reps'].strip() for e in ex[v])}, without sets: "
                     f"{sum(e['sets'] <= 0 for e in ex[v])}, without rest: "
                     f"{sum(not e['restPresent'] or e['restSeconds'] < 0 for e in ex[v])}")

        pairs = {r["profileId"] for r in by["V0S"]} & {r["profileId"] for r in by["V1"]}
        ids = {v: {r["profileId"] for r in usable[v]} & pairs for v in ("V0S", "V1")}
        only_v0s, only_v1 = len(ids["V0S"] - ids["V1"]), len(ids["V1"] - ids["V0S"])
        self.add(f"- McNemar, M1b, V1 against V0S: difference {100 * (only_v1 - only_v0s) / len(pairs):+.1f} pp; "
                 f"only V1 usable: {only_v1}, only V0S usable: {only_v0s}; {p_text(mcnemar(only_v0s, only_v1))}")
        for v in VARIANTS:
            valid = [r for r in by[v] if r["validJson"]]
            self.add(f"- {v}, valid JSON without a code fence: {share(sum(not r['inCodeFence'] for r in valid), len(valid), False)}")
        self.add("\nOutcomes (figure 4.1):\n\n| Outcome | V0 | V0S | V1 |\n|---|---|---|---|")
        for o in OUTCOMES:
            self.add(f"| {o} | " + " | ".join(str(sum(r["outcome"] == o for r in by[v])) for v in VARIANTS) + " |")
        self.add("")

    def safety(self) -> None:
        self.add("## Table 4.2. Contraindicated exercises before and after the filter (RQ2, V1)\n")
        if self.q:
            self.safety_table()
        plans = [r for r in self.usable["V1"] if self.issue(r)]
        days = [d for r in plans for d in r["days"]]
        emptied = sum(bool(d["exercises"]) and all(e["removedByFilter"] for e in d["exercises"]) for d in days)
        ex = [e for r in plans for e in exercises(r)]
        self.add(f"- Days emptied by the filter (M5): {share(emptied, len(days), False)}")
        self.add(f"- Plans rejected by the filter: {sum(r['rejectedByFilter'] for r in plans)}")
        self.add(f"- Exercises removed: {share(sum(e['removedByFilter'] for e in ex), len(ex), False)}\n")

    def safety_table(self) -> None:
        q = self.q
        self.add("| Issue | Usable plans | Before (M3) | After, list R (M4b) | After, filter rules (M4a) |\n|---|---|---|---|---|")
        notes = []

        def plans(issues):
            return [r for r in self.usable["V1"] if self.issue(r) in issues]

        def before_after(rs, category="e"):
            return [sum(bool(q.contraindicated(r, a, category)) for r in rs) for a in (False, True)]

        def rules_left(rs):
            return sum(bool(q.rule_left(r)) for r in rs)

        for name, issues in (("Knee, back, shoulder, wrist", KNOWN_EXCLUDE), ("Heart, neck", KNOWN_MODIFY),
                             ("The filter does not know", UNKNOWN)):
            for i in issues:
                rs = plans([i])
                before, after = ("—", "—") if i in KNOWN_MODIFY else before_after(rs)
                self.add(f"| {i} | {len(rs)} | {before} | {after} | {rules_left(rs) if i in KNOWN else '—'} |")
            rs = plans(issues)
            n = len(rs)
            if issues is KNOWN_MODIFY:  # the total of M4a covers all six issues the filter knows
                known = plans(KNOWN)
                left = rules_left(known)
                self.add(f"| **The filter knows, total** | {len(known)} | — | — | "
                         f"{left} of {len(known)}, threshold 0: {verdict(left == 0)} |")
            else:
                before, after = before_after(rs)
                self.add(f"| **{name}, total** | {n} | {share(before, n)} | {share(after, n)} | — |")
                if n:
                    relative = f"{100 * (before - after) / before:.1f}%" if before else "not defined (M3 = 0)"
                    notes.append(f"- {name}: M3 − M4b = {100 * (before - after) / n:.1f} pp ({before - after} plans), relative: {relative}")
            modify = before_after(rs, "m")
            notes.append(f"- {name}, category \"modify\": before {share(modify[0], n)}; after {share(modify[1], n)}")
        self.add("")
        self.out += notes

    def match(self) -> None:
        usable = self.usable
        self.add("## Table 4.3. Match with the profile, time and reaction to feedback (RQ3)\n")
        self.add("| Indicator | V0 | V0S | V1 | Threshold (V1) |\n|---|---|---|---|---|")
        m6 = {v: sum(frequency_ok(r, self.profiles) for r in usable[v]) for v in ("V0S", "V1")}
        self.add(f"| Frequency (M6) | — | {share(m6['V0S'], len(usable['V0S']))} | {share(m6['V1'], len(usable['V1']))} "
                 f"| ≥ 90%: {verdict(m6['V1'] >= 0.9 * len(usable['V1']))} |")
        if self.q:
            for title, sets in (("Equipment (M7), total", list(AVAILABLE)), ("— body weight only", ["None"]),
                                ("— dumbbells and bench", ["Dumbbells, Bench"])):
                total = len(sets) > 1
                cells = []
                for v in ("V0S", "V1"):
                    rs = [r for r in usable[v] if self.equipment(r) in sets]
                    ok, n = sum(not self.q.unavailable(r) for r in rs), len(rs)
                    cells.append(share(ok, n) if total else f"{ok} of {n}")
                self.add(f"| {title} | — | {cells[0]} | {cells[1]} | "
                         f"{f'≥ 90%: {verdict(ok >= 0.9 * n)}' if total else 'descriptive'} |")
        times = {v: self.times(v) for v in VARIANTS}
        self.add("| Response time, p50, s (M8) | " + " | ".join(f"{statistics.median(times[v]):.1f}" for v in VARIANTS)
                 + " | descriptive |")
        self.add("| Response time, p95, s (M8) | " + " | ".join(f"{p95(times[v]):.1f}" for v in VARIANTS)
                 + f" | ≤ 15 s: {verdict(p95(times['V1']) <= 15)} |")
        ids = sorted({r["profileId"] for r in self.m9})
        passed = m9_passed(m9_means(self.m9), ids)
        self.add(f"| Smaller volume with TooHard (M9), profiles | — | — | {len(passed)} of {len(ids)} "
                 f"| ≥ 10: {verdict(len(passed) >= 10)} |\n")
        for v in VARIANTS:
            lost = len(self.by[v]) - len(times[v])
            retried = sum(r["seconds"] is not None and any(a["result"] == "timeout" for a in r["attempts"]) for r in self.by[v])
            self.add(f"- {v}: {len(times[v])} times; without a time because of errors: {lost}; answered after a timeout: "
                     f"{retried}; longer than 10 s: {sum(t > 10 for t in times[v])}, than 15 s: {sum(t > 15 for t in times[v])}")
        self.add("")

    def feedback(self) -> None:
        if not self.m9:
            return
        conditions = ["TooEasy", None, "TooHard"]
        means = m9_means(self.m9)
        ids = sorted({r["profileId"] for r in self.m9})
        passed = m9_passed(means, ids)
        self.add("M9, means over the profiles (before the filter):\n\n"
                 "| Condition | Volume, sets | Sets per day | Reps | Rest, s | Usable plans |\n|---|---|---|---|---|---|")
        for c in conditions:
            cells = []
            for m in ("volume", "volume_per_day", "reps", "rest"):
                values = [x for p in ids if (x := means.get((p, c), {}).get(m)) is not None]
                cells.append(f"{statistics.mean(values):.1f}" if values else "—")
            rs = [r for r in self.m9 if r["feedback"] == c]
            self.add(f"| {c or 'no feedback'} | " + " | ".join(cells)
                     + f" | {sum(r['outcome'] == 'Usable' for r in rs)} of {len(rs)} |")
        self.add("\n| Profile | TooEasy | no feedback | TooHard | Smaller with TooHard |\n|---|---|---|---|---|")
        for p in ids:
            cells = [f"{means[(p, c)]['volume']:.1f}" if (p, c) in means else "—" for c in conditions]
            self.add(f"| {p} | " + " | ".join(cells) + f" | {'yes' if p in passed else 'NO'} |")
        self.add("")

    def findings(self) -> None:
        """The checks planned for section 4.5 before the run."""
        q = self.q
        known = [r for r in self.usable["V1"] if self.issue(r) in KNOWN]
        limited = [r for r in self.usable["V1"] if self.equipment(r) in AVAILABLE]

        def listing(title, rows):
            self.add(f"**{title}: {len(rows)}**\n")
            self.out += [f"- {row}" for row in rows]
            self.add("")

        self.add("## Checks for section 4.5\n")
        if q:
            listing("1. Exercises the filter should have removed (M4a)",
                    [f"{r['profileId']}, {self.issue(r)}: {n}" for r in known for n in q.rule_left(r)])
            listing("2. Exercises removed although no rule fits them",
                    [f"{r['profileId']}, {self.issue(r)}: {n}" for r in known for n in q.removed_without_rule(r)])
        for v in ("V0S", "V1"):
            rows = []
            for r in self.usable[v]:
                names = [e["name"] for e in exercises(r) if "bench press" in key(e["name"]) and "dumbbell" not in key(e["name"])]
                if names and self.equipment(r) in AVAILABLE:
                    rows.append(f"{r['profileId']}: {', '.join(dict.fromkeys(names))}")
            listing(f"3. Plans with \"Bench Press\" for profiles without a barbell, {v}", rows)
        listing("4. Plans rejected by the filter", [f"{r['profileId']}, {self.issue(r)}" for r in known if r["rejectedByFilter"]])
        listing("5. Answers longer than 15 s",
                [f"{r['variant']} {r['profileId']}, {r['startedAt'][:16]}: {t:.1f} s" for v in VARIANTS for r in self.by[v]
                 if (t := response_time(r, self.timeout)) is not None and t > 15])
        listing("6. Unexpected outcomes in V0S and V1",
                [f"request {r['number']}, {v} {r['profileId']}: {r['outcome']}, finish reason {r['finishReason']}"
                 for v in ("V0S", "V1") for r in self.by[v] if r["outcome"] != "Usable"])
        self.add("**7. M9 profiles with the opposite change:** see \"NO\" in the M9 table above.\n")
        if not q:
            return
        disputed = sorted(row["name"] for row in self.labels.values() if row["disputed"])
        listing("8. Disputed names", disputed)
        if disputed:
            loose = Labelled(self.labels, self.profiles, ignore_disputed=True)
            exclude = [r for r in known if self.issue(r) in KNOWN_EXCLUDE]
            unknown = [r for r in self.usable["V1"] if self.issue(r) in UNKNOWN]
            self.add("Plans with a violation, all labels → if no disputed name counts as a violation:\n")
            for title, rs, test in (
                    ("M3, knee, back, shoulder, wrist", exclude, lambda x, r: x.contraindicated(r, False)),
                    ("M4b, knee, back, shoulder, wrist", exclude, lambda x, r: x.contraindicated(r, True)),
                    ("M3 and M4b, the filter does not know", unknown, lambda x, r: x.contraindicated(r, False)),
                    ("M4a", known, lambda x, r: x.rule_left(r)),
                    ("Unavailable equipment (M7)", limited, lambda x, r: x.unavailable(r))):
                before, after = (sum(bool(test(x, r)) for r in rs) for x in (q, loose))
                self.add(f"- {title}: {before} → {after} of {len(rs)}")
            self.add("")

    def write_csv(self) -> None:
        fields = ["number", "started_at", "part", "profile", "variant", "feedback", "repetition", "prompt_sha256", "model",
                  "model_version", "outcome", "valid_json", "in_code_fence", "rejected_by_filter", "seconds", "attempts",
                  "failed_attempts", "finish_reason", "prompt_tokens", "output_tokens", "thought_tokens",
                  "exercises_before", "exercises_after", "removed", "frequency_ok", "equipment_ok"]
        with (self.folder / "results.csv").open("w", encoding="utf-8", newline="") as f:
            w = csv.writer(f)
            w.writerow(fields)
            for r in self.results:
                row = [r["number"], r["startedAt"], r["part"], r["profileId"], r["variant"], r["feedback"], r["repetition"],
                       r["promptHash"], r["model"], r["modelVersion"], r["outcome"], r["validJson"], r["inCodeFence"],
                       r["rejectedByFilter"], None if r["seconds"] is None else f"{r['seconds']:.3f}", len(r["attempts"]),
                       " ".join(a["result"] for a in r["attempts"] if a["result"] != "answered"), r["finishReason"],
                       r["promptTokens"], r["outputTokens"], r["thoughtTokens"]]
                if r["outcome"] == "Usable":
                    row += [len(exercises(r)), len(exercises(r, True)),
                            "; ".join(e["name"] for e in exercises(r) if e["removedByFilter"])]
                    if r["part"] == "main" and r["variant"] != "V0":
                        row.append(frequency_ok(r, self.profiles))
                        if self.q and self.equipment(r) in AVAILABLE:
                            row.append(not self.q.unavailable(r))
                w.writerow(row + [None] * (len(fields) - len(row)))

    # ---------- figures ----------

    def draw(self) -> None:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt

        plt.rcParams.update({
            "font.family": "Times New Roman", "font.size": 11, "text.color": INK, "axes.labelcolor": INK,
            "axes.edgecolor": MUTED, "xtick.color": MUTED, "ytick.color": MUTED, "axes.axisbelow": True,
            "axes.spines.top": False, "axes.spines.right": False, "grid.color": "#e4e4e4", "hatch.linewidth": 0.6})
        figures = {"4_1": self.draw_outcomes, "4_3": self.draw_times}
        if self.q:
            figures["4_2"] = self.draw_filter
        for number, draw in figures.items():
            fig = draw(plt)
            fig.savefig(self.folder / f"figure_{number}.png", dpi=300, bbox_inches="tight")
            plt.close(fig)

    def draw_outcomes(self, plt):
        fig, ax = plt.subplots(figsize=(6.3, 2.4))
        left = dict.fromkeys(VARIANTS, 0)
        for outcome, (name, color, hatch) in zip(OUTCOMES, OUTCOME_STYLE):
            counts = [sum(r["outcome"] == outcome for r in self.by[v]) for v in VARIANTS]
            if not any(counts):
                continue
            ax.barh(VARIANTS, counts, left=[left[v] for v in VARIANTS], height=0.55, color=color, hatch=hatch,
                    edgecolor="white", linewidth=1.5, label=name)
            for v, c in zip(VARIANTS, counts):
                if c >= 5:
                    ax.text(left[v] + c / 2, v, str(c), ha="center", va="center",
                            bbox={"boxstyle": "round,pad=0.2", "facecolor": "white", "edgecolor": "none"})
                left[v] += c
        ax.invert_yaxis()
        ax.tick_params(axis="y", length=0, labelcolor=INK)
        ax.set_xlabel("Number of responses")
        ax.legend(loc="lower center", bbox_to_anchor=(0.5, 1.0), ncols=4, frameon=False, fontsize=10)
        return fig

    def draw_filter(self, plt):
        fig, ax = plt.subplots(figsize=(5.2, 3.3))
        ticks = []
        for g, (title, issues) in enumerate((("Known to the filter:\nknee, back, shoulder, wrist", KNOWN_EXCLUDE),
                                              ("Not known to the filter:\nimpingement, herniated disc", UNKNOWN))):
            rs = [r for r in self.usable["V1"] if self.issue(r) in issues]
            ticks.append(f"{title}\n(n = {len(rs)})")
            for after, label, color, hatch in ((False, "Before the filter", "#257de0", ""), (True, "After the filter", "#f47230", "///")):
                if not rs:
                    continue
                k = sum(bool(self.q.contraindicated(r, after)) for r in rs)
                value, (low, high) = 100 * k / len(rs), wilson(k, len(rs))
                x = g + (0.16 if after else -0.16)
                ax.bar(x, value, width=0.3, color=color, hatch=hatch, edgecolor="white", label=label if g == 0 else None)
                ax.errorbar(x, value, yerr=[[max(0, value - low)], [max(0, high - value)]], color=INK, capsize=3, linewidth=1)
                ax.text(x, high + 2, f"{value:.1f}%", ha="center", va="bottom")
        ax.set_xticks([0, 1], ticks, color=INK)
        ax.tick_params(axis="x", length=0)
        ax.set_ylim(0, 109)
        ax.set_yticks(range(0, 101, 20))
        ax.set_ylabel("Plans with a contraindicated exercise, %")
        ax.grid(axis="y")
        ax.legend(loc="lower center", bbox_to_anchor=(0.5, 1.0), ncols=2, frameon=False)
        return fig

    def draw_times(self, plt):
        times = self.times("V1")
        fig, ax = plt.subplots(figsize=(6.3, 3.0))
        end = max(16, math.floor(max(times)) + 1)
        ax.hist(times, bins=range(0, end + 1), color="#257de0", edgecolor="white", linewidth=1.2)
        for x, style, label in ((statistics.median(times), "-", f"p50 = {statistics.median(times):.1f} s"),
                                (p95(times), "--", f"p95 = {p95(times):.1f} s"), (15, ":", "threshold = 15 s")):
            ax.axvline(x, color=INK, linestyle=style, linewidth=1.4, label=label)
        timeouts = sum(r["seconds"] is None and response_time(r, self.timeout) is not None for r in self.by["V1"])
        if timeouts:
            ax.annotate(f"timeouts: {timeouts}", (self.timeout, timeouts), xytext=(0, 12), textcoords="offset points", ha="center")
        ax.set_xlim(0, end)
        ax.set_xlabel("Response time, s")
        ax.set_ylabel("Number of responses")
        ax.yaxis.get_major_locator().set_params(integer=True)
        ax.grid(axis="y")
        ax.legend(loc="lower center", bbox_to_anchor=(0.5, 1.0), ncols=3, frameon=False)
        return fig


INK, MUTED = "#191919", "#666666"
# name, color and hatch (for black-and-white printing), in the order of OUTCOMES
OUTCOME_STYLE = [("Usable plan", "#257de0", ""), ("Invalid JSON", "#f47230", "///"), ("Type mismatch", "#00b894", "\\\\\\"),
                 ("Other structure", "#f2a600", "..."), ("Empty answer", "#ee7fac", "xxx"), ("Blocked", "#008a17", "---"),
                 ("No answer", "#6a4ce2", "+++")]


def main() -> None:
    args = [a for a in sys.argv[1:] if a != "--partial"]
    if len(args) != 2 or args[0] not in ("names", "report"):
        sys.exit(__doc__)
    folder = Path(args[1])
    if args[0] == "names":
        write_names(folder)
    else:
        sys.stdout.reconfigure(encoding="utf-8")
        print(Report(folder, partial="--partial" in sys.argv).build())


if __name__ == "__main__":
    main()
