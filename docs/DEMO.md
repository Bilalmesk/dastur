# The demo

The promise is one sentence: **you do the job once, and it does it forever.** This folder holds one run that shows the
sentence is true end to end, on a real Windows desktop, with a photograph of every stage and one file of numbers.

```
dotnet run --project src/Dastur.Demo
```

It takes about half a minute. It writes into `./demo` and it exits 0 only if every stage held. Nothing needs a key, a
network, an account or a model you have to install: the model the heal stage asks is a stand-in on the same machine,
answering the same request over HTTP that a real one would get.

## What it drives

A real application with a real window: `tests/Dastur.TestTarget`. A field called Body, a button called Save note, and a
line that says where the note went. The demo types with real keystrokes and clicks with a real mouse, the way the
recorder watches a person.

## The six stages

| Stage | What it does | What has to be true for it to hold |
| --- | --- | --- |
| 1 teach | does the job by hand: types the note, presses Save | the recording compiles into a skill |
| 2 compile | writes the skill to `demo/demo-skill.json` and reads it back | the file holds the typed words and the step that presses the button, and it validates |
| 3 replay | runs that file with a healer attached | it verifies, **and the run made 0 model calls** |
| 4 break | starts the same application as an update leaves it: the button is called Store note and is somewhere else | the control the skill knows is no longer one the engine would take, and the renamed one is on screen |
| 5 heal | runs the same file again, unchanged | it verifies **as healed**, the run made a model call, and the repair names both what was lost and what was found |
| 6 outcome | reads the file the application wrote, and opens it where a person would | it holds exactly the words that were typed |

Stage 3 is the one that is easy to fake and hard to earn. The healer is attached and available the whole time, so the
number is not zero because nothing could have asked - it is zero because nothing was missing. That number is counted in
`ModelPost.Send`, the single method this program sends a model request through, so it cannot miss a caller that nobody
remembered to update.

**Stage 3's zero is credible because stage 5 in the same run makes the same counter move** - the same sender, against the
same stand-in, in the same process - so the instrument is proved live at the moment stage 3 recorded nothing. A zero on
its own has two possible causes: nothing was missing, or the counter could not have moved if it wanted to. Stage 5 is
what tells them apart, and without it the zero would have to be taken on trust.

Stage 5 is the other half. The healer is given the controls on screen and a picture of the screen, and it answers with a
proposal. It never touches the mouse or the keyboard: the engine applies the proposal and then the run's own checks
decide whether it worked. The run only says `verified-healed` if the checks pass.

**Stage 4 is evidence that the check fails on a broken application, not evidence that a check exists.** It asks the
engine's own question - of everything on the screen, is there one control it would take as the one the recording named -
and the assertion is the answer to that question being *none*. Finding the renamed control is the second half and it is
not the assertion: it is what makes "none" mean "the application changed" rather than "the application is not there".
A stage that only asserted the renamed control exists would pass on a screen where both buttons were present.

Stage 6 is the one that makes the other five mean something. It does not ask the skill, or the run, or the report
whether the work was done: it opens the file the application wrote and compares it with the words the demo typed. Both
of those are the demo's own - the path it set for the application, and a constant in its source - and neither comes from
the skill's record. A skill that saves nothing and says it saved would pass stages 3 and 5 and fail this one.

## The stand-in model

The heal stage asks a model, and a demo that needs a key is a demo nobody runs. So the demo starts a small HTTP endpoint
on a random port of `127.0.0.1` and points the app's own healer setting at it. It answers a chat-completions request
exactly as a model does, choosing the control from the list it was sent - which is what the real one is asked for.

That makes the heal stage a real request, over the network, through the same sender as any other, counted. What it does
not do is think. A real model given the same list may choose differently, and that is why its answer is a proposal the
policy judges rather than an instruction the engine obeys: the app already records what happened when a confident model
picked the wrong control, in `docs/HEALING.md`.

To run the heal stage against a real model instead, set the two settings the app itself reads and the demo's stand-in
is simply not consulted:

```
DASTUR_HEAL_BASE_URL=http://localhost:11434/v1     # any OpenAI-compatible endpoint
DASTUR_HEAL_MODEL=qwen2.5vl:7b
DASTUR_HEAL_KEY=...                                # only if the endpoint wants one
```

The demo does not read those today: it always points the healer at its own stand-in, so the run is repeatable on a
machine with no model on it. The two settings are listed because they are what the app uses when a person's own run
heals, and the same code path is what answers here.

## What it writes

| File | What it is |
| --- | --- |
| `demo-report.json` | every stage, what it found, the model calls, the heal's two control names, and the outcome |
| `demo-stage-1-teach.png` | the task just done by hand, and the line the application wrote |
| `demo-stage-2-compile.png` | the compiled skill, open in Notepad |
| `demo-stage-3-replay.png` | the replay, after it verified - the same screen as stage 1, because the file did the same job |
| `demo-stage-4-break.png` | the updated application: the same job, a different button |
| `demo-stage-5-healed.png` | the healed run, after it verified |
| `demo-stage-6-outcome.png` | the file the application wrote, open in Notepad: the words that were typed |
| `demo-skill.json` | the skill itself, as a file - it is what stages 3 and 5 run |
| `demo-target-output.txt` | what the application wrote |

A stage whose screen could not be photographed does not hold, and says so: a report that reads like evidence and has no
picture behind it is worse than one that admits the machine it ran on had no desktop. The same rule decides what each
picture is of: stage 6 opens the file the application wrote rather than photographing an empty desktop and calling it
the file, and stage 4 photographs the renamed button rather than the desktop it is on.

## Where this runs on its own

`installer.yml` runs this on a Windows runner and puts the report and the pictures on the `ci-installer-evidence`
branch with everything else the installer proves. A demo that only works when its author runs it is a story; the point
of running it there is that the claim is measured on a machine nobody has touched.
