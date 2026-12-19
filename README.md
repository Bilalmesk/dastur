# Dastur

Teach a Windows task once. Replay it forever.

Dastur watches you do a task, turns what you did into a short list of steps with named parameters and
assertions, and then replays it deterministically. No model is in the loop when a skill runs, so a replay
takes milliseconds instead of minutes, costs nothing, and does the same thing every time. When a control
moves, the step fails and says which step and why. It never reports success for a run that did not happen.

This repository is the first week of that product: teach, compile, replay, verify.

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
  told to. A tie between two identical controls is reported as ambiguous instead of clicking one.
- **Verify.** A run is only `verified` when every step ran and every assertion held. Anything else is
  `failed`, with the step, the reason and the evidence.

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

This is the part that decides whether you can trust the rest of the page.

| Claim | Where it is proven | Status |
| --- | --- | --- |
| The compiler, matcher, replay engine, assertions, healer policy, library and repetition detector behave as described | `tests/Dastur.Core.Tests`, 124 tests, any OS | proven, green on every push |
| A taught task replays on a real Windows window, verifies, and takes under 2000 ms | CI job `record`, `windows-latest` | proven: **900 ms** on the run for `a99cbbf`, all three assertions held (see `docs/STATUS.md`) |
| A skill that cannot find its control fails and writes nothing | CI job `record`, `windows-latest` | proven: failed at the renamed step, no file written |
| A skill recorded on one machine replays on another | CI job `replay-elsewhere`, a second `windows-latest` runner | proven: **1152 ms** on a fresh runner |
| A Notepad task and an Explorer task | `scripts/demo-notepad.ps1`, `scripts/demo-explorer.ps1` on a real Windows machine | **not proven by CI.** A server runner does not reliably have Notepad or a shell window, so these are proven on a desktop by running the script and reading the output. Until someone has, they are unproven. |
| The healing policy refuses destructive, type-changing and low-confidence rewrites | `tests/Dastur.Core.Tests/HealingTests.cs`, 10 tests | proven in the unit suite |
| A renamed button is healed on a real window and the run reports `verified-healed` | CI job `record`, `windows-latest` | runs in CI, needs a green run before it counts |
| A destructive step is never healed silently | CI job `record`, `windows-latest` | runs in CI, needs a green run before it counts |
| The library lists, renames, hotkeys, reverts, and records history honestly | `tests/Dastur.Core.Tests/LibraryTests.cs` and `HistoryTests.cs`, 12 tests | proven in the unit suite |
| Two runs of the same task are recognised as one task, with the words that differ lifted into parameters | `tests/Dastur.Core.Tests/RepetitionTests.cs`, 7 tests | proven in the unit suite |
| A repeat becomes a skill that can be accepted, dismissed, or folded into a skill that already exists | `tests/Dastur.Core.Tests/ProposalTests.cs`, 5 tests | proven in the unit suite; the accept and dismiss path is not in the app yet |
| The observer is off by default, suggests a task once at the third repeat, keeps one sample rather than a log, and forgets a dismissal | `tests/Dastur.Core.Tests/ObserverTests.cs`, 5 tests | proven in the unit suite; it has not watched a real desktop, and nothing in the app turns it on yet |
| Ask mode takes one action at a time, stops before a step that changes something, stops and says so when it loses its place, and the work it did compiles into a skill that checks itself | `tests/Dastur.Core.Tests/AskTests.cs`, 9 tests | proven in the unit suite against an in-memory desktop |
| Ask mode's model adapter sends the goal and the numbered controls, attaches a picture, sends the key as a bearer token, and maps the answer back to a control it was offered | `tests/Dastur.Core.Tests/AskModelTests.cs`, 7 tests, against a stub endpoint speaking the OpenAI chat shape | proven against the stub; **no real model has been called yet**, so how well one reads a screenshot is unknown |
| `dastur ask`, `dastur suggestions`, `dastur observe` | `src/Dastur.Cli/LearnCommands.cs` | they compile; none has been run on a real desktop |
| The window renders the library in English and in Arabic right-to-left | `src/Dastur.App`, screenshots rendered from `src/Dastur.App/ui` in `design/ui-en.png` and `design/ui-ar.png` | the page renders; **the window has never been opened on Windows**, so WebView2, the bridge and the language switch inside the app are unproven |
| A registered chord really fires, a suspended listener stays quiet, and a second listener does not take the chords | `tests/Dastur.Windows.Tests/HotkeyTests.cs` | proven: green on the Windows runner, run `a99cbbf` |
| A scheduled task created in Windows' own scheduler runs the real executable and the history says it was scheduled | `tests/Dastur.Windows.Tests/ScheduledRunTests.cs`, CI job `record` | proven on a Windows runner: task created for 09:00, `schtasks /Run` exit 0, the run verified in 171 ms with `trigger schedule`, then the task removed |
| The healer against a real model endpoint | nowhere | the prompt, the parsing and the policy are tested; the model call itself has not been run |
| The recorder that watches a person work | nowhere yet on a real desktop | the least proven part of the repository. Everything above uses the same observation code, driven by a script through `SendInput` instead of a hand on a real keyboard; the global keyboard hook that watches a person's own typing has not run on a real desktop. |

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

Two environment variables and a model name. That is the whole configuration.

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
