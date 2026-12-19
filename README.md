# Dastur

Teach a Windows task once. Replay it forever.

Dastur watches you do a task, turns what you did into a short list of steps with named parameters and
assertions, and then replays it deterministically. No model is in the loop when a skill runs, so a replay
takes milliseconds instead of minutes, costs nothing, and does the same thing every time. When a control
moves, the step fails and says which step and why. It never reports success for a run that did not happen.

This repository is the first week of that product: teach, compile, replay, verify.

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
| The compiler, matcher, replay engine and assertions behave as described | `tests/Dastur.Core.Tests`, 46 tests, any OS | proven, green on every push |
| A taught task replays on a real Windows window, verifies, and takes under 2000 ms | CI job `record`, `windows-latest` | proven: **566 ms**, all three assertions held (see `docs/EVIDENCE.md`) |
| A skill that cannot find its control fails and writes nothing | CI job `record`, `windows-latest` | proven: failed at the renamed step, no file written |
| A skill recorded on one machine replays on another | CI job `replay-elsewhere`, a second `windows-latest` runner | proven: **907 ms** on a fresh runner |
| A Notepad task and an Explorer task | `scripts/demo-notepad.ps1`, `scripts/demo-explorer.ps1` on a real Windows machine | **not proven by CI.** A server runner does not reliably have Notepad or a shell window, so these are proven on a desktop by running the script and reading the output. Until someone has, they are unproven. |
| The recorder that watches a person work | nowhere yet on a real desktop | the least proven part of the repository. Everything above uses the same observation code, driven by a script instead of a hand. |

## What is deliberately not here yet

The library, the healer, the right-to-left UI and the installer. This is the engine and the proof that it
works, not the app.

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
