# Handover

Where Dastur is, what has actually been run, and what the next person should do first. Written 19 December
2026, at commit `d1119ac`.

## What exists

A Windows desktop app that teaches a task once, compiles it to a skill file, replays it deterministically,
verifies the result with assertions, and repairs a moved control without ever inventing one.

| Project | What it is |
| --- | --- |
| `src/Dastur.Core` | The engine, no Windows in it: the recording model, the compiler, the element matcher, the replay engine, the assertion evaluator, the healer policy, the library, the history, ask mode, the repetition detector, the observer, the suggestion store. |
| `src/Dastur.Windows` | The Windows half: UI Automation reading and acting, real input, the low-level keyboard hook recorder, global hotkeys, Windows Task Scheduler, the model-backed healer, screen capture, and `SkillRunner` which wires the engine to a real desktop. |
| `src/Dastur.Cli` | `dastur.exe`: record, run, verify, inspect, list, rename, hotkey, history, revert, listen, schedule, schedules, ask, suggestions, observe. |
| `src/Dastur.App` | The window: one WebView2 filling the frame, the interface in `ui/`, one bridge class over postMessage. |
| `tests/Dastur.Core.Tests` | 124 tests, any OS. |
| `tests/Dastur.Windows.Tests` | The end-to-end suite that runs on a Windows runner: teach, replay, heal, fail, hotkeys, a scheduled run, and opening the real window. |
| `design/` | The design pass: the skills screen in English and Arabic, as HTML and PNG. |
| `docs/` | `STATUS.md` is the honest ledger of what has been run. Read it first. |

## What is proven, and where

All of these are from green runs on GitHub's Windows runners; the numbers move a few hundred milliseconds
between runs and the bar is 2000 ms.

- A taught task replays on a real window and verifies: 438 ms in the latest run.
- A moved control is healed and the run is recorded as `verified-healed`, never as `verified`: 498 ms.
- A destructive step is never healed without the person: the run pauses and hands the window back.
- A skill whose control disappeared fails at that step and writes no output file.
- The same skill file replays on a second, different machine: 881 ms.
- A task created in Windows' own scheduler runs the real executable and the history says it was scheduled,
  with the machine name: 116 ms on `runnervm8z2it`.
- A second copy of the app does not take the hotkeys, and a suspended listener stays quiet.

## What is stubbed or unproven

Read `docs/STATUS.md` for the full list. The short version:

- **The model has never been called.** Ask mode's request and answer shape are tested against a stub endpoint;
  no real endpoint has been used, because there is no key yet. Configure `DASTUR_MODEL_BASE_URL`,
  `DASTUR_MODEL`, `DASTUR_MODEL_KEY` (or `--base-url`, `--model`, `--key`).
- **The healer against a real model** is untested for the same reason; the end-to-end suite heals with a
  stand-in that picks a control.
- **The window has never been opened on Windows** except by the test that opens it and photographs it; treat
  the app as a viewer with a Run button until that has been seen.
- **Ask mode and the observer have never run on a real desktop.**
- **The recorder that watches a person's own typing** is the least proven part: everything above drives the
  same observation code with synthetic input.
- Applications that expose no UI Automation tree will fail their steps rather than fall back to coordinates.
  That is deliberate; `--allow-coordinates` exists for when a person decides it is worth it.

## Commands

```
dastur record --name "Save a note" --out skills/save-a-note.json     # do the task once; Ctrl+Alt+Q ends it
dastur run save-a-note --heal --model <name>                         # replay, heal, verify
dastur verify save-a-note                                            # assertions only
dastur inspect save-a-note                                           # steps, parameters, assertions
dastur list                                                          # every skill, hotkey, last run
dastur hotkey save-a-note ctrl+alt+1
dastur history save-a-note
dastur revert save-a-note --step 2
dastur listen                                                        # the hotkey listener
dastur schedule save-a-note "daily 09:00"                            # Windows' own scheduler
dastur ask "save this note" --save "Save a note"                     # one action at a time, stops before danger
dastur suggestions                                                   # accept or dismiss a repeat
dastur observe --on                                                  # off by default
```

Build and test: `dotnet build Dastur.sln`, `dotnet test tests/Dastur.Core.Tests`. The Windows suite only means
anything on Windows: `dotnet test tests/Dastur.Windows.Tests`.

## The first five things to do

1. **Make the model real.** Point ask mode at one endpoint, run it on a real desktop, and write down what the
   model actually does wrong. Everything else in ask mode is guesswork until that exists.
2. **Run the app on Windows and photograph it.** The window, the bridge, the language switch and the Run button
   are compiled and reviewed, not exercised. One screenshot of the real window settles four questions at once.
3. **Give the Run button parameters.** A skill with parameters currently runs with the values recorded at
   teach time. It needs a small form before it runs, or the person is running last week's file name.
4. **Record a real task of your own, twice, on two machines.** Every number so far comes from a WinForms test
   target. One Notepad task and one Explorer task, recorded and replayed by hand, would find more than another
   week of unit tests.
5. **The installer.** There is none. A WiX 4 bootstrapper that installs the app, the CLI and the WebView2
   runtime check, with the app's own icon, is what turns this from a repository into something a person can
   download.

## House rules

- A green Windows run is the evidence. Compiling is not working, and a claim without a run behind it belongs in
  `docs/STATUS.md` as unproven.
- Never relax the 2000 ms bar to suit a runner.
- A healed run is `verified-healed`, never `verified`, and the healer may not rewrite a destructive step or
  change the kind of control.
- The observer is off by default, keeps the last run of a repeated task rather than a log, and asks once.
- Arabic strings written by an agent are reviewed by a person before they ship.
