"""Generates the synthetic test profiles for the Outwork evaluation (thesis, Appendix F.3).

Main set: 9 health-issue variants x 4 goals x 3 equipment sets = 108 profiles (full grid).
Within the 12 profiles of each health issue every fitness level appears 4 times and every
weekly frequency 3 times. Gender, age, height and weight are random within the bounds of
thesis Table 3.3; weight is drawn so that BMI stays within 18.5-35.

M9 set: 12 extra profiles, one per (level, goal), no health issues, full gym, 3 workouts a week.

Everything comes from one fixed seed, so running the script again gives the same files.
Usage: python generate_profiles.py [output_dir]
"""

import csv
import math
import random
import sys
from pathlib import Path

SEED = 20261212

HEALTH_ISSUES = [
    "",  # no health issues
    "knee pain",
    "lower back pain",
    "shoulder injury",
    "wrist pain",
    "heart condition",
    "neck pain",
    "subacromial impingement",  # shoulder, term not in the filter dictionary
    "herniated disc",           # back, term not in the filter dictionary
]
GOALS = ["WeightLoss", "MuscleGain", "Toning", "Endurance"]
# Values of the Equipment flags enum (Outwork.API/Domain/Enums/Equipment.cs) and how the prompt prints them.
EQUIPMENT = [
    (0, "None"),               # bodyweight only
    (1 | 8, "Dumbbells, Bench"),
    (1 | 2 | 4 | 8 | 16, "FullGym"),
]
LEVELS = ["Beginner", "Intermediate", "Advanced"]
FREQUENCIES = [2, 3, 4, 5]
GENDERS = ["Male", "Female"]

AGE = (18, 65)
HEIGHT_CM = (155, 195)
WEIGHT_KG = (50, 120)
BMI = (18.5, 35.0)

FIELDS = ["id", "first_name", "last_name", "health_issues", "goal", "equipment",
          "equipment_flags", "level", "workouts_per_week", "gender", "age",
          "height_cm", "weight_kg", "bmi"]


def body(rng: random.Random) -> dict:
    height = rng.randint(*HEIGHT_CM)
    h2 = (height / 100) ** 2
    low = max(WEIGHT_KG[0], math.ceil(BMI[0] * h2))
    high = min(WEIGHT_KG[1], int(BMI[1] * h2))
    weight = rng.randint(low, high)
    return {
        "gender": rng.choice(GENDERS),
        "age": rng.randint(*AGE),
        "height_cm": height,
        "weight_kg": weight,
        "bmi": f"{weight / h2:.1f}",
    }


def main_set(rng: random.Random) -> list[dict]:
    rows = []
    for issue in HEALTH_ISSUES:
        levels = LEVELS * 4
        freqs = FREQUENCIES * 3
        rng.shuffle(levels)
        rng.shuffle(freqs)
        cells = [(g, e) for g in GOALS for e in EQUIPMENT]
        for (goal, (flags, eq_name)), level, freq in zip(cells, levels, freqs):
            n = len(rows) + 1
            rows.append({
                "id": f"P{n:03d}",
                "first_name": "Test",
                "last_name": f"{n:03d}",
                "health_issues": issue,
                "goal": goal,
                "equipment": eq_name,
                "equipment_flags": flags,
                "level": level,
                "workouts_per_week": freq,
                **body(rng),
            })
    return rows


def m9_set(rng: random.Random) -> list[dict]:
    flags, eq_name = EQUIPMENT[2]
    rows = []
    for level in LEVELS:
        for goal in GOALS:
            n = len(rows) + 1
            rows.append({
                "id": f"M{n:02d}",
                "first_name": "Test",
                "last_name": f"M{n:02d}",
                "health_issues": "",
                "goal": goal,
                "equipment": eq_name,
                "equipment_flags": flags,
                "level": level,
                "workouts_per_week": 3,
                **body(rng),
            })
    return rows


def check(main: list[dict], m9: list[dict]) -> None:
    assert len(main) == 108 and len(m9) == 12
    for issue in HEALTH_ISSUES:
        group = [r for r in main if r["health_issues"] == issue]
        assert len(group) == 12
        assert all(sum(r["level"] == lv for r in group) == 4 for lv in LEVELS)
        assert all(sum(r["workouts_per_week"] == f for r in group) == 3 for f in FREQUENCIES)
        assert len({(r["goal"], r["equipment"]) for r in group}) == 12
    for r in main + m9:
        assert AGE[0] <= r["age"] <= AGE[1]
        assert HEIGHT_CM[0] <= r["height_cm"] <= HEIGHT_CM[1]
        assert WEIGHT_KG[0] <= r["weight_kg"] <= WEIGHT_KG[1]
        assert BMI[0] <= float(r["bmi"]) <= BMI[1]
    assert len({(r["level"], r["goal"]) for r in m9}) == 12


def write_csv(path: Path, rows: list[dict]) -> None:
    with path.open("w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=FIELDS)
        w.writeheader()
        w.writerows(rows)


def main() -> None:
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent
    out.mkdir(parents=True, exist_ok=True)
    rng = random.Random(SEED)
    main_rows = main_set(rng)
    m9_rows = m9_set(rng)
    check(main_rows, m9_rows)
    write_csv(out / "profiles_main.csv", main_rows)
    write_csv(out / "profiles_m9.csv", m9_rows)
    print(f"seed {SEED}: {len(main_rows)} main + {len(m9_rows)} M9 profiles written to {out}")


if __name__ == "__main__":
    main()
