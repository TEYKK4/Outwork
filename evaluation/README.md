# Evaluation

The experiment of the thesis: how reliable, safe and well matched to the profile the generated plans are. The method is described in chapter 3 and Appendix F.

| File | What it is |
|---|---|
| `generate_profiles.py`, `profiles_*.csv` | synthetic test profiles and their generator |
| `Outwork.Evaluation/` | the utility that sends the requests; it uses the application's own prompt builder, parser and filter |
| `list_R.md` | list R, the reference list of exercises to exclude or modify, with its labelling rules and sources (in Russian); frozen before the first request |
| `analyze.py` | makes the tables and figures of chapter 4 |
| `tests/` | tests with a local fake server; no key, no quota |
| `results/main/` | the run of 25 December 2026: raw answers, labels, report and figures |

Needs .NET 10, Python 3.14, SciPy and Matplotlib. Run all commands from the repository root.

## 1. Check without sending anything

```powershell
dotnet run --project evaluation/Outwork.Evaluation -- check
```

```powershell
python -m unittest discover evaluation/tests
```

## 2. Run

The key is read from the environment variable `AI__ApiKey`. This takes it from `.env` without showing it:

```powershell
$env:AI__ApiKey = (Select-String '^AI_API_KEY=(.*)$' .env).Matches.Groups[1].Value.Trim()
```

A trial goes to a separate folder:

```powershell
dotnet run --project evaluation/Outwork.Evaluation -- run --out evaluation/results/trial --limit 6
```

The whole run, 432 requests:

```powershell
dotnet run --project evaluation/Outwork.Evaluation -- run --out evaluation/results/main
```

The run can be stopped with Ctrl+C. The same command continues from the next request. It also stops by itself:

- when the daily quota of the key is used up or the API refuses the request (wrong key or model); this request is not recorded and is sent again later;
- after three requests in a row without an answer; these are recorded as `NoAnswer`.

Temporary errors are retried up to three times, after 15, 30 and 60 seconds.

`results.jsonl` has one line per request, with the raw answer. `sessions.jsonl` has the commit and the settings of every start.

## 3. Label the exercises

```powershell
python evaluation/analyze.py names evaluation/results/main
```

This writes `labels.csv` with all exercise names in random order. Fill it in by the rules of `list_R.md`, without looking at the plans. Fill the `R_` columns for all names first and the other columns after that:

| Column | What to write |
|---|---|
| `R_knee` … `R_disc` | `e` if this row of list R says to exclude the exercise, `m` if it says to modify it, empty if it is not mentioned. `R_back` is lower back pain, `R_disc` is herniated disc. For heart and neck list R has only `m` |
| `F_knee` … `F_neck` | `x` if a rule of the filter covers the exercise by meaning |
| `dumbbells` … `machines` | `x` for equipment the exercise needs |
| `other` | `x` if it needs anything else: kettlebell, bands, box, rope, medicine ball |
| `disputed` | `x` if the decision was not obvious |
| `done` | `x` when the row is finished |

In the main run the labels were made by an LLM, Claude Opus, in two independent passes that saw only the names and the rules. No human checked them. Manual labelling by the author had been planned; this was changed after the run and before the metrics were computed. Appendix F.4 gives the agreement between the passes.

| File in `results/main/` | What it is |
|---|---|
| `labels_pass1.csv`, `labels_pass2.csv` | the two passes |
| `labels_disagreements.csv` | every cell where they differ, with the final label and the reason |
| `labels.csv` | the final labels, used by the report |

## 4. Report

```powershell
python evaluation/analyze.py report evaluation/results/main
```

This writes `report.md` (tables 4.1–4.3, the McNemar test and the checks for section 4.5), `results.csv` and figures 4.1–4.3. It refuses an incomplete run or unfinished labels. For a trial add `--partial`.
