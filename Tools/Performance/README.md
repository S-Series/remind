# Chart judgement baseline

Run from the repository root:

```powershell
./Tools/Performance/Run-ChartJudgementBenchmark.ps1
```

Pass `-RunName some-unique-name` to name the run. The script creates an isolated
project and results under ignored `Logs/Performance-<name>/`. It compiles the
current pure `ChartCoreDomain` sources directly; no generated Unity project or
gameplay source is changed. The script fixes tiered JIT compilation to off for
the process. Use `-PrepareOnly` to record the environment and generated project
without compiling or measuring while Unity/build work is active. Use the same
machine, SDK, script, and JIT setting for comparisons.

The cases compile deterministic synthetic charts, then replay 60 Hz frames.
Every fourth note receives no input. Other notes receive a press at Start; Long
notes also receive a release at End. Auto Play receives no input. All cases use
a fixed window delegate and no GameRule or Effect adapter. Chart compilation,
session creation, and trace writing are outside the timed region. Each session
is warmed up twice and replayed nine times. `summary.csv` gives the median and
minimum whole-replay time and median current-thread allocations. `trials.csv`
keeps every timing and allocation sample. Replay aborts if automatic deadlines
stop advancing or the frame limit is reached.

`non_knob_full_scan_entries` is exact for the non-Knob list:
`NextAutomaticTime` and `ProcessAutomatic` each walk it once per call.
`input_scan_upper_bound` is input calls times non-Knob note count; `Input` can
return early. Knob target scans are additional and are not counted in either
column. Delegate call counts are measured.
Each `*-inputs.csv` stores input order and timestamps; each `*-trace.csv` stores
resolution order, note identity/kind/lane, segment, grade, offsets, evaluation
time, and automatic-Miss flag. Compare complete traces after an optimization:

```powershell
./Tools/Performance/Compare-ChartJudgementTraces.ps1 `
  -BaselineDirectory Logs/Performance-baseline `
  -CandidateDirectory Logs/Performance-candidate
```

The comparison checks every input and trace file byte for byte; the hash in
`summary.csv` is a quick summary only. `environment.json` records SHA-256 for
every compiled ChartCore source and the harness, processor name, SDK, and
Unity/.NET/MSBuild process counts at both ends. A source change during a run
invalidates its timing result. Process interference marks timing provisional.
The input file SHA-256 values are also saved in `environment.json`.

## Current v2 correctness baseline, 2026-10-12

`Logs/Performance-20261012-v2-mixed-a2/` and
`Logs/Performance-20261012-v2-mixed-b/` use identical current ChartCore and
harness hashes. The seven-note `v2-mixed` case has CenterTap, two CenterHolds,
a Step Knob, a linearly tracked Knob, and two ordinary Taps. Its 14 ordered
inputs swap Space to Left Shift at 500 ms without a gap; a Right Shift Down at
1000 ms is consumed by the Knob Step while a separate Space Down hits the
CenterTap. Right Shift tracks the linear Knob from 2000 to 2500 ms. The second
CenterHold releases at 2500 ms and receives a later Space Down at 2501 ms,
which cannot rejoin it. One ordinary Tap is intentionally missed.

The compiled chart has 27 judgement units. Both runs produced exactly 27
resolution events, 25 Perfect+ and two Miss. The complete traces include note
kind, lane, segment, grade, target/evaluation time, automatic-Miss flag, note
completion, and target kind. Thus the ordered inputs to Game scoring are
identical; this pure-core harness does not calculate GameRule score/health/combo.
All 12 input and trace files for the six cases match byte for byte across the
two runs. The mixed input SHA-256 is
`DC4C0CAE3EAF874B5A34BD82AB9D6DF1E5358380096A63BEDAB3664E25B9FB6D`.
Both runs recorded no Unity/.NET/MSBuild process at their boundaries and no
source change. The mixed case whole-replay median was 0.025 ms with 640 B of
current-thread allocation in each run. This tiny synthetic case is a
correctness fixture, not a Player frame or GC benchmark. The first attempted
run, `20261012-v2-mixed-a`, failed because the old generator assigned a regular
Tap to newly added central lane 10; the generator now confines legacy cases to
lanes 0–9. That failed run is excluded from the baseline.

The initial pre-ability run is in `Logs/Performance-initial-20260930-v4/`:

| Case | Whole replay median | Full-scan entries | Miss-window calls | Measured allocations |
| --- | ---: | ---: | ---: | ---: |
| 500 regular notes | 10.436 ms | 3,315,000 | 1,654,625 | 0 B |
| 2,000 dense notes | 61.774 ms | 17,028,000 | 8,501,500 | 0 B |
| 200 Hold notes | 30.990 ms | 4,951,400 | 6,600 | 0 B |
| 200 Long Scratch notes | 31.082 ms | 4,951,400 | 6,600 | 0 B |
| 2,000 dense Auto Play notes | 64.490 ms | 19,998,000 | 0 | 0 B |

That run used .NET 10.0.10 on Windows with 16 logical processors, no Unity
process, and 20 other `dotnet` processes. CPU times are therefore provisional.
The earlier harness also differs from the current harness by its bounded-replay
guards; its input and resolution traces still match the current runs.

Two later controlled runs are in `Logs/Performance-controlled-20260930-a/` and
`Logs/Performance-controlled-20260930-b/`. They used the same ChartCore source
manifest and harness hash, .NET 10.0.10, and the AMD Ryzen 7 9800X3D with 16
logical processors. Both environment logs recorded zero Unity, `dotnet`, and
MSBuild processes before and after measurement and no source change during a
run. Each cell below is the median of nine whole-replay trials in that run:

| Case | Run A | Run B | Timed allocation |
| --- | ---: | ---: | ---: |
| 500 regular notes | 15.031 ms | 11.994 ms | 0 B |
| 2,000 dense notes | 68.915 ms | 66.098 ms | 0 B |
| 200 Hold notes | 34.070 ms | 33.316 ms | 0 B |
| 200 Long Scratch notes | 33.686 ms | 31.541 ms | 0 B |
| 2,000 dense Auto Play notes | 78.230 ms | 72.651 ms | 0 B |

All ten input/trace files match byte for byte between the old baseline and run
A, and again between runs A and B. CPU time differences between the old and
new runs are environment variation, not an optimization result.

The 2026-09-30 numbers are historical: current Floor/Knob code and harness
input coverage differ, so 66–69 ms cannot serve as a current performance
baseline or as an improvement comparison.

The zero allocation result applies only to the timed pure-core replay. Whole
replay times are not per-frame times or Unity Player performance. D2 character
flow integration must finish before refreshing this baseline and changing the
judgement search. Target frame and memory budgets
still require the D1 device/environment decision. Use Unity Profiler in the
target build for rendering, audio, frame time, and GC measurements.

For E2b, preserve the original entry-order tie break for candidate selection
and automatic results. `NextAutomaticTime` evaluates `missWindow` on each call,
so a cached deadline needs a defined invalidation point when a rule changes.
Keep same-time Effect, input, and automatic ordering in `NoteJudgementSystem`.
Refresh the baseline after the character ability path is integrated, then
compare full traces plus Game score/health/combo/ability results in E2c.
