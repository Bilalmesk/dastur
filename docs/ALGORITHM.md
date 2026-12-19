# How Dastur thinks

Dastur is a desktop app that does a task on Windows. This page explains how it decides what to do, in the order
it decides it, and what each decision costs. It is written to be read by someone who has never seen the code.

The whole design follows one sentence: **the expensive part is working out what to do, so do it once.**

## The loop

Every task, whether a person demonstrated it or a model worked it out, goes through the same five stages.

**1. Perceive.** What is on screen right now? Dastur reads the Windows accessibility tree, which gives it every
control with a name, a type, an automation id and a rectangle. That is text, it is cheap, and it is exact. It can
also take a picture of the screen, which is expensive and only worth doing when the text is not enough.

**2. Resolve.** Which control is the one this step means? A step does not store a position on the screen, it
stores what the control *is*: its automation id first, then its name, then its type, class and the window it
lives in. Dastur scores every candidate on the screen against that description. One clear winner is a match; two
equal candidates are reported as ambiguous, and an ambiguous step stops the run rather than clicking one and
hoping.

**3. Act.** The action goes through the accessibility tree where the control supports it - invoke a button, set
the text of a field - and only uses real keystrokes and mouse clicks when it has to. Accessibility actions do not
depend on where a window happens to be, so they survive a moved window, a different monitor and a different
resolution.

**4. Verify.** A run is not finished when the steps are done. Every skill carries assertions about the end state:
a window is present, a piece of text is on screen, a field holds a value, a file exists, a process is running. A
run reports `verified` only when every step ran and every assertion held. Anything else is `failed`, with the
step, the reason and a screenshot.

**5. Learn.** A run that worked is worth keeping. When a model works a task out from a description, the steps it
actually took are compiled into a skill by the same compiler that compiles a demonstrated task, and it lands on
the shelf by itself. Next time the same task costs nothing: no model, no thinking, no tokens.

## Two kinds of step

A skill is one list of steps, and every step is one of two kinds.

**Deterministic.** A click, a keystroke, a menu path, an export. The same every run. It is recorded once, with the
control it acts on, and replayed with no model at all.

**Generative.** A value that has to be produced fresh each run: a description, a title, a colour judged against a
picture. It is not recorded as words; it is recorded as a slot - a prompt, the shape of the answer, and the facts
from the run it needs - and it is filled at run time by whatever can write it.

So a skill is a spine of deterministic steps with a few slots in it. The spine is milliseconds and free. The
slots are the only part that costs a model, and a cheap one is usually enough.

### How a slot is found

Not by guessing what looks like prose. By evidence: the same task recorded twice. A typed value that came out
different on the second run, and is not a path or a number, is a slot. Anything that came out the same is part of
the spine. Paths and numbers that changed stay parameters, because those are values a person supplies for a run,
not things worth asking a model to invent.

That is why `dastur record` takes `--keep` (save the recording) and `--against` (compare with an earlier one).
With a single recording, every step is deterministic, which is the honest answer: nothing has shown yet that the
value varies.

### What a slot holds

| Field | Why it is there |
| --- | --- |
| `prompt` | what to write, in words, including the person's own description of the task when there is one |
| `shape` | the form the answer has to take, so a small model and a large one are asked for the same thing |
| `inputs` | the facts this run already knows: the fixed parameters and their values |
| `sample` | what it was the first time, kept as an example rather than as the answer |
| `pinned` | set when a person decided the value, after which the slot needs no model at all |

### What happens at run time

1. A value given for this run wins: `dastur run <skill> --set body="..."`.
2. A pinned value comes next, and needs nothing.
3. Otherwise the configured model is asked, once per slot, before the run touches anything.
4. With no model configured the run stops at the first slot and says which value it wanted, in words, and does
   nothing else. It never types last week's words and calls that a success.
5. `--remember` keeps a value a person typed as the slot's own, so from then on it is a pinned value.

What a run does **not** do today: judge whether the written answer is good. The run checks that the value landed
where it was supposed to and that the assertions hold. A wrong description that saves correctly still verifies.
Judging the writing needs either an assertion the person adds or a second opinion, and neither exists yet.

## The ladder

When a step cannot be done, Dastur climbs one rung at a time and stops at the first rung that works. The rungs
are ordered by cost, cheapest first.

| Rung | What it does | What it costs | When it runs |
| --- | --- | --- | --- |
| 0 | Replay from the recorded geometry: the same screen, the same window rectangle, the same anchors | a few milliseconds | the normal case, once the skill is on the shelf |
| 1 | Find the control by its description on the current screen | a few milliseconds | the window moved, the screen changed, a different machine |
| 2 | Ask a model to pick the right control from the ones actually on screen | one model call, seconds | a control was renamed or redesigned |
| 2b | Fill a slot: ask a model for the value this run needs | one model call, seconds | every run of a skill that has a slot |
| 3 | Work the whole task out from a sentence, one action at a time | many model calls, minutes | the first time, when nothing has been taught |
| 4 | Give the window back and ask the person | a person's attention | a step that changes or destroys something, or a model that has lost the thread |

Three rules hold the ladder together.

- **A lower rung is never skipped to look clever.** If the control is where it was, no model is called.
- **A rung may not silently change what a step means.** A repaired step that lands on a different kind of control,
  or on a step marked destructive, stops the run and asks the person.
- **What a rung learns is written back.** A healed step is kept on the skill and the run is recorded as
  `verified-healed`, never as `verified`.

## What is proven today, and what is not

Honest status, kept up to date in `docs/STATUS.md`:

- Rungs 1, 2 and 4 are built and proven on GitHub's Windows runners.
- Rung 3 is built, and is proven with a real model on a real window by the `model` workflow: the model works a
  two-step task out, what it did is kept on the shelf, and the same task then replays with no model configured at
  all.
- Rung 0 - geometry: recording the screen resolution, the DPI scale, the window rectangle and each control's
  anchor, and using them to skip the search - is **designed and not built yet**. Today a replay goes straight to
  rung 1. That is fast enough to stay under the 2000 ms bar, but it is not yet the "no search at all" path.

## Why the fast path has no model in it

A model in the replay path would mean paying for the same decision on every run, waiting seconds instead of
milliseconds, and getting a slightly different answer each time. None of that is acceptable for a task a person
does every morning. So the model is used where it is irreplaceable - understanding a task nobody has taught, and
repairing a control that moved - and its conclusions are frozen into a skill the moment they work.

## Where the pieces live

| Stage | Code |
| --- | --- |
| Perceive | `src/Dastur.Windows/UiaObserver.cs`, `src/Dastur.Windows/Evidence.cs` |
| Resolve | `src/Dastur.Core/Targeting/ElementMatcher.cs`, `src/Dastur.Windows/UiaResolver.cs` |
| Act | `src/Dastur.Core/Replay/ReplayEngine.cs`, `src/Dastur.Windows/WinInput.cs` |
| Verify | `src/Dastur.Core/Replay/AssertionEvaluator.cs` |
| Learn | `src/Dastur.Core/Compile/SkillCompiler.cs`, `src/Dastur.Core/Learning/Promotion.cs` |
| The model rungs | `src/Dastur.Core/Ask/`, `src/Dastur.Windows/ModelHealer.cs` |
