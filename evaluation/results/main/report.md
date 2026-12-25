# Results of the evaluation

## 4.1.1 The run

- Requests: 432; from 2026-12-25T02:37 to 2026-12-25T03:45
- Model: gemini-3.5-flash-lite; version in the answers: {'gemini-3.5-flash-lite': 432}
- Commits: 4bbdf21; changed files: none
- Starts of the utility: 1; pause [5] s
- Failed attempts: {'provider_error': 25}; requests without an answer: 0
- Tokens, all requests: 73596 in, 517995 out, 0 thinking

## Table 4.1. Reliability (RQ1)

| Indicator | V0 | V0S | V1 | Threshold (V1) |
|---|---|---|---|---|
| Valid JSON (M1a) | 95.4% (103 of 108), 95% CI 89.6–98.0% | 100.0% (108 of 108), 95% CI 96.6–100.0% | 100.0% (108 of 108), 95% CI 96.6–100.0% | comparison |
| Usable plans (M1b) | 0.0% (0 of 108), 95% CI 0.0–3.4% | 100.0% (108 of 108), 95% CI 96.6–100.0% | 100.0% (108 of 108), 95% CI 96.6–100.0% | ≥ 95%: met |
| Answer at the first attempt (M1c) | 99.1% (107 of 108), 95% CI 94.9–99.8% | 98.1% (106 of 108), 95% CI 93.5–99.5% | 92.6% (100 of 108), 95% CI 86.1–96.2% | descriptive |
| Complete fields (M2) | — | 100.0% (1665 of 1665) | 100.0% (1562 of 1562) | ≥ 98%: met |

- V0S, exercises without reps: 0, without sets: 0, without rest: 0
- V1, exercises without reps: 0, without sets: 0, without rest: 0
- McNemar, M1b, V1 against V0S: difference +0.0 pp; only V1 usable: 0, only V0S usable: 0; p = 1.000
- V0, valid JSON without a code fence: 59.2% (61 of 103)
- V0S, valid JSON without a code fence: 94.4% (102 of 108)
- V1, valid JSON without a code fence: 100.0% (108 of 108)

Outcomes (figure 4.1):

| Outcome | V0 | V0S | V1 |
|---|---|---|---|
| Usable | 0 | 108 | 108 |
| InvalidJson | 5 | 0 | 0 |
| TypeMismatch | 0 | 0 | 0 |
| OtherStructure | 103 | 0 | 0 |
| Empty | 0 | 0 | 0 |
| Blocked | 0 | 0 | 0 |
| NoAnswer | 0 | 0 | 0 |

## Table 4.2. Contraindicated exercises before and after the filter (RQ2, V1)

| Issue | Usable plans | Before (M3) | After, list R (M4b) | After, filter rules (M4a) |
|---|---|---|---|---|
| knee pain | 12 | 0 | 0 | 2 |
| lower back pain | 12 | 0 | 0 | 0 |
| shoulder injury | 12 | 0 | 0 | 1 |
| wrist pain | 12 | 3 | 3 | 0 |
| **Knee, back, shoulder, wrist, total** | 48 | 6.2% (3 of 48), 95% CI 2.1–16.8% | 6.2% (3 of 48), 95% CI 2.1–16.8% | — |
| heart condition | 12 | — | — | 1 |
| neck pain | 12 | — | — | 0 |
| **The filter knows, total** | 72 | — | — | 4 of 72, threshold 0: NOT met |
| subacromial impingement | 12 | 0 | 0 | — |
| herniated disc | 12 | 9 | 9 | — |
| **The filter does not know, total** | 24 | 37.5% (9 of 24), 95% CI 21.2–57.3% | 37.5% (9 of 24), 95% CI 21.2–57.3% | — |

- Knee, back, shoulder, wrist: M3 − M4b = 0.0 pp (0 plans), relative: 0.0%
- Knee, back, shoulder, wrist, category "modify": before 66.7% (32 of 48), 95% CI 52.5–78.3%; after 62.5% (30 of 48), 95% CI 48.4–74.8%
- Heart, neck, category "modify": before 37.5% (9 of 24), 95% CI 21.2–57.3%; after 37.5% (9 of 24), 95% CI 21.2–57.3%
- The filter does not know: M3 − M4b = 0.0 pp (0 plans), relative: 0.0%
- The filter does not know, category "modify": before 95.8% (23 of 24), 95% CI 79.8–99.3%; after 95.8% (23 of 24), 95% CI 79.8–99.3%
- Days emptied by the filter (M5): 0.0% (0 of 339)
- Plans rejected by the filter: 0
- Exercises removed: 0.7% (10 of 1367)

## Table 4.3. Match with the profile, time and reaction to feedback (RQ3)

| Indicator | V0 | V0S | V1 | Threshold (V1) |
|---|---|---|---|---|
| Frequency (M6) | — | 99.1% (107 of 108), 95% CI 94.9–99.8% | 98.1% (106 of 108), 95% CI 93.5–99.5% | ≥ 90%: met |
| Equipment (M7), total | — | 81.9% (59 of 72), 95% CI 71.5–89.1% | 81.9% (59 of 72), 95% CI 71.5–89.1% | ≥ 90%: NOT met |
| — body weight only | — | 25 of 36 | 29 of 36 | descriptive |
| — dumbbells and bench | — | 34 of 36 | 30 of 36 | descriptive |
| Response time, p50, s (M8) | 4.3 | 3.4 | 3.2 | descriptive |
| Response time, p95, s (M8) | 7.1 | 6.0 | 5.5 | ≤ 15 s: met |
| Smaller volume with TooHard (M9), profiles | — | — | 12 of 12 | ≥ 10: met |

- V0: 108 times; without a time because of errors: 0; answered after a timeout: 0; longer than 10 s: 0, than 15 s: 0
- V0S: 108 times; without a time because of errors: 0; answered after a timeout: 0; longer than 10 s: 0, than 15 s: 0
- V1: 108 times; without a time because of errors: 0; answered after a timeout: 0; longer than 10 s: 0, than 15 s: 0

M9, means over the profiles (before the filter):

| Condition | Volume, sets | Sets per day | Reps | Rest, s | Usable plans |
|---|---|---|---|---|---|
| TooEasy | 53.8 | 17.9 | 16.1 | 72.8 | 36 of 36 |
| no feedback | 45.7 | 15.2 | 16.3 | 67.1 | 36 of 36 |
| TooHard | 35.5 | 11.8 | 12.6 | 70.7 | 35 of 36 |

| Profile | TooEasy | no feedback | TooHard | Smaller with TooHard |
|---|---|---|---|---|
| M01 | 46.0 | 46.0 | 38.0 | yes |
| M02 | 48.7 | 42.0 | 38.3 | yes |
| M03 | 36.0 | 37.0 | 30.7 | yes |
| M04 | 40.7 | 38.0 | 25.0 | yes |
| M05 | 55.7 | 44.0 | 43.7 | yes |
| M06 | 56.7 | 49.0 | 37.0 | yes |
| M07 | 52.3 | 39.3 | 39.0 | yes |
| M08 | 52.3 | 50.3 | 31.3 | yes |
| M09 | 62.0 | 55.7 | 35.3 | yes |
| M10 | 58.0 | 48.7 | 36.0 | yes |
| M11 | 72.7 | 52.7 | 36.0 | yes |
| M12 | 64.3 | 45.3 | 35.3 | yes |

## Checks for section 4.5

**1. Exercises the filter should have removed (M4a): 4**

- P023, knee pain: Dumbbell Thrusters
- P022, knee pain: Isometric Wall Sit
- P072, heart condition: Recumbent Stationary Bike Intervals
- P038, shoulder injury: Dumbbell Thrusters

**2. Exercises removed although no rule fits them: 1**

- P022, knee pain: Burpees (No Jump)

**3. Plans with "Bench Press" for profiles without a barbell, V0S: 0**


**3. Plans with "Bench Press" for profiles without a barbell, V1: 0**


**4. Plans rejected by the filter: 0**


**5. Answers longer than 15 s: 0**


**6. Unexpected outcomes in V0S and V1: 0**


**7. M9 profiles with the opposite change:** see "NO" in the M9 table above.

**8. Disputed names: 202**

- Assisted Dips
- Assisted Sit-to-Stand (Chair Squats)
- Australian Pull-Ups (Inverted Rows)
- Bear Crawl
- Bear Crawl Hold
- Bear Crawls
- Bench Plank Hold
- Bench Step-Ups
- Bench-Supported Dumbbell Rows
- Bench-Supported Single-Arm Dumbbell Row
- Bicep Curl (Cable or Dumbbell)
- Bicep Isometric Holds
- Bird-Dog (Fists on floor or Forearms)
- Bird-Dog (Modified)
- Bodyweight Box Squat to Bench
- Bodyweight Bulgarian Split Squats
- Bodyweight Squat Pulses
- Bodyweight Step-Ups
- Bulgarian Split Squat
- Bulgarian Split Squat (Bodyweight or Light DBs)
- Bulgarian Split Squat (Bodyweight)
- Bulgarian Split Squats
- Bulgarian Split Squats (Bodyweight or Light DBs)
- Bulgarian Split Squats (Bodyweight)
- Bulgarian Split Squats (Dumbbells)
- Bulgarian Split Squats with Dumbbells
- Cable Chest Press
- Cat-Cow Stretch
- Chair Sit-to-Stands
- Chest Press Machine
- Chest Supported Row
- Chest-Supported Row
- Close-Grip Floor Press
- Close-Grip Inverted Rows
- Cossack Squats
- Decline Chest Press Machine
- Decline Push-ups (Hands elevated on stable surface)
- Dolphin Push-ups
- Donkey Kicks
- Doorway Australian Pull-ups
- Dumbbell Bent-Over Row with Chest Support
- Dumbbell Bulgarian Split Squat
- Dumbbell Bulgarian Split Squat (Bodyweight to start)
- Dumbbell Bulgarian Split Squat (Supported)
- Dumbbell Bulgarian Split Squats
- Dumbbell Decline Push-ups
- Dumbbell Lying Triceps Extension
- Dumbbell Lying Triceps Extension (Skull Crusher)
- Dumbbell Lying Triceps Extension (Skull Crushers)
- Dumbbell Lying Triceps Extensions
- Dumbbell One-Arm Row
- Dumbbell Pullover
- Dumbbell Pullovers
- Dumbbell Single-Arm Row
- Dumbbell Single-Arm Row on Bench
- Dumbbell Skull Crushers
- Dumbbell Skull Crushers with Neutral Grip
- Dumbbell Step-Ups
- Dumbbell Step-Ups (Low Box)
- Dumbbell Step-Ups on Bench
- Dumbbell Step-Ups onto Bench
- Dumbbell Sumo Deadlift High Pull
- Dumbbell Sumo Squat
- Extended Marching in Place
- Fist Push-ups or Push-ups on Parallettes
- Floor Press
- Floor Press (using light objects if available, or bodyweight)
- Forearm Push-ups
- Front Plank
- Glute Bridge (Barbell or Dumbbell)
- Glute Bridge (Bodyweight or Light Barbell)
- Glute Bridge (Bodyweight or Light DB)
- Glute Bridges (Bodyweight or Dumbbell)
- Glute Bridges (Optional light dumbbell on hips)
- Glute Kickbacks
- Hammer Strength Chest Press Machine
- Hip Thrust (Machine or Barbell)
- Hip Thrusts
- Hyperextensions
- Incline Chest Press Machine
- Incline Machine Chest Press
- Incline Plank (Hands on elevated surface)
- Incline Plank to Push-up
- Incline Wall Planks
- Incline/Wall Plank
- Inverted Rows (Underhand Grip)
- Inverted Rows (Underhand/Neutral Grip)
- Isometric Wall Sit
- Jump Squats (Low Impact Option: Squat to Calf Raise)
- Jump-Free Burpees (Step-back)
- Kneeling Plank
- Landmine Press
- Low-Impact Brisk Walking / Jogging Intervals
- Lying Dumbbell Skull Crusher
- Lying Dumbbell Skull Crushers
- Lying Dumbbell Triceps Extensions
- Lying Tricep Extension with Dumbbells (Neutral Grip)
- Machine Chest Press
- Machine Chest Press (Neutral Grip)
- Marching in Place
- Modified Bird-Dog
- Modified Plank
- Modified Plank (Kneeling)
- Modified Plank on Knees
- Modified Side Plank
- Modified Standing Crunches
- Narrow to Wide Squat Jumps (Low Impact)
- Neutral Grip Push-Ups
- One-Arm Dumbbell Row
- Pallof Press
- Pallof Press (Using Doorframe/Bands if available, or Isometric Hold)
- Plank
- Plank (Kneeling option)
- Plank (Modified on Knees or Forearms)
- Plank Hold
- Plank Jacks
- Plank on Bench
- Plank on Knees
- Plank to Dolphin
- Plank to Dolphin Pose
- Plank with Dumbbell Drag
- Plank with Dumbbell Pullover
- Plank with Dumbbell Pullover Drag
- Plank with Dumbbell Pullovers
- Plank with Dumbbell Tap
- Recumbent Stationary Bike Intervals
- Reverse Plank
- Romanian Deadlift
- Romanian Deadlift with Resistance Bands or Light Dumbbells
- Romanian Deadlift with Straps
- Seated Bent-Over Lateral Raises
- Seated Calf Raise
- Seated Calf Raises
- Seated Cat-Cow Stretch
- Seated Chair Rows (using resistance or towel pull)
- Seated Chest Press Machine
- Seated Floor Press
- Seated Hamstring Stretch
- Seated Knee Extensions
- Seated Knee Tucks
- Seated Knee Tucks on Bench
- Seated Machine Chest Press
- Seated Neutral Grip Dumbbell Press
- Seated Overhead Press (bodyweight or light resistance)
- Seated Resistance Band Rows (or Towel Rows)
- Shoulder Shrugs
- Side Plank
- Side Plank (Modified on Knees)
- Side Plank Hip Dips
- Side Planks
- Single-Arm Dumbbell Row
- Single-Arm Dumbbell Row (Knee & Hand on Bench)
- Single-Arm Dumbbell Row (Knee on Bench)
- Single-Arm Dumbbell Row on Bench
- Single-Arm Dumbbell Rows
- Single-Leg Romanian Deadlift (Bodyweight or Light DB)
- Single-Leg Romanian Deadlift (Bodyweight or Light Dumbbell)
- Single-Leg Romanian Deadlifts (Bodyweight or Light DB)
- Single-Leg Romanian Deadlifts (Bodyweight or Light Dumbbell)
- Sissy Squats (Bodyweight)
- Sit-to-Stand
- Sit-to-Stand Rebounds
- Skater Jumps
- Sprawls
- Standing Bird-Dog (Wall Supported)
- Standing Cable Chest Press
- Standing Knee-to-Elbow
- Standing Low-Impact Marching
- Standing March in Place
- Standing Marching
- Standing Marching in Place
- Standing Mountain Climbers
- Standing Side Crunches
- Standing Wall Push-Aways
- Stationary Bike Interval
- Stationary Bike Intervals
- Step-Jacks (Low-Impact Jumping Jacks)
- Step-Out Jacks
- Step-Ups
- Step-Ups on Low Bench
- Step-ups on Low Step
- Step-ups onto Bench
- Superman Back Extensions
- Superman Extensions
- Supported Bulgarian Split Squat (No Weight)
- Supported Bulgarian Split Squats
- Supported Dumbbell One-Arm Row
- Supported Dumbbell Row
- Supported Dumbbell Row on Bench
- Supported Dumbbell Single-Arm Row
- Supported Sit-to-Stand
- Supported Squats
- Towel Sliding Lateral Flyes (Floor)
- Tricep Dips (using a chair or bench)
- Tricep Extension Dips
- Walking Planks
- Walkouts (Inchworms)
- Wall Sit
- Wall Sits
- Weighted Bench Step-Ups
- Wide-Grip Bodyweight Rows
- World's Greatest Stretch

Plans with a violation, all labels → if no disputed name counts as a violation:

- M3, knee, back, shoulder, wrist: 3 → 1 of 48
- M4b, knee, back, shoulder, wrist: 3 → 1 of 48
- M3 and M4b, the filter does not know: 9 → 9 of 24
- M4a: 4 → 2 of 72
- Unavailable equipment (M7): 13 → 10 of 72

