# Notes

**What Dastur is for, in one sentence.** Dastur is the only one of the five desktop agents that has the recording, the
screen, the process list and the window tree in its hand *before* it acts - so it can name the condition that is about
to break the run instead of discovering it afterwards, and it is the only one that can refuse to claim success when it
has no check that could have failed.

The four it is measured against are model-driven: they look at the screen again every time, so a renamed window or a
moved monitor costs them nothing but latency, and they are slow and never quite the same twice. Dastur replays a
recorded skill in 192 to 339 ms with no model, which means it is fast and it breaks when the world moves. Matching them
is not the goal and never was. Every decision after this one should be recognisable as serving the sentence above: name
the condition, and do not claim success without a check that could have failed.

Things this project learned the hard way, written once so the next person does not learn them again.

## An assertion has to key on something that identifies the thing it asserts about

A check that reads words, text or presentation is a check that can pass on a coincidence, and a check that can pass on
a coincidence is worse than no check: it is a green that says the app is right when nobody has looked.

Three times in one day, in three different costumes:

- **A check that greps for a line gated behind another switch, and reads zero as a measurement.** The line was real,
  the switch was off, the grep found nothing, and the check reported a number - zero - as if it had measured
  something. Nothing was ever measured. (This is the "no healer model is configured" green: the test was listed as
  passed in 8 ms because the environment it needed was set on a different step.)
- **A check that compares text two different runs can produce identically.** The shelf's "a run from outside showed
  up" waited for the card's words to change; two runs that both take 262 ms with "just now" on both are the same
  words, so it waited forty-five seconds for a change it could not see, and went red on a run that had worked.
- **An injection that was overwritten before it could be observed.** The record was written, then the thing that
  would have read it replaced it, and the check concluded from what it found afterwards.

The rule under all three: **key the assertion on something that identifies the thing it is asserting about** - an id,
a count, a pointer, a hash - and make sure the check can fail at all. Words, text and presentation repeat. A run has
an identity; its words can repeat.

## A check waits for a condition, never samples a moment

Four checks failed in one day, and every one of them was the same thing from a different side: a fixed delay, a read,
then an assertion on the read. A fixed delay followed by a read is a race with a comment on it.

The only form that does not race is: wait for a condition, bounded, then assert on the condition. So a check in the app
goes through `WaitFor(name, bound, condition, neverHappened)`, which polls until the condition holds, records how long
it took, and throws the sentence naming what never became true - including when the bound runs out, because a wait that
returns at its bound has failed whatever it then reads. No bare delay followed by a read, anywhere.

Three rules come with it:

- **The failure message names the condition that never became true**, never a downstream number. If a check's message
  is a count, a length or a step total, the check does not know what it was waiting for. All four of today's failures
  printed a number.
- **A wait that returns at its bound has failed, whatever it then reads.** `20038 ms of a 20000 ms bound` is a condition
  that cannot hold wearing a number, and so is a screen that never stopped changing, a title wait on a window with no
  title, and a handle wait on a window with no handle. The helper throws at the bound with its own message; the two
  PowerShell waits in the installer throw too. This is the cheapest version of the rule there will ever be: one branch
  in one function, converting a judgement someone has to make into an error the code makes for you.
- **A probe that borrows the live page must do it in one script.** The page redraws itself from the app's state between
  two round trips - a run writes history, the app notices the file change and posts the state back - so a mutation made
  in one call is gone by the next. The first version of the panel-head probe set the old head, read the live one back,
  and the run went red saying the check could not tell them apart. It could; the probe was the race. Set, read and
  restore inside one script, and define the measurement once so the probe tests the thing that runs.
- **Prove a condition can fail before you trust it.** Run it against the state where it must be false - not the state
  you think is false, the one you can produce: unplug the panel, delete the reason, point it at the old build. If no
  false state can be produced, it is not a condition, it is a hope. Five conditions were trusted without this in one day
  (the 700 ms delay, the half-the-bound warning, the title, the handle, the JSON-escaped Contains) and each cost a run;
  the two that were proven first - the recording's field and the installer's waits - took ten minutes and saved one.
  Where the false state can be made in the page, the check makes it itself: the panel-head check renders the old
  two-column head and a verdict with no reason, requires the measurement to complain about both, and puts the panel back.
- **The page answers in JSON, so a condition must ask for a plain word.** `ExecuteScriptAsync` returns the script's
  result escaped, so `v.Contains("\"reason\":\"shown\"")` can never be true: the text in hand reads
  `{\"verdict\":\"line\",...}` with backslashes in it. Ask the page for a bare token (`line|shown`) and compare that.
  This cost a red run one commit after the rule about waits that cannot fire, which is the point: the shape recurs.
- **A bound is a number with a reason.** 700 ms was a guess. Take the bound from the slowest legitimate run, record the
  observed time on every success, and treat a run that used half its bound as a warning: it is the run that fails on a
  slower machine.
- **A numeric failure message in a check is a finding**, in review, before the run happens.

This matters more here than anywhere: Dastur's claim is that a replay is deterministic and verified. A harness that
fails on sampling moments is that promise failing in its own house, and it teaches everyone to distrust red, which is
the one habit that makes a verification tool useless.

## The steps that cannot fail loudly are the ones that need a check

A launch that cannot start its program throws. So does a wait that times out, and so does an assertion that is false.
Those steps are already honest: their failure is loud, it names itself, and it stops the run.

The steps with a silent failure mode are the other three - press, type, click - plus geometry, which is not a step at all
but the thing that decides where a press goes. SendInput returns success when Windows drops the input at an integrity
boundary; a press at a stale coordinate lands on whatever is there now; a click on a window that has moved does nothing
and says nothing. Those are the cells in the restore matrix that can report success while doing nothing, and they are the
ones a post-condition has to land on.

It follows that a post-condition is already free wherever the step throws, and the work is not "add a check to every
step". It is: for the steps whose failure is silence, the run's verdict cannot rest on "nothing threw". And where a skill
has no check that could have failed for such a step, the honest verdict is not "verified" - it is "ran, and nothing here
could tell whether it worked".

## A fixture named after the thing being checked is a fixture written to fit the code

Two tests held a fault in place tonight, and neither was wrong about the app - they were wrong about the world.

- the save leg read the sentence for a fixed reason code, so splitting one sentence into four made the leg compare
  against the wrong case;
- `ReasonOwnershipTests` added a fake process called `a-window-that-never-comes` so that the engine's "is this process
  running" check would answer yes. The check was asking about the *window title* as though it were a program name - the
  bug - and the fixture was shaped to make that answer come out right.

The rule: a fixture describes something a person could have on their machine, or it describes a line of our code. A
window title is `Untitled - Notepad`, a control is `Save everything`, a program is `notepad`. A name like
`a-window-that-never-comes` is the test telling you which branch it wants, and a test that exists to make a branch take
will resist the fix that removes the branch.

The mechanical form, because a memory exercise is not a guard: grep the suite for fixtures shaped like the code's own
vocabulary - hyphenated phrases that read like identifiers, names built from the thing under test, and any setup whose
only purpose is to make one branch take. Each candidate gets one question: could a person have this on their machine? If
not, it is rewritten against a realistic shape or deleted, and a deleted test that was only proving a branch is a gain.

## A recorded verdict may only come from a run that measured the app

The measurement legs write their verdicts to a record, and the record becomes the thing every later run is compared
against. That makes one failure mode expensive: writing the line from a run that was broken for a reason which is not the
app - a stub that did not build, a runner without the right compiler, a precondition that never held. The artefact then
becomes the truth, and the next honest run is the one that looks wrong.

So a verdict is written only when the leg's own preconditions passed and the run was not the runner's fault: the press
arrived, the history exists, the stub was built. If a leg is red for a reason that is about the machine, the record stays
as it was and the run is not a measurement.

## What the tray says in each language

Windows draws the tray's sentences, so they have no page around them saying whose program this is. That makes the
language they arrive in part of the message, and the rule has two halves:

- **English keeps the engine's sentence.** An English reader wants the detail - which control, which file, what Windows
  said - and a bug report should be quotable.
- **Arabic says what the person can do, and the window carries the rest.** An Arabic reader gets an instruction, not a
  diagnosis in translation. The skill's name stays in the headline, where the person looks first.

The fault this exists for: the timetable notification was announcing a failure with the engine's own English underneath
an Arabic headline - `"whenever it feels like it" is not a schedule this can read` - one line below a sentence that had
just been fixed for exactly that reason. It surfaced in the tray because the tray is where the app speaks with no page
around it, but the fault is "English text reaching an Arabic window" and it can arrive anywhere.

So the guard is not scoped to the place it was found. `TrayArabicTests` calls every sentence the tray class can draw, in
Arabic, and fails on any Latin word in it; a second test fails when a public sentence is added to the class without a
case in that list. A guard scoped to the one place a bug was found catches only that bug.

**The guard was made to fail before it was trusted.** An assertion nobody has seen fail is a comment with syntax, so both
halves were broken on purpose and watched:

- the Arabic timetable body was pointed back at the engine's English, and the first test failed with
  `timetable, body for one carries English (the,engine,English,detail): the engine's English detail` - it named the
  sentence and the words, which is what makes a failure actionable rather than a red X;
- a public sentence was added to the class with no case in the list, and the second test failed showing
  `["NotYetGuarded", ...]` against `["RunFailed", ...]`.

Both mutations were reverted and the suite went back to green. A guard that has only ever passed is a guard whose
failure mode is unknown - and the failure mode is the only part that will ever matter.

## A check may depend on the app's behaviour and on nothing else

Three checks failed in one night, in two projects, and they were one fault: each depended on something the run does
not control.

- a fixed sleep in another project's settings harness, standing in for "the window has settled";
- the readiness wait that replaced it, which still needed the machine to get there in a particular order;
- and here, the Arabic schedule chip: the check demanded a numeral in the next-run tail, and at 21:52 UTC the next
  Monday-or-Thursday 09:15 is two days away. Arabic says that as بعد يومين - a dual, no numeral - so the check threw on
  correct Arabic. Two assertions above, the same check lists بعد يومين among the window's own sentences.

The rule that falls out is short: **a check may depend on the app's behaviour and on nothing else. If it needs a
duration, an ordering or a time of day to pass, it is measuring the runner.** A check like that is green for months and
red at the hour nobody is watching, which is worse than a check that is honestly broken.

The third instance has a second half worth naming, because it is how the fault got in: the check was written against one
example rather than against the rule. It had seen the tail as "in 3 hours" with a digit in it, so it required a digit -
while the rule it was enforcing is "a numeral keeps its own direction, and the tail is one of the window's own
sentences". Written against the rule, the same check reads the marking from the time, which is always four digits and
always drawn, and accepts every phrasing the table allows. When a check and a sentence disagree, the first question is
which of them was written from an example.

## A screenshot is evidence about layout, not about text

Twice in one day a picture was read as showing a defect that was not there. The Arabic rail label `السجل` looked like
two disconnected letters; measured, it fitted its box exactly and a native-resolution crop showed the word complete. The
Arabic wizard's heading looked like it had lost its first letter and its body looked like bad grammar; at 100% it read
`تحديد موقع الوجهة` and `أين يجب تثبيت Dastur؟`, both correct, and two defects were nearly filed against a correct
translation.

Arabic glyphs joined at small size lose exactly the strokes that tell one letter from another, and an upscaled image is
a guess about pixels that were never there. So:

- **Layout from the full window.** Clipping, overlap, alignment, scrollbars: the whole screenshot is the evidence.
- **Text only from a native-resolution crop.** If a string looks wrong at any size, crop that region at 100% and read it
  before writing it down. If it still looks wrong, measure it (a label's width against its box) rather than squinting
  harder.

Two false defects in a day is the point where the method is cheaper to change than the reading.

Two questions to ask of any new check before it lands:

1. What exactly is being identified here, and can two different situations produce this same reading?
2. If the feature were broken in the way this check exists to catch, what would the check print? If the answer is the
   same as when the feature works, the check is decoration.

## A proof line that names the wrong program is the same fault as an empty field that reads like an answer

The read-back of the note printed `read back from Document "Dastur" #RootWebArea in msedgewebview2 of 31 control(s) in
'notepad'`: this app's own page, named as the note in notepad, because the control list for a program with no window
falls back to whatever window is in front. The line was specific, plausible and wrong - which is the worst shape a proof
line can take, because an empty field at least looks empty. A reader of that line would have concluded the words landed
in a note that was never opened.

So: a line that says where it looked has to take where it looked from the thing itself rather than from what it asked
for, and a list that falls back has to say it fell back. A proof line that names the wrong program is the same fault as
an empty field that reads like an answer.

## A sentence nobody can see is a sentence somebody will believe is on screen

`scripts/check-strings-reachable.py` reads both string tables and asks whether anything in the program asks for each
sentence. It caught two real mistakes in one evening.

The first was an Arabic sentence that no code path produced: the table said the window would say one thing, the window
could not say it, and a person reading the table would have believed it was on screen.

The second was worse and it was mine, twice in one edit. A line-based rewrite of the table hit the two places the page
*calls* the sentence and replaced them with the sentence's definition, so the function that builds the ask question became
a definition that nothing called. The page still loaded, the table still held the sentence, and the only symptom would have
been a question that never appeared - at the moment a run stopped to ask a person something. On screen it would have looked
like the app going quiet: no question, no answer, and a run that appears to hang on a decision nobody was asked for.

That is why the check exists and why it fails rather than warns: a sentence in a table is a promise about what the window
says, and nothing else verifies the promise. Do not delete it because it "only" checks strings.

## A wait asks the screen often while a window is arriving, and rarely after that

A wait for a window asked 545 times in fifteen seconds. Almost every window that is coming comes within the first
second, so the other fourteen seconds were a second and a half of work spent looking at a screen that had not changed,
and a person watching a skill run hears the fan before they see the window.

The poll is therefore not a constant: 25 ms through the first second, 100 ms to five, 250 ms after. The moment the
window is noticed does not move, because the first second is untouched - what falls is the cost of noticing it. The
change is measured on the runner the same way everything else is: the same two skills, the same bounds, built from the
commit the push builds on and from the push itself, with the check count read out of the run's own record and the cost
read as the CPU the process spent, sampled while it ran because a process's CPU cannot be read once it has exited.

The rule: **a number the app spends is measured against the same run without the change, and the half that must not
move is measured too.** A poll rate is a cost, not a promise; the promise is that the window is seen when it appears.

## A run has three verdicts, and the third one is the honest one

"Verified" meant every step was done and no check failed. For a press, a click, a typed key or a typed word, both of
those can be true while the step did nothing at all: nothing throws when a press misses, so the run walks to the end and
the record says it worked. That is how a press that landed and changed nothing was recorded as verified on the runner.

A run now ends as **verified**, **failed** or **unverified**. Unverified is not a failure - the work was done - and it is
not a success: this run cannot tell the two apart, so it does not claim the second. It lands in the record, not in the
tray: an unverified run did what it was told, and a balloon for that is the app asking to be thanked for its honesty.

What counts as a check for a silent step is the whole design. Only a check the step could change counts, and a window
being present never does, because the window was on screen before the press. Text on the control the step typed into, a
file, a program, an element that appeared or went, a control's value: those count. The rule lives in `SilentSteps`, and
it is read when the run ends rather than stamped into the skill when it was recorded, so a skill taught before this
existed is judged the same way as one taught after it.

The measure of the work is the rate, not the verdict: how many skills come out unverified. That number may only fall
because the compiler learned to notice something - a press that closed its window, text that appeared - and never
because the definition of a check got looser. `docs/unverified-rate.txt` holds it over the skills this repository ships
and a test fails when it moves, so the next person has to say which of the two happened.

## Soundness before power, and the rate never buys a check

A check a compiler adds for a step that can fail silently has two properties, and they are not equal.

**Soundness:** it does not fail when the work actually succeeded. **Power:** it can fail when the work did not. A window
being present is perfectly sound and completely powerless - that is the press recorded as verified with nothing checked.
Element-gone inferred from a recording that never recorded a window closing is powerful and unsound: the press may have
closed the dialog, or the person may simply have switched windows, and the check cannot tell. It would fail on a correct
run, and an unsound check is worse than no check, because it teaches the person that the app's verdicts cannot be
trusted - the one thing this work exists to establish.

So: soundness first, always. A check that cannot fail is worth nothing; a check that can fail wrongly is worth less than
nothing. The unverified rate is the measure of the work, and it may only fall because the compiler learned something the
recording actually shows, never because the bar moved and never by buying a check with soundness.

## A number nobody diffs is a number nobody reads

Three things in this repository are the same idea: a fact about the app that is written down, checked on every run, and
that fails the run when it moves without the file moving. They live in `docs/` and they are:

- **`restore-verdicts.txt`** - what each restore measurement leg last said. A verdict that moves without the line moving
  fails the installer run and names both.
- **`unverified-rate.txt`** - how many of the skills the app ships cannot say they worked. A rise fails outright; a fall
  moves the file with a line saying what the compiler learned.
- **`FIXTURE-SWEEP.md`** - what the sweep for fixtures written to fit the code found, and the date. The next sweep is a
  diff against it rather than a fresh judgement.

The fourth one belongs here, in `docs/`, with the same two properties: a recorded value, and a check that fails when the
value moves without an explanation. A new file in a new place with its own conventions is how a pattern turns into
archaeology - so when a fact is worth measuring once, it is worth measuring the same way as these three.

## A check whose reference moves with the thing it compares measures nothing, and says so quietly

The poll measurement compared the app as it is with the app as it was, and took "as it was" to be `HEAD^`. That is the
commit before the one being built, so the moment the change landed, `HEAD^` held the change too: both halves were the
same program, and the comparison printed a difference of zero in the shape of a measurement. Zero difference reads as
"no change", which is exactly what a real measurement would have said if the change had done nothing - the instrument
fails silently, in the shape of a good answer.

The reference is pinned now, in `docs/poll-baseline.txt`, and the run fails when the pinned commit cannot be resolved or
will not build, with a sentence saying which. Two properties make the pin trustworthy: the commit has to stay reachable -
an ancestor of main that nobody rewrites - and the harness has to say so in words when it cannot find it, because a
pinned reference that silently stops resolving is the same failure arriving a second time in a different costume.

The rule: **a comparison's reference is a recorded value, not a relative one.** `HEAD^`, "the previous run", "the last
time" - anything that moves with the thing being compared - turns a measurement into a mirror.

## When one word in the vocabulary contains another, every comparison is by token

"Unverified" contains "verified". A check that asks whether a card's class mentions "verified" passes on the card that
says the run could not be verified - the check agrees for a reason unrelated to what it is checking, which is the same
fault as a flag with several questions in it, or a summary standing in for the type. The card read compares class tokens,
never substrings, and the same rule applies wherever a vocabulary grows a word out of another.

The way to find this fault is to try to make the check pass on the wrong input: feed it the card that should fail and see
whether it does. A check nobody has tried to break is a check nobody knows the shape of.

And the other half of the same lesson: a check asserts the invariant parts and prints the measured ones. "Ran, nothing
checked in 120 ms" has one measured number in it; asserting it makes a correct card fail on a slower machine for a reason
unrelated to the verdict, and teaches people to re-run rather than to look.

## The runner is not the machine you build on

Twice in one night a measurement went red on main, and both times the fault was the harness meeting the runner for the
first time: a field that is empty exactly when the run succeeded, and a baseline commit that was not in a shallow clone.
Neither was findable by reading the code. So the differences are written down, and every new measurement is checked
against this list before it is pushed:

- **The clone is shallow** - two commits. Any commit older than that is not there; fetch it by name rather than assuming
  a relative reference (`HEAD^`, "the previous run") points at what you meant.
- **It is Windows and the suite is not.** The App project - the page, the string tables, the mapping from a record to the
  word on a card - cannot be proved by the tests that run on Linux. If the claim is about what a person sees, the proof
  belongs on the runner.
- **Nobody is there.** No interactive prompt, no one to click: a step that waits for input waits until the job times out.
- **The only way out is the evidence branch.** A step's output that is not written to a published file is invisible, and
  an invisible failure looks like a pass.
- **The screen is small and there is no real desktop** - 1024x768 at 1x, windows that exist but nobody looking at them.
- **Earlier legs leave processes behind.** A second Dastur holds the hotkeys and makes the uninstaller fail; a stub from
  one leg is the window another leg finds first.
- **A run's log speaks only for the head it ran on.** Two branches in flight are fine; what is not fine is attributing one
  run's evidence to a branch state that changed after it started. So evidence says which head and which run it came from,
  and a merge takes the run whose log you actually read.
- **Timings are slower and they vary.** Assert the shape of a line and print the number; never assert the number.

The rule under it: **a harness change has every failure mode a product change has, and the cheapest way to find them is
to run it where it will run.** The list is what turns "I will remember next time" into something the next person can
follow.

## Main is not the place to try a new measurement

The workflow runs on a push to main and on a push to a `checks/**` branch, and its own comments say why the branch exists:
that is where a check is proved, and only main or a tag may put a build at the front door. The path was there the whole
time and nothing made anybody reach for it - which is the same fault as a guard that cannot fail, and it cost three red
runs on main in one night.

So a change to the harness - a new proof, a new measurement, a change to how the runner builds something - gets a
`checks/` branch and its own run before it goes anywhere near main. Main stops being where the measurement is tried, and
every red on main is a red about the app.

This is the environment list one step further: the runner is not the machine you build on, and main is not the place you
try a new measurement.

## Waiting for a window is an event, not an interval

Any poll has a gap, and a window that opens and closes inside the gap is not seen at all - and the wait then reports, with
full confidence, that it never appeared. Recording how often the app looked makes that honest; it does not make it right.
The person whose skill has a short window is still told their run never happened.

So the end of this road is not a better interval. The app already speaks to the UI Automation layer that raises the
window-open event, so the wait can subscribe to it and stop guessing.

Three things to get right when it is built, because this is how the fix usually fails:

- **Subscribe first, then check the state once, then wait.** A handler attached after the fact misses the window that
  opened while it was being attached, and the wait then sits there certain that nothing happened. Subscribe, check, wait,
  in that order.
- **Measure what the handler costs the program being watched.** Cross-process UI Automation handlers arrive late, arrive
  more than once, and in some applications slow the target down. So the test is not only "did we catch the blink" but
  "did the program behave the same with the handler attached as without it". Trading a missed window for a slower
  program is a bad trade, because the person feels the second one.
- **Keep the interval for what it is good at.** Until the event wait exists, the interval stays fast while there is
  evidence a window is on its way and widens when there is none, and every failed wait says how often it looked.

## A state observed now can only support a claim about now

"Is not running, so its window never appeared" takes a fact about this instant and asserts an absence over the past. It is
false in exactly the case a wait cannot see: the program that opened its window and closed again before the wait began.
The honest sentence says what is true - the program is not running now, so its window is not on the screen - offers what
the reader can do, and admits the past is unknown rather than filling it in.

This is the third costume of one fault in a day. A poll that looked a few times and reported "it never appeared" is the
same shape; a search that could only return a prefix and answered "nothing" is the same shape. The sentence was about an
interval, or a history, and the evidence was about an instant.

The rule: **before writing a sentence about what did not happen, ask what was actually observed, and for how long.** If
the answer is "one look, now", the sentence is about that look.

## A check that knows one wording is right about one wording

Three times in one night a check could not disagree with the program, and each time in a different costume:

- **A print that never fired.** The measurement read the check count out of the run's reason, and a run that succeeded has
  no reason, so the first thing it measured on a working wait was an empty string.
- **A guard that could not fail.** The comparison's reference was `HEAD^`, which moved with the thing it compared, so
  both halves were the same program and the difference was zero in the shape of a measurement.
- **A check that matched a phrase.** The blink leg rejected a correct sentence because it looked for the word "looks",
  which belongs to the other sentence. The app had done the right thing and the check was too narrow.

The rule: **assert the shape both cases share, not the wording one case happens to use.** A count and a gap survive being
written in better words later; a phrase does not. And the way to find this fault is always the same - try to make the check
pass on the wrong input, and try to make it fail on a right one.

## An instrument's name is part of the instrument

A leg named "a control found where it was recorded" read the record's reason code, and when a run started carrying
"no-check" - a fact about the verdict - the leg reported that the decision had changed between two identical passes. The
name said one thing and the code measured another. The same night, in another project, a print labelled `minus1` emitted an
active count, and a row count was printed from an unpadded height while the work was done on the padded one. Both produced
leads that survived a whole report before being retracted.

The rule: **a measurement whose label and value disagree will be believed anyway, which makes it worse than no
measurement.** The test for a check is not whether it passes, but whether its name and its assertion are about the same
field. Read the name, then read what the code touches, and if they differ, the name is a lie the next reader will trust.
