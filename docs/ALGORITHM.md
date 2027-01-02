# How Dastur thinks

Most automation tools click where they clicked, and when the click lands somewhere else they say nothing. Dastur
decides where to click, records why, and gets better at the screens it has already seen.

This page is the whole of it, in the order the app does it.

## The decision table

For every step, the policy asks five questions in order. The first one that has an answer decides, and the
decision carries a confidence and a sentence a person can read.

| # | The question | Rule | Confidence | What it costs |
| --- | --- | --- | --- | --- |
| 1 | Is the control exactly where the skill left it, on the screen the skill was recorded on? | `geometry` | 0.99, or 0.90 if the window moved | nothing |
| 2 | Is there exactly one control here that is what the step says it is? | `description` | 0.95 by automation id, 0.85 by name | nothing |
| 3 | Is the window the step belongs to on screen? | `window` | 0.60 | a short wait, then look again |
| 4 | Has this exact screen been worked out before? | `shape` | what it was when it was learned, at most 0.90 | nothing |
| 5 | Nothing matched. | `model` | the model's own answer, capped at 0.75 | one model call, once |

A real decision, as a run records it:

```
decided 4. geometry (0.99): invoke Button "Save note" #save in app is at 1146,88 on 1920x1080 at 1x,
                            exactly where the skill put it
decided 7. model    (0.75): could not find Button "Save note" #save in app: closest was Button "Save everything"
                            at 55 (needs 60), so it is worth asking; the model (qwen2.5vl:3b) chose
                            Button "Save everything" #export in app (0.80) and it was written into the skill
decided 7. shape    (0.75): this screen has been worked out before: the only button that saves
                            (learned 2026-12-19 from the model (qwen2.5vl:3b))
```

Three rules make this more than a wrapper around a model.

- **The model never acts.** It is asked a question, and it answers with a control that is on the list it was
  given. The policy then judges the answer with the same rules that judge a healer: it may not touch a step
  marked destructive, it may not change the kind of control, it may not name something that is not on the
  screen, and it may not be less than 0.60 sure. A refusal is recorded as a refusal.
- **Confidence is computed, not claimed.** Geometry is nearly certain because the screen is the same and the
  control is in the same place. A name match is good but not certain. A model's opinion is capped at 0.75 no
  matter how sure it says it is. Low confidence is what sends the question to a model; nothing else does.
- **What a model answers is written into the skill.** The answer is stored with the shape of the screen it was
  given on, so the next run of that step finds it under rule 4 and asks nothing. The model is paid for once per
  situation, not once per run.

## The loop

**1. Perceive.** Dastur reads the Windows accessibility tree, which gives every control a name, a type, an
automation id and a rectangle. It also knows the screen size and the DPI scale, because a position only means
something at a given scale. A screenshot is taken only when a model has to be asked.

**2. Resolve.** The decision table above. A step never stores a position as its identity; it stores what the
control *is*, and geometry is the shortcut when the screen has not changed.

**Watching it.** Every step is reported as it happens, through `RunOptions.OnStep`, so the window can draw the work
while it is happening instead of a spinner and a verdict. A step that fails is reported too, before the run stops: the
last thing on screen when a run goes wrong should be the step that went wrong.

**3. Act.** Through the accessibility tree where the control supports it - invoke a button, set the text of a
field - and with real keystrokes and clicks only when it has to.

**4. Verify.** Every skill carries assertions: a window is present, a text is on screen, a field holds a value,
a file exists. A run reports `verified` only when every step ran and every assertion held. Anything else is
`failed`, with the step, the reason and the evidence.

**A refused step is dropped from the skill, not from its history.** When the app refuses a step - a save while the
words the person quoted were still missing - that step does not reach the replay, and the skill carries a line saying
how many were left out and why. A skill that replays a step which did nothing is slower than it should be; a skill
that forgets it happened cannot be debugged.

**5. Learn.** Two things are learned, and both are written into the skill: the answer to a screen the policy did
not recognise, and the shape of a task that was worked out from a sentence.

## How a run knows it is finished

Asking a model "is this task finished?" does not work below vision. Measured on the Windows runner: a 3b and an
8b both answered "no" after every step, including after the step that saved the file they were told to save, while
a 3b vision model said "no" after typing and "yes" after saving. So the app decides, and the model is a second
opinion.

**The person's own words are the finish line.** An ask usually says how a person will know it worked - "When it has
worked, the status line under the button says it saved." The app reads that clause, takes the words in it that a
screen could show (`status`, `saved`), and after every step looks for one of them in what a control *holds*. A
control's name is never evidence: a control called "Status" is on screen before it has said anything.

**A file is the easier case.** When the ask names a path - `C:\notes\today.txt` - the app does not read words at
all: after every step it asks the filesystem whether that file is there, and reports its size when it is. No model,
no heuristic, nothing to get wrong.

**Every run says which of the four it decided the ask was.** One line, at the start of what the run reports:
"on screen: the ask says to look for \"saved\"", "a file: the ask names the file C:\notes\today.txt, so the app checks
the filesystem for it", "a state: the ask describes a state (\"is disabled\") rather than a word on screen or a file,
and the app cannot check a state yet", or "nothing the app can check: the ask does not say how to tell it worked".
The state case is not a guess at a check: it is the app saying it understood the ask and could not verify it. When
the app reads an ask wrongly, that line is what says so.

**What the person quoted has to be on the screen.** An ask that says "put the words \"hello from a model\" into the
body" names its own content, and a status line that says "saved" while the field is empty is not that task. So the
quoted words are checked before the evidence clause is: they have to appear on the screen, or the run is not
finished. The runner found this one too - a 3b pressed Save without typing and the run was kept.

**What that rule will not do.** If the ask never says how to tell, the app says so - "the ask does not say how to
tell it worked, so the app cannot check it by itself" - and invents no check. A guess about what success looks like
is worse than a run that admits it cannot tell.

**Only what this run changed counts.** A word on screen before the run started is not evidence that the run did
anything, so the app keeps the screen it saw before the first action and a match only counts when the control showing
it has changed or appeared since. A control's words count whether they are held (a field) or read (a label), because
a status line arrives as what it reads.

**The model is told the finish line it will be judged by.** The same sentence the app will check is put in front of
the model: "this run is not finished until the words \"hello from a model\" are on the screen, and a control shows one
of: saved", with the note that the app checks it on the screen and the model does not. A model that is told nothing
presses Save first and leaves the field empty; two of three models did exactly that on the runner.

**The save has to come after the words.** A status line that says "saved" from a save that happened before the words
went in is not proof that the words were saved. The quoted words have to be on screen *before* the last step that
pressed or typed, or the app says so and the run goes on. The runner produced that case too: a vision model saved an
empty field, typed on the next step, and the old status line was still there.

**The app types the words when the model will not.** If the ask quoted words, the model has had two steps, the words
are still not on screen, and the window has exactly one text field, the app puts them there itself - once per run,
never twice
and says that it did, in the run's own steps and in the recording the skill is compiled from. It is the person's own
content and there is nothing to decide, which is exactly the kind of step that should not depend on a model. Two
fields is a decision, and a decision stays with the person.

**Who ends the run.** The app's check runs after every step, before the model is asked, and a check that passes ends
the run: the model cannot overrule it. When the ask says how to tell it worked, only the app's check may end the run -
a model's yes is a second opinion, not a veto, and a model that types the words and says "done" without saving is
exactly the false success this app exists to remove. A model's yes counts on its own only when the ask named nothing
to check, and only when it was shown the screen. Every disagreement between the two is
recorded on the step it happened and in the run's evidence report, because that is how we find out which one is
wrong.

## Two kinds of step

A skill is one list of steps, and every step is one of two kinds.

**Deterministic.** A click, a keystroke, a menu path, an export. The same every run, replayed with no model.

**Generative.** A value that has to be produced fresh: a description, a title, a colour judged against a picture.
It is stored as a slot - a prompt, the shape of the answer, and the facts the run already knows - and filled at
run time by whatever can write it.

A slot is found by evidence, not by guessing what looks like prose: the same task recorded twice. A typed value
that came out different the second time, and is not a path or a number, is a slot. With one recording every step
is deterministic, which is the honest answer, because nothing has shown yet that the value varies.

At run time a slot is filled before the run touches anything: a value given for this run wins, then a pinned
value, then the configured model. With no model configured the run stops at the first slot and says which value
it wanted. It never types last week's words and calls that a success.

## What is proven, and what is not

`docs/STATUS.md` is the ledger. In short:

- The decision table's order, confidences, stop-and-say-why path, and ask-once-then-remember path are covered by
  the engine's unit tests, which run on any machine.
- The two halves on a real Windows window - the policy stopping at the one step it does not know, then finishing
  on a second run with nothing configured - are run by the Windows suite.
- A model is consulted for real by the `model` workflow, which runs a model on the runner itself.
- The anchor is recorded and used: a control's position inside its window is stored when the recording knows the
  window's rectangle, and rule 1 acts on it at 0.97 when the window has moved and the control has not. Measured on a real
  window at eb2945d: the test target's Save button was 24,243 inside a window at 232,200; the window was moved to
  112,110 and the decision was `geometry` at 0.97, `window-moved`, with the step run and the file written.
- Not built: rule 3 does not focus the window, it waits for the control to appear.

## Where the pieces live

| Stage | Code |
| --- | --- |
| The decision table | `src/Dastur.Core/Policy/Policy.cs` |
| Perceive | `src/Dastur.Windows/UiaObserver.cs`, `src/Dastur.Windows/Evidence.cs` |
| Resolve | `src/Dastur.Core/Policy/`, `src/Dastur.Core/Targeting/ElementMatcher.cs` |
| Act | `src/Dastur.Core/Replay/ReplayEngine.cs`, `src/Dastur.Windows/WinInput.cs` |
| Verify | `src/Dastur.Core/Replay/AssertionEvaluator.cs` |
| Learn | `src/Dastur.Core/Learning/Promotion.cs`, `src/Dastur.Core/Compile/SkillCompiler.cs` |
| The consultant | `src/Dastur.Windows/ModelPolicyConsultant.cs`, `src/Dastur.Windows/ModelHealer.cs` |
