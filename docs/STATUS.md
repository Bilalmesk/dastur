# What has actually been run

This file exists so nobody has to guess which claims are measured and which are not.

## Ran here, on Linux, against the engine

`dotnet test tests/Dastur.Core.Tests` - 68 tests, all passing. They cover:

- the compiler: keystroke merging, pause splitting, button-versus-field clicks, inserted window waits,
  path lifting, named parameters, assertions, and that the same recording compiles to the same steps twice;
- the matcher: automation id over name, ambiguity, process and control-type rejection, ancestor tie-breaks,
  refusal to accept a control with nothing to identify it;
- the replay engine against an in-memory desktop: verified runs, a missing control failing at its step and
  stopping, an ambiguous control never being clicked, a failed assertion failing a run whose steps all ran,
  missing parameters failing before anything is typed, the coordinate fallback being off unless asked for,
  a window wait timing out with the right message, no sleeping when everything is already present, and
  per-step timings;
- the skill file: JSON round-trip, stable output, and the validation that refuses a skill which cannot
  verify itself;
- key chord parsing: `ctrl+s`, modifiers in order, every named key and `f1`-`f24`, and a refusal for an
  unknown key rather than silently dropping it;
- healing: a rewrite that resolves makes the run `verified-healed` and is kept on the step; a rewrite into a
  different control type pauses the run; a destructive step is never rewritten without the person; low
  confidence is refused twice and then fails; a healer that throws fails the run with its reason; a clean
  run never asks the healer; ambiguity is offered to the healer; and the healer is given the intent, the
  candidates and a picture;
- the library: listing, renaming, hotkeys that move rather than duplicate, reverting a healed step, and an
  index file a person can read;
- history: a healed run is recorded as healed, evidence paths are kept per step, and the history is
  append-only.

The Windows projects (`Dastur.Windows`, `Dastur.Cli`, the test target, the end-to-end tests) compile in that
same build, but nothing in them has executed here: there is no Windows desktop in this environment.

## Not run yet: the healer against a real model

The prompt, the JSON parsing and the policy are tested, and the end-to-end suite heals a real window with a
stand-in healer that picks a control. Nothing here has called a real model endpoint yet, so the quality of
the answers is unknown. The first real run will say.

## Not run yet: the Windows end-to-end

`tests/Dastur.Windows.Tests` launches a real WinForms window (`tests/Dastur.TestTarget`), teaches a task by
performing it with real `SendInput` while observing through UI Automation, compiles it, replays it through
UI Automation, and asserts the output file plus a replay time under 2000 ms. It also has a failure case
that renames a control so the replay cannot find it and requires the run to fail and write nothing, a case
that heals that renamed button and requires `verified-healed`, and a case that marks the step destructive
and requires the run to pause instead.

That suite is what the CI jobs `record` and `replay-elsewhere` run on `windows-latest`: the first records a
skill and uploads it, the second replays the same file on a different machine. The numbers those jobs print
are the only replay timings that count, and they are not in this file until a run has produced them.

## What the Windows runner caught that a code review did not

Two defects in the hotkey listener, both found by the first run that executed it rather than read it:

- The single-instance guard was a named mutex. A mutex belongs to the thread that takes it, so a second copy
  in the same process could take it again, and releasing it from another thread throws. It is a named
  semaphore now, which is a count rather than an owner.
- Every registration failed with Windows error 1408, "invalid window; it belongs to other thread".
  RegisterHotKey has to be called on the thread that owns the window it registers against. Registration and
  unregistration now run on the listener's own thread, and the listener reports ready only once its message
  loop is pumping.

Without that run the listener would have shipped as a feature that silently registered nothing while
reporting that it was listening. That is the failure this product exists to remove, and it is worth recording
that it nearly happened in its own hotkey code.

## Known limits of week one

- The recorder was written against the Windows hook and UI Automation APIs and has not been exercised on a
  real desktop yet. It is the least proven part of the repository.
- Applications that expose no UI Automation tree (some Electron and Java apps, some installers) will fail
  their steps rather than fall back to coordinates. That is deliberate; `--allow-coordinates` exists for the
  cases where a person decides it is worth it.
- There is no healer yet, so a moved control means editing the skill or recording it again.
