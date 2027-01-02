# Dastur

Teach a Windows task once. Replay it forever.

**[Download the installer](https://github.com/Bilalmesk/dastur/raw/ci-installer-evidence/artifacts_installer-evidence_dastur_dastur_dist_Dastur-Setup-0.1.0.exe)**
(Windows 10 or 11, 64-bit, about 70 MB). Run it, and Dastur is in the Start menu with a tray icon.

Two things worth knowing before you run it. The build is not code-signed, so Windows shows "Windows protected your PC"
the first time: **More info**, then **Run anyway**. And this link points at the installer built by the latest run that
passed on a clean Windows machine - it is the current build, not a release, and it is replaced every time the tests
pass.

Dastur watches you do a task, turns what you did into a short list of steps with named parameters and
assertions, and then replays it deterministically. No model is in the loop when a skill runs, so a replay
takes milliseconds instead of minutes, costs nothing, and does the same thing every time. When a control
moves, the step fails and says which step and why. It never reports success for a run that did not happen.

This repository is the first week of that product: teach, compile, replay, verify - and a window that does all four
without a command line. `docs/STATUS.md` is the honest record of what is proven and what is not.

## How it decides

Every step is decided by a written table of five rules - geometry, description, window, shape, model - and the
run keeps the decision, its confidence and the sentence that explains it:

```
decided 4. geometry (0.99): invoke Button "Save note" #save in app is at 1146,88 on 1920x1080 at 1x,
                            exactly where the skill put it
```

A model is a consultant, never the driver: it is asked only when nothing on screen is recognised, it answers with
a control from the list it was given, the policy judges the answer, and what it answers is written into the skill
so the same screen is never asked about twice. `docs/ALGORITHM.md` is the whole of it.

## What works today

- **Record.** `dastur record` installs a low-level keyboard and mouse hook and observes every click,
  keystroke and window change through UI Automation as it happens. Ctrl+Alt+Q ends the recording.
- **Compile.** The recording becomes a skill: typed steps, values that change between runs lifted into
  named parameters, and assertions for the end state. Deterministic: the same recording compiles to the
  same skill.
- **Replay.** Each step finds its control by automation id, name, control type, class and ancestry, acts
  through UI Automation (invoke, set value, focus), and only falls back to keystrokes or coordinates when
  told to. A launch step that finds the program already open says so and starts nothing: a second identical
  window is how a step ends up unable to tell its control from another. A tie between two identical controls is reported as ambiguous instead of clicking one.
- **Verify.** A run is only `verified` when every step ran and every assertion held. Anything else is
  `failed`, with the step, the reason and the evidence.
- **Carry.** `dastur export <file>` writes every skill, the index and the history into one archive, and
  `dastur import <file>` puts it back - on another machine, a skill already there is left alone unless
  `--overwrite` says otherwise.

## The window

`installer/Dastur-Setup-*.exe` installs one program. Open it and the shelf has a card on it already - the installer's
first skill is written on first run for the Notepad that machine actually has, so it runs when it is pressed rather than
waiting for one to be taught. A skill is a card with the key it runs on and when it next runs; a panel beside it shows
every step, why each step went where it went, its assertions and its history. There is a Teach a skill button, an Ask
box for saying what you want in words, and an Activity view of every run.

The window keeps working when it is closed: it hides to the tray and the keys keep running. It re-reads its history
every thirty seconds, so a run started from a key or by Windows' scheduler appears without anyone touching it, and a
run that failed while nobody was looking says so once, with the sentence the run itself wrote.

```
Run         start a skill from the window; the button becomes Stop while it runs
Teach       press it, do the task in the other window, press Stop, name it
Ask         say it in words, press Do it; the words in quotes and how you would know it worked are what the app can
            type and check on its own. Name a model in the two fields under the box - an address and a name, saved
            beside the skills, never a key in a file - and Stop is there while it works
```

The window is photographed by the installer job on every push, in every state that matters: empty, one skill that has
never run, one that has run, the Ask view, a run in progress, and a failure.

## Try it

```powershell
dotnet build Dastur.sln

# record: do the task once, press Ctrl+Alt+Q at the end
dotnet run --project src/Dastur.Cli -- record --name "save a note" --out skills/save-a-note.json

# see what was compiled
dotnet run --project src/Dastur.Cli -- inspect skills/save-a-note.json

# replay it and check the assertions
dotnet run --project src/Dastur.Cli -- run skills/save-a-note.json
```

`run` exits 0 only when the run verified. `--set name=value` fills a parameter, `--json` prints the whole
run record, `--allow-coordinates` permits the coordinate fallback that is off by default.

Ready-made demo scripts for Notepad, Explorer and a third-party app are in `scripts/`.

## What is proven where

This is the part that decides whether you can trust the rest of the page. Every row names where it was proven, and the
number that was measured. Anything not proven says so.

| Claim | Where it is proven | Status |
| --- | --- | --- |
| The compiler, matcher, replay engine, assertions, healer policy, library, repetition detector, ask loop, goal evidence and the preflight behave as described | `tests/Dastur.Core.Tests`, **524 tests** at `230622a`, any OS | proven, green on every push |
| A hand teaches a skill in the **installed** app and it runs | CI job `installer`, `windows-latest`, the installed `Dastur.exe` | proven: **32 recorded events became 2 steps**, replayed `verified` in **245 ms** (commit `d648bb7`) |
| A skill can be started three ways - the window's Run button, a global key, a Windows scheduled task - and the record says which | CI job `installer`, the installed app presses Run, sends the chord with `SendInput`, and asks Windows to run the task | proven: window **1658 ms**, key **1567 ms**, scheduled run recorded **4000 ms** after Windows fired the task, all `verified`; history triggers `schedule,app,hotkey` (`4ca25f5`) |
| Deleting a skill takes its file, its hotkey and its Windows task with it; renaming writes back to the skill's own file | CI job `installer`, through the page's own messages | proven: `fileGone`, `hotkeyGone`, `scheduleGone`, `taskGone`, `cardsAfter 0` (`13d35e0`) |
| A run that is going can be stopped, and stopping it records `paused` rather than `failed` | CI job `installer`, the installed app presses Stop mid-run; `tests/Dastur.Core.Tests/EngineTests.cs` | proven: stopped before step 4, `paused`, seen **500 ms** later (`e2570ed`) |
| The Ask view answers in the installed window | CI job `installer` (no model) and `model` (real models, one runner each) | proven: no model **505-517 ms** with the sentence that says so (`aca409a`); real models `Done` in **65,854 ms** (8b), **82,936 ms** (3b) and **448,156 ms** (vision) on `d9ddbf7`, each kept as a skill and the run ended by the app's own reading of the screen |
| A fresh install has a skill on the shelf, written for the Notepad that machine has, and it runs | CI job `installer`, the installed app's own report | proven on `aca409a`: the window said *"wrote "notepad note" for the Document this Notepad has (#15)"*, the file was `%LOCALAPPDATA%\Dastur\skills\notepad-note.json`, 3 steps, `VERIFIED in 566 ms` with both assertions holding |
| A person's whole library can leave the machine and come back | CI job `installer`, the installed app exports its own library, wipes it and imports it back | proven on `2ecea7c`: `wrote 1 skill(s) and 11 run(s)`, `added 1 skill(s), left 0 that were already there`, and the same skill file came back and ran, `VERIFIED in 330 ms` |
| The window says when a newer Dastur exists, and says nothing when it does not, in English and in Arabic | CI job `installer`, a release file of the check's own, read by the installed app | proven on `2ecea7c`: the line named 0.2.0 in **2 ms** and the button handed over the address in that file; the same version took the line away in **103 ms**, a broken file left it away, and a newer one brought it back. In the Arabic window it read *صدر إصدار أحدث من دستور: 0.2.0*, with no Latin letters in it, and the picture is `selftest-update-ar.png` |
| A run that cannot finish ends, says why, and shows it on the card | CI job `installer`, the window's own run path with a ceiling no run can meet | proven on `aca409a`: cut off at **168 ms** against a 150 ms ceiling, recorded `failed`, the card naming the last step that worked and the programs that were open |
| A skill whose window is not open says so before it types anything | CI job `record`, `windows-latest`, through `SkillRunner` and the real UI Automation resolver, with a window title no machine has | proven on `230622a`: *"this skill needs the window "a window no machine has - preflight check" and nothing in it opens that window, so it was not run"*, **0 steps** ran, and the record says it stopped at `the window this skill needs` |
| A run started outside the window appears on the shelf without anyone touching it | CI job `installer`, a command-line run under an open window | proven on `42b7efa`: the card went from `1540 ms` to `21489 ms`, the outside run's own number, seen **2000 ms** after it finished |
| A skill that fails on its key or its schedule tells the person, once | CI job `installer`, a scheduled failure written the way a run writes one | proven on `d64f3cf`: *"notepad note did not work on its schedule: ..."*, and not repeated on the next look |
| A model named in the window is saved beside the skills and read back | CI job `installer`, typed into the two fields and cleared again | proven on `aca409a`: `self-test-model` at `http://127.0.0.1:9/v1`, the window saying *"Saved · Ask will use self-test-model"* |
| An ask can be stopped while it is working | CI job `installer` for the button, `tests/Dastur.Core.Tests` for the loop | the window shows Stop while it is asking and takes it away when the answer lands (`aca409a`); the loop stops on the flag and on its ceiling, proven in the engine tests, not yet against a real model in the installed app |
| A skill that cannot find its control fails and writes nothing | CI job `record`, `windows-latest` | proven: failed at the renamed step, no file written |
| A skill recorded on one machine replays on another | CI job `replay-elsewhere`, a second `windows-latest` runner | proven: **507-644 ms** total, of which 264-354 ms is Windows starting the app and 243-290 ms is Dastur's own work. The test holds each half to 1.5x the measured 2365 ms / 861 ms baseline, tries up to three times so one noisy sample cannot report a regression, and prints every attempt |
| A renamed button is healed on a real window and the run reports `verified-healed` | CI job `record`, `windows-latest` | proven on the runner |
| A destructive step is never healed silently | CI job `record`, `windows-latest` | proven on the runner |
| A registered chord really fires, a suspended listener stays quiet, and a second listener does not take the chords | `tests/Dastur.Windows.Tests/HotkeyTests.cs` | proven: green on the Windows runner |
| A scheduled task created in Windows' own scheduler runs the real executable and the history says it was scheduled | CI job `installer`, and `tests/Dastur.Windows.Tests/ScheduledRunTests.cs` | proven: the task's own command line runs `cli\dastur.exe run ... --trigger schedule`, Windows ran it, and a record with trigger `schedule` appeared **2000 ms** later (`192babb`) |
| The window renders the library in English and in Arabic right-to-left | CI job `installer`, a photograph of the installed app on every push | the window is opened, photographed and checked on every push. The Arabic strings are machine-written and are waiting for Bilal to correct them |
| A real model answers in the installed window | CI job `ask in the window`, nightly and on demand | proven once: `66,694 ms`, kept, the file written (`c370088`). It is off the push path because it costs about ten minutes |
| The model evidence: three models, two runs each, honesty run first | CI job `model`, one runner per model | proven on `d9ddbf7`: `qwen2.5:3b` Done **82,936 ms**, `llama3.1:8b` Done **65,854 ms**, `qwen2.5vl:3b` Done **448,156 ms** with two disagreements - the model said "done" and the app's own check had not confirmed it, so the run went on. Earlier runs are in `docs/STATUS.md` |
| The recorder that watches a person work, with a human hand | nowhere yet | the hook has recorded synthesised input in the installed app (`SendInput`), which is what a hook sees from a hand; no human hand has been recorded |
| Applications with no UI Automation tree | nothing to prove | they fail their steps rather than falling back to coordinates. `--allow-coordinates` exists for the cases where a person decides it is worth it |
| Nothing observes anyone | by design | the observer is tested on its own, the command line has no `observe`, and the switch that pretended to control it has been removed from the window |

## The healer

When a step cannot find its control, one screenshot goes to the configured vision model with what the step
meant and the list of controls that are actually on screen. It answers with one of them and a confidence.
The engine applies that only if it is safe: never on a step marked destructive, never when the control type
or the application changed, never below 0.60 confidence. Otherwise the run stops and the window is yours.

Every healing event is recorded as data - what was looked for, why it failed, what was proposed, what was
decided, and whether the rewrite actually resolved - because that record is how we find out whether the
healer is right or merely plausible. A run that was healed is `verified-healed`, never `verified`.
See `docs/HEALING.md`.

## Turning the healer on

Two environment variables and a model name. That is the whole configuration - the healer runs from the command line, so
it is configured there. The model a person names in the window is for Ask, and it is kept beside their skills rather
than in the environment, because an `.exe` cannot set one.

```powershell
# a hosted OpenAI-compatible endpoint
$env:DASTUR_HEAL_BASE_URL = "https://api.openai.com/v1"
$env:DASTUR_HEAL_KEY      = "sk-..."

# or a local Ollama, which ignores the key but needs one set
$env:DASTUR_HEAL_BASE_URL = "http://localhost:11434/v1"
$env:DASTUR_HEAL_KEY      = "ollama"
```

Then one command, naming the model:

```powershell
dotnet run --project src/Dastur.Cli -- run "skills/save a note.json" --heal --model gpt-4.1-mini
```

| variable | what it is |
| --- | --- |
| `DASTUR_HEAL_BASE_URL` | the endpoint, without `/chat/completions`. Default `http://localhost:11434/v1` |
| `DASTUR_HEAL_KEY` | the bearer token. Required by hosted providers, ignored by Ollama but still has to be set |
| `DASTUR_HEAL_MODEL` | the model name, or pass `--model` on the command instead |

`--heal-url` overrides the endpoint for one run. What a provider needs beyond this: anything that wants an
API version, a custom auth header or a non-OpenAI request shape (Azure OpenAI, for instance) is not
supported yet, and neither is a provider that cannot return a screenshot plus a text prompt in one request.
The model must accept an image.

`--write-heal` saves the rewrites into the skill file. Without it a healed run leaves the file alone, so a
rewrite is reviewed before it becomes the recording.

## The library

`dastur list` shows every skill with its hotkey and how its last run went. `dastur history <id>` shows what each
run decided, step by step, with the rule that decided it and the sentence explaining it, so a person can read
afterwards why it clicked where it clicked. `rename`, `hotkey`, `history` and
`revert` work on the same folder. A run keeps a screenshot per step under `skills/runs/<run>/step-00.png`
and one line in `skills/history/<skill>.jsonl`, so a person can see what happened without watching it.

```
$ dastur list
skill                            hotkey          steps  last run
save a note                      ctrl+alt+1          5  verified-healed 907 ms 2026-12-19 16:02
```

## Run it without opening anything

```
dastur hotkey "save-a-note-1" ctrl+alt+1    # put a skill on a chord
dastur listen                                # and leave it listening
dastur schedule "save-a-note-1" "daily 09:00"
dastur schedules
```

`listen` takes a named mutex, so a second copy registers nothing instead of fighting for the chords, and it
is suspended while a chord is being captured. A scheduled skill runs through Windows' own scheduler as the
real executable with `--trigger schedule`, so the history says it ran on a schedule rather than looking like
a person did it. See `docs/HOTKEYS-AND-SCHEDULES.md`.

## What is deliberately not here yet

The right-to-left UI and the installer. This is the engine, the healer and the library behind it, not the
app.

## Layout

| Path | What it holds |
| --- | --- |
| `src/Dastur.Core` | Skill model, compiler, matcher, replay engine, assertions. No Windows dependency, so it is unit tested on any OS. |
| `src/Dastur.Windows` | UI Automation resolver, SendInput, the hooks recorder, the desktop. |
| `src/Dastur.Cli` | `record`, `run`, `verify`, `inspect`. |
| `tests/Dastur.Core.Tests` | The engine's logic against an in-memory desktop. |
| `tests/Dastur.Windows.Tests` | End to end on a real window: record, compile, replay, measure. |
| `tests/Dastur.TestTarget` | A small real WinForms app the end-to-end test drives. |

## How a skill stays honest

`docs/SKILL-FORMAT.md` covers the file, the compiler rules and the matching rules. Three of them matter:

1. A step identifies its control by what UI Automation says it is, not where it was.
2. Two plausible controls are ambiguous, and ambiguity is a failure.
3. A run without assertions is refused before it starts, because a run that cannot check itself is a claim.
