# What has actually been run

This file exists so nobody has to guess which claims are measured and which are not. Every number below came from a
run whose output is still on an evidence branch: the newest run sits at the root of `ci-*` branches, and the last five
are kept under `runs/<commit>/` so a claim can still be checked after the next run has landed. The first version of
that publishing step deleted the directory it was about to publish - the checkout that brings the script in also
cleans the workspace, and it ran after the files were composed - which failed loudly as a red build rather than
publishing nothing quietly. The short version is at the top;
everything under it is the record, newest last, with the numbers each claim was measured at.

## Where this stands

Dastur is a Windows program with a shelf of skills. A skill is taught by doing the task once, and it runs from the
window, from a key, or on a schedule - with no model in the loop, which is the whole point: the same work a model takes
12.9 to 257 seconds to work out replays in **192 to 339 ms**.

Everything below was measured in the **installed** app on the Windows runner, from the one setup .exe, and the run that
measured it is still on an evidence branch. What a person can rely on now, in short:

- **Teach it, run it, keep it**: a hand teaches a skill and it replays `verified`; it starts from the window, from a key
  and on a schedule, and a run that is going can be stopped and says it was stopped.
- **The whole loop, once, on one screen**: a task recorded by hand replays `verified` in **417 ms with 0 model calls**;
  the same skill, unchanged, against the same application with its button renamed and moved, replays
  `verified-healed` in **5747 ms with 1 model call** that names both the control it lost and the one it found; and the
  file the application wrote holds the words that were typed. Six stages, six pictures, one report.
- **It says what went wrong**: a failed step says which step, why, and which programs were open; a failure on a schedule
  reaches the person once; a fault nobody caught is written to `dastur.log` in their library and the window keeps
  running.
- **Their work is theirs**: every file is written through a temporary file and a rename, so nothing is ever half-written;
  a history keeps the newest 500 runs of a skill and the window reads only what it shows; an uninstall takes the program
  and nothing else, and installing again over the work shows the same card, byte for byte.
- **One run at a time**: a second run of the same skill stands aside, and so does a *different* skill, naming the one
  that is running - two runs driving one keyboard is how a person ends up with half a sentence in two windows.
- **It speaks the machine's language**: a fresh install on an Arabic Windows opens in Arabic, its first card is written
  in Arabic, and the steps, the assertions and the reasons a run gives are said in the window's language rather than in
  the engine's English.
- **It says when a newer one exists**: one plain read of a public file when the window opens, nothing about the person in
  the request, and one line with the download if there is something newer.
- **Their skills can leave the machine**: `dastur export` writes every skill, the index and the history into one archive,
  and `dastur import` puts it back byte for byte - a copy of what they taught is no longer a folder they have to be told
  about.

### The record, bullet by bullet

Each line below is a fault or a claim that was settled by a check, and the run that settled it is named. It is long on
purpose: it is the part nobody should have to take on trust.

Proven in the **installed** app on the Windows runner, not in a test harness:

- a hand teaches a skill: **32 recorded events became 2 steps**, replayed `verified` in **245 ms**;
- a skill starts three ways and the record says which: window **1658 ms**, key **1567 ms**, scheduled run recorded
  **4000 ms** after Windows fired the task;
- a skill can be renamed, deleted (taking its hotkey and its Windows task with it), given a key and given a time, all in
  the window; the task it creates runs `cli\dastur.exe run ... --trigger schedule`;
- a run that is going can be stopped, and stopping it records `paused` rather than `failed`: the check runs a skill
  that waits, presses the button while it is going, and the run ends at the next step boundary with the sentence about
  being stopped. It used to run the sample and rely on that taking a few seconds; when a run got forty times faster the
  press started landing after the run had finished, which proved nothing. A check that depends on a skill being slow is
  a check that breaks when the app gets faster;
- the Ask box offers Stop while it is asking and takes it away when the answer lands (the window's own report says
  so); the stopping itself is proven in the engine tests, not yet against a real model in the installed app;
- An ask that reaches a step which changes something stops before it, and the sentence says what happens next: nothing
  was changed, and doing it once by hand is how the app learns it. There is deliberately no "do it anyway" button: a
  model choosing to delete something and a person clicking yes to it in a hurry is the one flow this app will not
  build. That is a decision, not an omission.
- a skill whose program is not there says so instead of quoting the operating system, and the installed check proves
  both sentences through the installed command line on `5f8ddcf`, verbatim: *"no-such-program-here is not on this
  machine, so it could not be started"* after **15 ms**, and *"no-such-program-here is not running, so its window never
  appeared - open it, or check that the skill names the program you use"* after **2,011 ms**; *"notepad is not on this machine,
  so it could not be started"*, *"notepad started and then closed, so there was no window to wait for"*, and *"notepad is
  not running, so its window never appeared - open it, or check that the skill names the program you use"*. Before, the
  first said "could not launch notepad.exe: The system cannot find the file specified" and the other two both said a
  window did not appear in time, which sends a person looking at the wrong thing;
- a model that is set up and answers nothing produces a sentence a person can act on, not an exception: with a model
  pointed at an address nothing listens on, the window says *"It was not kept: the model could not be asked: nothing
  answered at the address it is set to, so check that the model is running and that the address is right"* - no address,
  port or exception name anywhere in it. The exception's own words are kept in the record, where they are useful;
- The Ask box answers: **506 ms** with no model, saying so in a sentence; and with a real 3b model **66,694 ms**, kept
  as a skill, with the words it was asked for in the file the save wrote;
- the sample skill replays on the runner's own Notepad in **2119 ms** with both assertions held;
- a second run of the same skill stands aside instead of racing the first: the check starts two command lines on one
  skill at once, the second says *"\"hold the line\" is already running, so this one did not start"*, and the history
  has one record rather than two. The lease is per skill per library, it holds across processes because a scheduled run
  has its own, and a refused run writes nothing: a "failed" record for a run that never started would be a lie about
  the work;
- a run in progress says so on the card of the skill that is running, whichever way it was started, and the live list
  under the panel shows each step as a sentence rather than as the engine's description of it. The check reads the page
  back after it posts the steps - the card's badge says Running, three steps are listed, the Run button is gone - and
  then photographs it. Before this the live picture was of the Activity view: the check was claiming a picture of a run
  in progress that did not contain one;
- each step reads as a sentence in the panel - "open notepad", "type into \"Text Editor\" in notepad", "press ctrl+s" -
  with the exact description the engine uses underneath it, in smaller type. The plain line is what a person reading
  their own skill needs; the control type, automation id and program are still there for whoever checks the step;
- each step of the last run shows what it cost in the panel, so a slow run explains itself instead of leaving a person
  to guess whether Dastur or the program it opened was slow: the photograph of the window on `6447bf0` shows `40 ms`
  under the step that run recorded, and nothing at all under the steps it never reached, rather than a made-up zero;
- a skill that fails on its key or its schedule reaches the person, once, and clicking that warning opens the window on
  the skill it was about: the check writes a scheduled failure the way
  a run would, and the window's own report carries the sentence it said - *"notepad note did not work on its schedule:
  the check wrote this failure to prove one reaches you"* - and says it again on the next look: no;
- a fresh install opens with a skill on the shelf, written for the Notepad on that machine: the window's own report says
  *"wrote \"notepad note\" for the Document this Notepad has (#15)"*, the file is `%LOCALAPPDATA%\Dastur\skills\notepad-note.json`
  with 3 steps, and that skill runs `VERIFIED in 566 ms` - launch 43 ms, wait 129 ms, type 250 ms, with
  `ProcessRunning("notepad")` and the note's text both holding. It does not press ctrl+s: an earlier version did, and the
  Save As dialog it opened was still on screen after the run said it worked;
- a run that cannot finish ends and says why: the check runs the window's own run path with a **400 ms** ceiling, the
  run is cut off after **434 ms**, the record is `failed`, and the card reads, verbatim: *"it stopped responding after
  under a second, after step 3 (type into Document \"Text Editor\" #15 in notepad) finished, so the run was ended.
  notepad, Dastur, WindowsTerminal and SystemPropertiesPerformance were open at the time"* (on this run: *"after step 4
  (keys ctrl+s) finished"*) - the step it last finished
  and the programs that were open, which is the part a person can check against their own screen. An earlier run named
  one window by a path (`C:\ProgramData\GitHub\HostedComputeAgent\hosted-compu...`), which is why it now names the
  program behind each window and leaves anything with a path in it out;
- the shelf still follows the record after its own folder is deleted and put back: the check deletes the library folder
  underneath the open window, sees the shelf empty, writes a skill into the recreated folder, and requires the card back
  within 2,000 ms - a watcher on a folder that went away never fires again, so without re-arming the shelf quietly
  stopped following the disk until the slow timer happened to fire;
- the shelf follows the record on disk: the window watches its library folder and re-reads when anything changes, so a
  run that happened somewhere else shows up on the card in **250 ms** where the thirty-second timer it replaced could
  leave it invisible for **26,000 ms** - measured on `5119b2e`, with the card read every 100 ms and the bar at 600 ms
  (1.5 x the 250 ms latency plus one 100 ms poll);
- a run started outside the window appears on the shelf without anyone touching it, showing its own number: the card
  reads the run's milliseconds rather than the last run the window did itself. An earlier version of this check
  compared two card texts cut at 80 characters and passed on the cut while the card still showed the old number - and
  when it was tightened the window turned out to have stopped refreshing its history entirely, because registering the
  hotkeys disposed the refresh timer. Both are fixed: the card now reads `21489 ms` - the command-line run's own
  number - where it had been stuck on `1540 ms`, and the check requires that number rather than any change. The same
  run on `6447bf0` took **20334 ms**, and the step record now says where: launch **38 ms**, wait for the window
  **20050 ms**, type **142 ms**. On `f0074ab`, with window handles instead of a UI Automation walk of the whole
  desktop, the same run from the same cold command line took **344 ms**: launch **39 ms**, wait **36 ms**, type
  **158 ms**. The twenty seconds was never the app's work - it was UI Automation being asked about every window on the
  machine, twice per run, once for the window and once for the first control. On `f3eec00`, with the window question answered by Windows instead of UI Automation,
  the same run took **20437 ms** and the twenty seconds had moved into the next step: launch **46 ms**, wait **40 ms**,
  type **20208 ms** - the same desktop walk, in the element finder. The same skill takes 251 ms when Notepad is already open, so twenty of those seconds
  are spent waiting for a window to appear. What that record does not yet say is whether Notepad was late or whether
  asking was what took the time - so the wait now records how many times it checked and how long the longest check
  took, and neither the window question nor the first control lookup goes through a walk of the whole desktop any more;
- a model typed into the window is saved beside the skills folder and read back: `self-test-model` at
  `http://127.0.0.1:9/v1`, the window saying *"Saved · Ask will use self-test-model"*, and clearing it clears it;
- the Windows suite was filtered by naming the classes to include, so the new real-window ask test ran nowhere and the
  run reported "13 tests, 13 passed" as though it had. The filter now names only the two exceptions (the replay on a
  different machine, and the live-model test), so a new class runs by default, and `scripts/check-workflows.py` fails
  when the inclusion form comes back and a class is in none of the filters;
- the ask's evidence decision now has a real-window test: a model that only ever presses Save, a real target, the app
  typing the person's own words, and the run having to end `Done` because the status line said "Saved". It prints every
  step's evidence, so a failure says what the app saw instead of only that it failed;
- the ask ends `kept` on the runner with a real model: **`Kept as "Put your text into the body field" · 2 steps`**,
  84,870 ms over 4 steps, slowest step 196 ms, and the picture shows the green line beside Do it with the four rows
  plain and timed;
- the shelf works from the keyboard, proved on the installed build: a card is a tab stop, draws a ring when it has the
  keyboard, and Enter chooses it - card 1 chosen in **0 ms** where card 0 was chosen before (bbeb8f5);
- the search box finds a skill by what it does, not only by its name, and a word in neither the name nor the steps
  finds nothing;
- the Ask box opened holding its example as a real value: a textarea was left out of the placeholder loop and fell
  through to the one that writes text into an element, so "Put the words hello into the note and save it" was in the
  box in real ink and Do it would have run the example as the person's words. Found by a check that asks whether the
  box is empty when the view opens, and fixed in 40a9fcd;
- on the installed build, opening a run in Activity showed its **3 steps in 1 ms** (44 / 39 / 201 ms) with the
  sentence saying the field was found by its automation id, the view was **0 px** wider than the window, and **0**
  runs had their mark off the skill's line (0bc2c76). The picture of that run is what found both defects: a reason
  running off the right edge, and a dot left alone above the skill's name by a long reason;
- a run in Activity opens, in place, on its steps: the number, what the step did, how long it took, and the sentence
  the policy wrote saying why that click went where it went, with the step that did not do what the skill says marked
  red. "Failed" with no step left a person with nothing to change. The installed check opens a run there and fails
  unless the steps and at least one reason are in it, and photographs what it opened;
- the page drew its shelf in **5 ms** by its own account, and said so with a real card count
  (`{"shown":true,"cards":1,"drawnMs":5,"view":"skills"}`, 4983bd6) where it used to say `cards:-1`;
- "the page has drawn" is the page's own answer now: it marks itself drawn at the end of its render with the number of
  skills it put on the shelf, and the app waits for that, with a bound, instead of reporting "shown" with -1 cards the
  moment it handed the data over. The installer check requires a real card count from that report, so a blank window
  can no longer pass as a drawn one;
- the Ask and Activity views are photographed by the installed check now, the way the shelf always has been: only the
  shelf had ever been looked at, and a view nobody has seen is a view with whatever faults nobody has seen. The app
  takes a picture of the view it was asked for (`--view`), waits for that view to be the one showing, and the report
  says which view it photographed so the picture and the report cannot disagree;
- pressing Run also selects the skill it kept, so the panel is about the skill that is running: the shelf was showing
  the card with another skill's panel beside it, which is the window contradicting itself. The job fails when the panel
  names nothing after the press;
- the installed run of `d2fb7b3` proves both: **"the installed app drew its page, with 1 skill card(s) in it"** - the
  capture path still waits for the sample - and **"the tray icon is the program's own, from the file beside it"**;
- the first skill a person sees is written **after** the window is up: reading this machine's Notepad editor took a
  moment, and the app used to do it before showing anything, so a first launch was up to twelve seconds with no window
  at all - which reads as a program that did not start. The card lands a moment later and the shelf shows it. A check
  that photographs the page still waits for it, because a picture of a shelf that is about to have a card proves
  nothing;
- the tray icon is Dastur's own, from `dastur.ico` beside the program, instead of the generic Windows application
  icon: the tray is how a person finds the program when the window is closed, and a row of generic icons is a row
  nobody can pick out. The installed check fails when the icon did not come from the file;
- the README starts with the installer: a person landing on the repository saw prose and no way to get the program. The
  link is the installer from the latest run that passed on a clean Windows machine (verified now: HTTP 200, 71,676,224
  bytes), with the two things a person needs before running it - it is not code-signed, and the link is a build, not a
  release;
- pressing that button shows the shelf: a run is drawn there - the card says Running and the steps arrive one by one -
  and leaving the person on the Ask view would show them nothing at all while their task happened. The ask job now
  fails when pressing Run does not land on the shelf, and says how long it took;
- that button is quiet, not primary: two green buttons side by side leave a person choosing between the thing they came
  to do and the result of having done it;
- the Ask view offers to run what it just kept: a person asks for a task, the window keeps it, and the next thing they
  want is to see it work - sending them to the shelf to find it is a step for no reason. The button carries the id of
  the skill it would run, the check reads it the way a person sees it, and the ask job fails when a kept run does not
  offer one;
- a tray click runs the skill **off the UI thread**: a run drives another window and blocks while it waits, and a
  menu item that blocked would freeze the window and hold the menu open for as long as the run takes;
- the kept name now holds the whole clause on the runner: **`Kept as "Put your text into the body field and press Save
  note" · 2 steps`**, 4 steps drawn, slowest 104 ms;
- the tray menu lists the skills, each with its key beside it, and one click runs it: it held "Open Dastur" and
  "Quit Dastur" and nothing else, so a person with skills on hotkeys had no way to see them, and a person who had not
  memorised a key had no way to run one without opening the window. The menu is rebuilt whenever the shelf changes, so
  a skill taught or kept while the window is closed appears without restarting the program;
- a kept skill's name now holds the whole clause: the runner's ask was kept as "Put your text into the body field",
  which names the field and drops the button the task presses. Names run to twelve words and 56 characters, and a
  dash is a clause break like a comma - "press Save note - you will know it worked" was leaving a name ending in " -";
- a refused step now stays in the list dimmed and struck through: the line says "2 steps" while four rows were drawn,
  and a person counting rows against that number deserves to see which of them were kept;
- the program name was read as a file name: `GetFileNameWithoutExtension("Dastur.TestTarget")` is "Dastur", so the run
  matched **this app's own process** and judged Dastur's window - a title bar and three buttons - while the target's
  field and Save button were the thing it was working on. That is what every "there is no field on this screen" meant;
- the screen it judges is the one belonging to **the program the run's own actions name** - the target of the last
  step - not the window in front and not the window it started from, because the person presses Do it from the app's
  own window and that is what is in front at the start;
- the run takes the window the person was looking at **before** the app gets out of the way, because after that the
  window in front is whatever Windows picks - on the runner that was the app's own window, and the run judged itself
  instead of the program it was working on;
- the pinning is by the window the run started on, matched by its own title before any other window of the same
  program, because a program can have more than one top-level window and the first one found is not always the one a
  person was looking at;
- the app judged whatever window was in front, and while it works it gets out of the way, so on the runner it read a
  screen that was not the program's: the words were found, the person's word for success was not, and the run was
  called stuck. The ask now judges the window of **the program it is working on**, by process, and falls back to the
  window in front only when that program has no window to read. A test holds it: a decoy window in front with a
  "Saved" line and none of the person's words, and the program's own screen behind it, has to end `Done`;
- that fix was proved against a real window and **not yet proved in the installed app** when it was written: on
  `42f838d` the window still said "not kept", and the run's own record said why - at the save after the words went in it
  found the quoted words on the screen and did not find the word "saved" - while the same decision on the same target
  app in the Windows suite found it. It is proved now: the ask job's run for `f2cc69b` is green, the window keeps the
  skill ("the window offers to run what it kept"), the step list it drew is the four steps that were recorded, and the
  Ask view's picture is on the evidence branch. The claim above is kept because the road to it is the useful part;
- the app called a run stuck after the task had worked: on the runner it typed the words, the save wrote them to the
  file, the field was cleared, the status line said "Saved" - and the app, which requires the quoted words to be on
  screen, found an empty field and stopped. A save that works usually clears the field it saved. The app now counts
  the words going in, then leaving, with the person's own word for success appearing where the run changed something;
  a "Saved" that was on screen before the run began still proves nothing, and the test says both halves;
- the ask job has been red three times on a line that called `Say`, the installer job's helper, in a job that has no
  `Say`: every check had passed, the note held the words, the picture was taken, and the job reported only "Process
  completed with exit code 1". The step now has its own `Say` that writes to `ask-proof.txt`, a `trap` that writes the
  reason before it exits, and the file is uploaded with the run, so a red ask run can be read from the evidence branch
  without the job log;
- the ask job's speed bar was measuring the model, not the app: the same code took 51 s on one run and 152 s on the
  next because the model needed more turns. What the app owns is the time each step takes on the screen - **56-70 ms
  per click on the runner, six steps, slowest 70 ms** - and that is what the job holds at 1500 ms now, with the total
  printed so a slow model stays visible;
- the Ask view printed the machine's own description of every step: the first real run showed "click Button "Save note"
  #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget" six times in the window, with "0 ms" beside
  each one, and the same gibberish inside the sentence that said why the run stopped. The step list now says what the
  Skills panel says - `click "Save note" in Dastur.TestTarget`, `type "hello from the window" into "Body" in notepad` -
  the raw description stays in the record for diagnosis, each step carries the time it actually took, and a step that
  was never measured shows no time instead of a false zero;
- the ask check's deadline was three minutes, below the slowest real ask measured on a runner (448 s): it killed the
  window mid-run and reported its own deadline as though the app had failed. The check now waits twelve minutes, its
  backstop is fourteen, the job's give-up is fifteen, and the app photographs the Ask view when it comes back so the
  screen a person watches has been looked at;
- every card carried a thin bar along its bottom, filled in proportion to how long the run took out of two seconds -
  with no label and no scale, a 5 ms run drew an empty grey line with a dot at the left end, which reads as a drawing
  fault. The card already says the time in milliseconds, so the bar is gone;
- the mark beside a run in the panel's last-runs list follows the run: a failed run has a red cross, a paused one a
  dash, and only a run that worked has the green tick - the picture on `daff252` had a green tick beside "Failed";
- a run that stopped before its first step does not claim its steps did what the skill says: the panel leaves the
  "why it went there" section out rather than printing *"every step did what the skill says"* under a failure that never
  reached a step, which is what the installed picture on `a744cf2` showed it doing;
- the picture of the installed window is taken after the page has said it drew, not after the screen stopped changing:
  the two are different, and a window that has not painted yet is perfectly still - the photograph on `d70bc35` was of a
  blank white window for exactly that reason;
- the window opens at a size that fits the screen it is on, and opens where the person left it next time: it was
  1440x900 in the middle of the screen every launch, which on the 1024x768 screen the checks run on is a window whose
  bottom and right edges are off the display. A placement saved on a monitor that has since been unplugged is not
  restored there, because a window nobody can reach is worse than a window in the middle;
- every state of the window has been photographed on every push: empty, never-run, has-run, Ask, a run in progress, and
  a failure.

What is **not** proven is in "Known limits" at the end, and it is short: no human hand has ever been recorded, apps with
no UI Automation tree fail rather than guess, and nothing observes anyone.


## Ran here, on Linux, against the engine

`dotnet test tests/Dastur.Core.Tests` - 366 tests, all passing. They cover:

- the compiler: keystroke merging, pause splitting, button-versus-field clicks, inserted window waits,
  path lifting, named parameters, assertions, and that the same recording compiles to the same steps twice;
- the matcher: automation id over name, ambiguity, process and control-type rejection, ancestor tie-breaks,
  refusal to accept a control with nothing to identify it;
- the replay engine against an in-memory desktop: a launch step that finds the program already running says so and
  starts nothing, verified runs, a skill with no steps failing with "there is
  nothing to run" rather than verifying in a millisecond, a missing control failing at its step and
  stopping, an ambiguous control never being clicked, a failed assertion failing a run whose steps all ran,
  missing parameters failing before anything is typed, the coordinate fallback being off unless asked for,
  a window wait timing out with the right message, no sleeping when everything is already present, and
  per-step timings; a wait recording how many times it asked and how long the longest ask took, on the way in and on
  the way out; one run of a skill at a time, with a second run standing aside and a refused run not being a failure;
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
  append-only;
- where the shelf is when nobody says: the person's own profile, not the directory the program was started from, and
  an environment variable still wins;
- what the window tells a person about runs they were not watching: a failure on a schedule or a key is reported, what
  they watched from the window is not, a paused run is not a failure, a failure from before the window opened is left
  alone, each is said once, several come oldest first, and a long reason is cut so the notification can be read;
- an ask that can be stopped: a person stopping it ends the run at the next step boundary with "you stopped it", a run
  that passes the ceiling stops itself and says how long it had, and an ask that finishes before the ceiling is not
  touched by it;
- the first skill a person sees: written from the control the machine has (a `Document` with an automation id, or an
  `Edit` without one), it validates, it asserts the process and the text rather than a window title that changes with
  the Notepad version, it keeps one id so seeding twice makes one card, it does not leave a Save As dialog open (no
  ctrl+s in a first card), and it survives the round trip through the file;
- a file in the library folder that is not a skill is not listed as one (a settings file kept there put a phantom
  card on the shelf with no name and no steps, which the installer check found);
- the model a person types into the window: it survives a restart, an address typed without a scheme gets one,
  no name means no model, the saved one is what Ask uses when the environment says nothing, the environment still
  wins for a single run, a settings file that makes no sense is an empty setting rather than a crash, a key is never
  written beside the skills, and the settings file lives beside the skills folder rather than in it;
- the ceiling: the windows it names are programs, not window titles with a path in them, cut at four and de-duplicated;
  a run that finishes comes back untouched; a run that never finishes is ended at the ceiling,
  asked to stop at its next step, and reported as a failure whose reason names the step it last finished and
  the windows that were open; a run that never finished its first step says that instead; a run that throws
  is a failure with its message; and the default ceiling is checked to sit well above the slowest measured
  model run (66,694 ms) rather than near it;
- repetition: two runs of the same task are one task, a run that touches different controls or a different
  application is a different one, the words that differ are lifted into parameters, only a shape seen twice
  is reported, and the oldest shapes are forgotten;
- the learning path: a repeat compiles into a real skill with assertions, sits as a pending suggestion until
  someone accepts it, is never written into the library on its own, and when it matches a skill that already
  exists, accepting it updates that skill and keeps its id so a hotkey or schedule still points at it; a
  repeat the compiler cannot give a meaningful assertion to is refused with the reason;
- the observer: off unless turned on, silent until the third repeat, one suggestion per task shape and no
  second one after a dismissal, and the only thing it writes is that suggestion - not a log of the typing;
- ask mode: one action per turn and a fresh look at the screen between them; a destructive step stops the run
  and waits for the person, including when the model itself flags the control; a control it cannot find, an
  ambiguous control, and typing that did not land all stop the run instead of being recorded as done; the
  steps it actually took compile into a skill with the same assertions a taught one gets.

The cross-machine replay is timed, and a timing bar on a shared runner is noisy: on `1f9593c` the type step took
1053 ms instead of its usual 130-300 and the run was called a failure at 1701 ms of work against a 1291 ms bar. A real
regression is slow every time, so that replay is now tried up to three times and the fastest attempt is held to the
bar. Every attempt prints its total, its waiting time and its work, on a green run as well as a red one, because the
green run is the one nobody reads and a slow-but-passing trend would hide in it. When more than one attempt is over the
bar the log carries a WARNING naming all of them, without failing: one noisy sample survives, a pattern does not hide.

The Windows projects (`Dastur.Windows`, `Dastur.Cli`, the test target, the end-to-end tests) compile in that
same build, but nothing in them has executed here: there is no Windows desktop in this environment.

## The policy on a real window, measured

The Windows suite on `d3acb57` passed 11 of 11, and one of them is the whole loop Bilal asked for:

- with nothing configured, the policy stopped at the renamed control and said why: "could not find Button
  "Save everything" ... No model is configured to ask, so the run stops here";
- a consultant was asked once, and the run verified;
- the run after that needed nothing: **verified in 520 ms**, with the decision recorded as
  `shape (0.75) this screen has been worked out before: the only button that saves (learned 2026-12-19 from a
  stand-in consultant)`.

The consultant in that test is a stand-in, because CI has no model in the `record` job. The same test uses the
real model when `DASTUR_MODEL` is set, which is what the `model` workflow does.

A taught task still replays in **980 ms** on the runner, under the 2000 ms bar. The same suite passed again on
`36d401a`, which added the anchor and the model contract.

## The policy: a decision table, with a reason for every step

Every step is decided by five rules in order - geometry, description, window, shape, model - and the decision,
its confidence and the sentence explaining it are kept in the run. The engine's unit tests cover the order, the
confidences, the stop-when-nobody-can-answer path, and the ask-once-then-remember path.

What that means in practice: with nothing configured, a run of a skill whose control is still there never calls a
model; a run whose control has moved and is not recognised stops at that step with the reason; and a run that was
given an answer once does not need to be given it again.

One thing is not built yet and is named as such in `docs/ALGORITHM.md`: the window rule waits for the control
rather than focusing the window. The other limit that stood here - geometry comparing the screen but not storing a
per-control anchor, so a moved window falls to the description rule - was wrong, and is retracted below with the run that
shows it.

## Slots: the values that have to be written fresh

A skill can hold a value that must be produced on every run - a description, a title. It is found by recording
the same task twice: a typed value that came out different the second time, and is not a path or a number,
becomes a slot with a prompt, the shape of the answer and the facts the run knows.

At run time a slot is filled before the run touches anything. A value given for the run wins, then a pinned one,
then the configured model; with no model configured the run stops at the first slot and says exactly what it
needed. The engine tests cover all four paths.

What a run does not do: judge whether the written answer is good. It checks that the value landed and that the
assertions hold.

## The window: it renders, it has not been opened on Windows yet

`src/Dastur.App` is the desktop window: one WebView2 filling the frame, drawing the interface from
`src/Dastur.App/ui`, reading the real library and history through one bridge class and talking to it over
postMessage. It builds here as part of the solution, and the two screens in `design/ui-en.png` and
`design/ui-ar.png` were rendered by Chrome from those same ui files, so the layout and the Arabic right-to-left
one are real rather than drawings of what the layout might be.

What is not proven: the window itself has never been opened on Windows. WebView2 loading the page from disk,
the postMessage bridge, the language switch inside the app, and the folder button are all unexercised. The next
Windows run has to open it and show a screenshot before any of that counts.

It has a Run button: the page asks the window to run the selected skill, the window runs it off the UI thread
through the same engine and history the command line uses, with the trigger recorded as app rather than as a
person, and the page redraws from the history on disk instead of from the message it was sent. That path is
compiled and reviewed but not yet exercised on Windows either.

## Ask mode: the adapter is proven, the model is not

The rules around ask mode are tested, and the model adapter is proven against a stub endpoint that speaks the
same shape a real one does: it sends the goal, the numbered controls on screen and a picture when there is
one, sends the key as a bearer token when a key is set and nothing when it is not, reports an HTTP error
instead of swallowing it, refuses an answer that names a control it was never offered, and refuses an answer
that is not an action at all.

**A real model has now been called, and it did not work yet.** The `model` workflow runs a model on the Windows
runner itself - no key, no vendor - and asks it to drive a real window. On the run for `2a09c43`, both models
were asked and neither produced a usable action:

The first run (`2a09c43`) was a failure on both legs: neither model produced a usable action, one answered with
prose and the other with a broken object.

The second run (`18eef69`) added one repair turn and a parse that names what was wrong, and it changed the picture:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b`, text only | **produced valid actions** for the first time, eight of them, 17-20 s each - then looped: save, type, type, save, type, save, save, save, never answering "done", and stopped when the step budget ran out. The file was written, and nothing was kept, because the run did not finish. |
| `qwen2.5vl:3b`, with a picture | the picture was accepted this time and it acted twice - but its first answer after the repair was the schema copied back verbatim, pipes and all: `"action": "click|setText|keys|launch|wait|done|lost"`. |

So the small model can act, and it cannot stop, and the vision model copied our schema. Both are the contract's
fault rather than the models' ceiling, and both are now fixed: the schema shows one concrete value in every field
and the allowed actions are given as a sentence instead of a menu, a model that takes the same step three times
without anything changing is stopped as `stuck` instead of spending the budget, and the prompt says to answer
"done" when the screen already shows the goal. Whether that is enough is what the next run of the `model` workflow
measures - with a 3b, a quantized 8b, and the vision model, each on its own runner.

Timings worth knowing: a 3b on a CPU takes 17-20 s per turn, and a 3b vision model 75-85 s per turn with a
screenshot. That is the cost of the front door, and it is why the second run of any task must not need it.

### The third run: three models, one shared failure, and it was ours

`475c582` ran three models at once, each on its own runner. All three produced valid actions - the contract fix
holds across 3b, 8b and vision - and all three stopped as `stuck`:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | clicked "Save note" three times with the same words each time; stopped at the third; the file was written |
| `llama3.1:8b-instruct-q4_K_M` | typed the same text into the body three times; stopped at the third |
| `qwen2.5vl:3b` (with the picture) | typed once, then clicked Save three times; stopped at the fourth step; the file was written |

None of them could see that its own action had worked, and that is not a model problem. The control list they were
given said a field's name, id, class and rectangle, and never what the field contained, so after typing "hello
from a model" the screen they were shown was identical to the one before it. The only sensible thing to do with
that screen is to do it again.

Fixed: a control now carries `value="..."` when it holds something, the list shows it, and the prompt says
plainly not to type what is already there. The test window's status line also stopped hiding its own text behind
an accessible name, so a model can see "Saved to ..." and know when to answer "done".

### The fourth run: values were not enough either

`81b8018` ran the same three models with the values in the list. None finished:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | clicked "Save note" six times and never typed anything; ran out of steps |
| `llama3.1:8b-instruct-q4_K_M` | typed, clicked Save, then typed the same text twice more; stopped as stuck |
| `qwen2.5vl:3b` (with the picture) | clicked Save three times; stopped as stuck |

The 8b typed the note, clicked Save, and then typed it again, which means it did not read the value it had just
put in the field even though the field showed it. A screen is not a narrative: showing the current state is not
the same as telling a model what its own last action did.

So the next thing was not a bigger model, it was one sentence: after every action, the run now compares the screen
it saw before with the screen it sees now and tells the model what changed, in words - "Body now holds "hello from
a model"", "Status appeared, holding "Saved to ..."", or "nothing visible changed". That sentence is computed from
the two screens (`ScreenDiff`), covered by unit tests, and used by both the command line and the Windows run.

### The fifth run: told what changed, still stuck

`13deeb4` ran the same three models with the diff sentence. All three still stopped:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | clicked "Save note" three times; `Stuck` after 51,395 ms; the file was written |
| `llama3.1:8b-instruct-q4_K_M` | typed the note three times into the body; `Stuck` after 318,157 ms; the file was written |
| `qwen2.5vl:3b` (with the picture) | clicked "Save note" three times; `Stuck` after 270,035 ms; the file was written |

The run said, each time, that the same step had been taken three times without anything changing. So the models were
told what their own step did - "Body now holds ...", "Status appeared ..." - and still repeated it. What none of them
did was answer the question "am I finished?", because that question was never asked: every turn asked only "what next?",
and a model asked that will always choose an action.

So `f8d2e85` asks it separately. After each executed step the loop asks a yes/no question about the goal, and stops as
`Done` on a yes. That change is built and unit-tested here; it has not yet run on the Windows runner against a real
model, so nothing about whether it works is claimed.

### The sixth run: a model finished, and the shelf kept it

`f8d2e85` asked "is the task finished?" as its own question after each step. That was the missing half of the loop.
Same window, same three models:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | clicked "Save note" three times; `Stuck`; the file was written |
| `llama3.1:8b-instruct-q4_K_M` | typed the note, clicked Save, then clicked Save twice more; `Stuck`; the file was written |
| `qwen2.5vl:3b` (shown the picture) | typed the note, clicked Save, answered "finished"; **`Done`** |

The vision model did it twice, in two different tests, both `Done`:

- `138,356 ms` - typed the note, clicked Save, and the loop stopped because the model said the task was finished;
- `109,664 ms` - the same two steps, `Done` in 109 seconds.

Both runs were kept on the shelf by themselves, as `"Put the words hello from a model into the"`, origin `asked`, and
both then replayed on the same window with every model setting removed from the environment, which is the point of
the whole design: the model works it out once, the app runs it afterwards. That replay asserted `verified`, the note
file, its exact contents, and under 2000 ms.

The two models that were given only words, and not a picture, still fail. The 3b never types at all; the 8b types,
saves, and then keeps clicking Save while saying it is not finished. So the honest state of the ask loop is: it
completes when the model can see the window, and it does not when the model only reads the control list.

A skill's name was the first nine words of what was asked, which produced "Put the words hello from a model into
the" - a name that stops mid-phrase. A name is now the first clause of the ask, at most eight words, cut on a word
boundary, never ending on an article or a preposition, and the words a person quoted become "your text" because
those are the content of the task and not its name. That same ask now names itself "Put your text into the body
field", and the tests pin the awkward cases ("save the file to the" -> "Save the file", "click \"Save\"" -> "Click
Save").

Three things were added to make the next run explain itself rather than needing a guess:

- the answer to "is it finished?" is now recorded on the step it judged, in the model's own words, so a run that
  stops shows whether the model said "no" or whether the question failed or was never answered;
- the loop test writes the replay result into the report, so the cheap path's timing is part of the evidence and not
  only of the log;
- the model is now told what it has already done in the past tense - "you have already clicked Button \"Save note\"",
  "you typed into Edit \"Body\"" - with "those steps are finished, do not do any of them a second time", instead of
  only being shown a list of actions and a description of the screen. A model that types, saves and saves again has
  not misread the screen; it has never been told the saving is behind it. Whether that fixes the 8b is the next
  measurement, and if it does not, that is a limit of a model that size and it gets written down as one.

### The seventh run: the cheap path has a number, and the words-only models answer "no"

`e86f7c1` recorded what each model answers when asked whether the task is finished, and wrote the replay into the
report. Same window, same three models:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | clicked "Save note" six times, answered "no" to every step, `Stuck` after 189,183 ms |
| `llama3.1:8b-instruct-q4_K_M` | typed, saved, clicked Save again, answered "no" to every step, `Stuck` after 400,205 ms (and 44,272 ms in the second test) |
| `qwen2.5vl:3b` (shown the picture) | typed, saved, answered "no" then "yes", `Done` in 202,948 ms and 158,778 ms |

The cheap path now has a number instead of a bar: the skill the vision model finished was kept, and with every model
setting removed from the environment it replayed **verified in 1,251 ms, 2 steps, 2 assertions**, and wrote the note.

The words-only models were never confused about what they had done. They answered "no" to "has the goal been
reached?" after every single step, including after the step that saved the file. Asked to judge a screen from a list
of controls, a 3b or an 8b cannot tell that "Status" holding "Saved to ..." means the task is over. That is the
honest reading of two runs and it points at the next change: the app, not the model, should decide when the task is
finished.

### The app decides when it is finished

The seventh run showed the model cannot answer "is it finished?" below vision, so the app answers it instead. The
ask usually says how a person will know it worked, and that clause is now the app's finish line: it reads the words
a screen could show out of it, and after every step looks for one of them in what a control holds. A control's name
is not evidence, only what it says.

- the app's check runs first, and a check that passes ends the run - the model cannot overrule it;
- a model's yes only counts when it was shown the screen; a yes from a list of control names does not end a run;
- every disagreement is recorded on the step and in the report;
- an ask that never says how to tell gets no invented check, and the run says so.

A file is checked on disk rather than read for words: when the ask names a path, the app asks the filesystem whether
the file is there and reports its size when it is. That needs no model and no heuristic.

Every run now says which of the four it decided the ask was asking for - on screen, a file, a state it cannot check,
or nothing - in one line a person can read, so a run that reads an ask wrongly says so instead of ending on a check
nobody can see. An ask about a state ("the button is disabled once it has been sent") is named as a state and gets no
invented check. A word behind a negation is not evidence either: "not saved" is a screen saying the opposite.

### The eighth run: all three models finish, because the app ends the run

`d621a00`, on the runner, all three models, and every one of them `Done`:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | four steps - it repeated itself once and the app typed the words the ask quoted - `Done in 86,450 ms`, the note file written |
| `llama3.1:8b-instruct-q4_K_M` | two steps, typed and saved, `Done in 125,274 ms`, the note file written |
| `qwen2.5vl:3b` (shown the picture) | four steps with the same repetition, `Done in 366,066 ms`, the note file written |

Each run ended on the same line, and it is the app's own reading of the screen rather than the model's word:
`the screen shows what the ask said would mean it worked: "saved" in Text "Saved to ..." #status ..., which shows
"Saved to ..."`. The vision model took 6.1 minutes; the words-only models 1.4 and 2.1 minutes. The skill kept from
the 3b run is `Put your text into the body field`, and the vision run kept `put-your-text-into-the-body-field-1797800107`.

So the honest state of ask mode is now: a 3b without a picture finishes, a quantized 8b finishes, and the vision
model finishes - because the finish line is the ask's own words found on the screen, not a question the model
answers about itself. What is still not proven is a model that reads a screen it has never seen before: every run
here is against the same small target app.

### The ninth run: the model says "done" early and the app does not believe it

`57a0430`, all three models, every one `Done`, and the numbers that matter are the disagreements rather than the
timings:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | `Done` in **37,764 ms**, words only; clicked Save three times and never typed, so the app typed the words the ask quoted; the app and the model disagreed nowhere |
| `llama3.1:8b-instruct-q4_K_M` | `Done` in **50,906 ms**, words only; the same recovery; no disagreement |
| `qwen2.5vl:3b` (shown the picture) | `Done` in **276,356 ms**; it said "done" after step 1 and the app did not accept it - *"the ask says how to tell and the app's own check had not confirmed it, so the run went on"*; two such disagreements in the loop test |

That is the design working the right way round: a model's yes is not evidence. The app's check read the screen -
`"saved" in Text "Saved to ..." #status ..., which shows "Saved to ..."` - and only that ended the run. In the same
run the app refused a save that happened *before* the words went in: *"the screen shows what it asked for, but the
words went in after the last save, so nothing has saved them yet"*.

### The tenth run: the same shape, and a ceiling that had to move

`d9ddbf7`, all three again `Done`: `qwen2.5:3b` in **82,936 ms**, `llama3.1:8b-instruct-q4_K_M` in **65,854 ms**, and
`qwen2.5vl:3b` in **448,156 ms** with two disagreements - the model said "done" and the app's own check had not
confirmed it, so the run went on.

That 448,156 ms is why the ask ceiling moved from ten minutes to fifteen. A ceiling that sits a quarter above a real
measurement cuts real runs on a loaded machine, and the ceiling is not there to bound a slow model - it is there so a
window cannot be held forever. Stop is the fast path; the ceiling is the backstop.

The replay numbers from the same commit, on a fresh machine, with no model in the environment:
**644 ms total, 354 ms of it waiting for the window and 290 ms of work** for a skill recorded on another runner. On
the runner's own window: a taught task replayed in **365 ms**, a hand-taught one in **182 ms**, a scheduled one in
**124 ms**, and a second run that needed no decision at all in **410 ms**. The bars in that test are 1.5x a measured
run: 2365 ms total, 861 ms of work.

All of that is unit-tested here (187 tests). What is not yet measured is whether it makes a words-only model
finish: the next run on the runner says, and until then this is a rule with tests, not a result.

### The eighth run: the app's own check did not fire, and the model kept a false success

`e0ea850` was the first run where the app, not the model, was supposed to decide the task was finished. It failed,
and it failed in the most useful way: the model was allowed to keep work it had not done.

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` | clicked "Save note" three times; `Stuck` after 72,573 ms |
| `llama3.1:8b-instruct-q4_K_M` | typed, saved, saved again; `Stuck` after 428,007 ms |
| `qwen2.5vl:3b` (shown the picture) | typed the words, **never clicked Save**, said "done", and the run was **`Done` in 167,396 ms and kept on the shelf** |

The honesty test caught it: the run claimed to have saved a note that did not exist, and the model workflow reported
`failure` for the whole commit. Two defects, both now fixed and unit-tested:

1. **The model's yes could end a run the app could still check.** It was meant to be a second opinion and it behaved
   like a veto. When the ask says how to tell it worked, only the app's check may end the run now; a model's yes
   counts on its own only when the ask named nothing to check.
2. **The app's check could not see what a label says.** The evidence words were `status, saved`, and a label's words
   arrive as what it *reads*, not what it *holds*, so the check reported "not on screen yet: status, saved" after
   every step, including the one that saved the file. Now a control's words count whether they are held or read;
   `status`, `line`, `button` and the other words that name parts of a screen are not evidence at all; and a word
   only counts when the control showing it has changed, or appeared, since the run began - so a control that was
   already called "Status" before anything happened proves nothing.

One thing did work in that run: the name. The skill was kept as **"Put your text into the body field"**, not as the
first nine words of the sentence.

What the next run has to show: a words-only model finishing on the app's check, and the vision model finishing by
saving rather than by saying so.

### The ninth run: all three models finished, on the app's check rather than their own judgement

`5c143c8`, the commit where the model's yes stopped being able to end a run the ask says how to check. Same window,
same three models, and for the first time every one of them reached `Done`:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` (words only) | clicked "Save note" once, `Done` in **24,202 ms** |
| `llama3.1:8b-instruct-q4_K_M` (words only) | typed, clicked Save, `Done` in **82,535 ms**, and `Done` in 12,034 ms in the second test |
| `qwen2.5vl:3b` (shown the picture) | typed, clicked Save, `Done` in **181,320 ms**; its "done" after typing alone was recorded as a disagreement and the run went on until the save |

Every finished run ended on the same sentence, computed by the app from the screen and not from the model:
`the screen shows what the ask said would mean it worked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt"
#status ... which shows "Saved to D:\a\_temp\dastur-model-note.txt"`. The two models that could not answer "is it
finished?" for five runs finished the task anyway, because the question is no longer theirs to answer.

Two runs were kept on the shelf as "Put your text into the body field", and the cheap path replayed them.

And the honesty test failed for the whole commit, correctly: the 3b pressed Save **without typing anything**, the
status line said it saved, the app's check passed, and a run that saved an empty field was kept. The status line is
not the task. Fixed: the words the person put in quotes are now part of the check - a run cannot be finished until
the words the ask quoted are on the screen. The 3b's next run either types them or does not finish.

### The tenth run: the empty save is closed, and the cheap path has a number

`ce02946`, with the words the person quoted required on screen before a run can finish. The model workflow is green
again, and the numbers are the best so far:

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` (words only) | clicked "Save note" three times without typing, `Stuck` after 139,556 ms (and 18,433 ms) |
| `llama3.1:8b-instruct-q4_K_M` (words only) | typed, clicked Save, `Done` in **82,577 ms**, and `Done` in 11,609 ms |
| `qwen2.5vl:3b` (shown the picture) | clicked Save three times without typing, `Stuck` after 240,174 ms; `Done` in 146,590 ms in the second test |

The 3b and the vision model both tried to save an empty field, and the app refused to call it finished:
`the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model"`, twice, with the
vision model's own "done" recorded as a disagreement each time. That is the false success from the ninth run being
caught by the app rather than by the test.

The cheap path, measured on the same run: the kept skill replayed **verified in 189 ms** and **251 ms**, two steps,
two assertions, no model configured.

So the app's check is doing its job, and what is left is the model's plan: two of the three press Save before typing.
The next change says the finish line to the model in the app's own words - "this run is not finished until the words
"hello from a model" are on the screen, and a control shows one of: saved" - which is the same sentence the app will
judge it by.

### The eleventh run: the model read the finish line, and the stale save was caught

`5551054`, the commit that tells the model the finish line the app will judge it by. The model workflow is red again,
and again for a reason worth having.

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` (words only) | clicked "Save note" three times without typing, `Stuck` after 94,671 ms |
| `llama3.1:8b-instruct-q4_K_M` (words only) | typed, clicked Save, `Done` in 113,674 ms |
| `qwen2.5vl:3b` (shown the picture) | clicked Save **first**, was refused - `the words the ask put in quotes are not on the screen yet` - then typed, and the run was `Done` in 258,981 ms |

The sentence worked on the model that can read it: the vision model pressed Save, was told by the app that the words
were not there, and typed them on the next step. What it did not do was save again, and the status line from its first
save was still on screen saying "Saved to ...". The app took that as proof, the run finished, and the honesty test
failed because the file was empty.

Fixed: the words the person quoted have to have arrived **before** the last thing that pressed or typed, or nothing
has saved them. The check now says so in as many words - `the screen shows what it asked for, but the words went in
after the last save, so nothing has saved them yet` - and the run goes on.

### The twelfth run: green again, and the field was never filled

`b13dfd7`, with the stale save closed. The model workflow is green.

| Model | What it did |
| --- | --- |
| `qwen2.5:3b` (words only) | clicked "Save note" four times without typing, `Stuck` after 125,210 ms |
| `llama3.1:8b-instruct-q4_K_M` (words only) | typed, clicked Save, `Done` in **65,760 ms**; the kept skill replayed **verified in 254 ms** |
| `qwen2.5vl:3b` (shown the picture) | clicked Save three times without typing, `Stuck` after 444,653 ms, its "done" refused twice |

Two of the three models spend the whole run pressing Save with an empty field, and the app refuses every time - which
is correct, and is also the run never getting anywhere. The words they are supposed to type are the person's own and
are already known to the app, and the window has exactly one field.

So the app now types them, when all of this holds: the ask quoted words, the model has taken the same step three
times, the quoted words are still not on screen, and the window has exactly one text field. It is recorded as the
app's own step with its reason - "the model kept pressing the same thing and Edit \"Body\" was still empty, so the app
typed the words the ask quoted" - and it goes into the recording, so the kept skill has the typing in it. Two fields
is a decision, and a decision stays with the person: the run stops as stuck instead.

That is 198 tests. Whether it makes the 3b finish is the next run's question, and the honest answer until then is
that it is a rescue for a model that cannot plan two steps, not a substitute for one that can.

### The thirteenth run: all three models finished, the 3b included

`342496f`, where the app types the words the person quoted when the model will not. Green, and every model finished:

| Model | What it did | Kept skill replays |
| --- | --- | --- |
| `qwen2.5:3b` (words only) | pressed Save three times on an empty field, the app typed the words, then it saved again - `Done` in **163,727 ms** | 632 ms, 6 steps |
| `llama3.1:8b-instruct-q4_K_M` (words only) | typed, clicked Save, `Done` in **124,216 ms** | 266 ms, 2 steps |
| `qwen2.5vl:3b` (shown the picture) | pressed Save, typed after being refused, saved again - `Done` in **307,748 ms** | 321 ms, 3 steps |

The 3b has now finished a task it could not do for eight runs, and it finished it because the app did the part that
needed no judgement. The run's own record says who typed:

`3. SetText Edit "Body" ... -> did (the model kept pressing the same thing and Edit "Body" was still empty, so the app typed the words the ask quoted ("hello from a model") into it)`

Two things that run showed and this commit fixes: the app's own step was numbered twice (it took the model's step
number), and the rescue waited for three wasted steps instead of two. The 3b's kept skill is 6 steps because of it -
it works, and it replays in 632 ms, but a skill that presses Save twice for nothing is not a skill worth keeping. The
app now types after two steps, once per run, and the kept skill from that shape is three steps: save, the words, save.

### The fourteenth run: every model finished, and the cheap path is under a second

`fe73c43`, the commit that types the words after two steps instead of three. Green.

| Model | What it did | Kept skill replays |
| --- | --- | --- |
| `qwen2.5:3b` (words only) | two saves on an empty field, the app typed the words, then a save that did not count and one that did - `Done` in **121,756 ms** | 508 ms, 5 steps |
| `llama3.1:8b-instruct-q4_K_M` (words only) | typed, clicked Save, `Done` in **45,644 ms** | **185 ms, 2 steps** |
| `qwen2.5vl:3b` (shown the picture) | typed, saved, `Done` in **181,145 ms** | 528 ms, 5 steps |

Two numbers worth keeping: the fastest model run is now 45.6 seconds and the same work replayed with no model takes
185 ms; and the run that the app had to help is the one whose skill is 5 steps, because the model's wasted saves are
in the recording. A skill compiled from a rescued run carries the model's mistakes; that is honest, and it is the
next thing worth fixing - the recording should keep the steps that moved the screen, not the ones the app refused.

That run also showed the step numbering was still wrong: the app's own step took the model's number, so two steps
were both "3". Steps are now numbered by where they sit in the run, and a test pins it.

### A skill keeps what it was made of, and leaves out what did nothing

A skill compiled from a run that the app had to help carried the model's wasted saves into the replay - the 3b's
skill was five steps where two were Save presses on an empty field. A refused step is now marked as refused, left out
of the recording the skill is compiled from, and written into the skill's own provenance instead:

`2 step(s) were left out of this skill because the app refused them: click Button "Save note" while the words the ask
quoted were not on screen yet; click Button "Save note" while the words the ask quoted were not on screen yet`

So the replay does what moved the screen, and the file still says what it does not contain. A skill that silently
forgot its own history would be a file nobody could debug later.

Two smaller things came with it: the words the app types are now the moment the content arrived, so the save after
them counts immediately instead of being refused once; and the command line and the evidence report print the
provenance line, so it is visible where a person looks.

### A run you can watch

The window used to say "running" and then a verdict. A person could not see the work, which is the thing this product
is supposed to make visible. Each step is now reported while the run is going, and the page draws one line per step -
the step, whether it worked, and how long it took - as it happens.

Two proofs, in that order: a unit test that every step is reported as it happens and that a step which fails is
reported before the run stops, and a second picture from the installer job. The installed app is asked for
`--selftest <png> --live`, which posts the same step messages a real run posts and photographs the page, so "you can
watch it work" is a picture of the installed app rather than a claim.

### The fifteenth run: every model finished, every skill is two steps, and the picture exists

`27ee362`, which adds the live step list and the second photograph. Green.

| Model | What it did | Kept skill |
| --- | --- | --- |
| `qwen2.5:3b` (words only) | two saves on an empty field, the app typed the words, then a save that counted - `Done` in **54,048 ms** | 2 steps, replay **261 ms** |
| `llama3.1:8b-instruct-q4_K_M` (words only) | typed, saved, `Done` in **58,076 ms** | 2 steps, replay **176 ms** |
| `qwen2.5vl:3b` (shown the picture) | typed, saved, `Done` in **103,874 ms** | 2 steps, replay **812 ms** |

The pruning is what changed the shape: the 3b's skill used to be five steps and now it is two, with the refusal kept in
the file where it belongs -

`what the skill does not contain: 2 step(s) were left out of this skill because the app refused them: click Button
"Save note" ... while the words the ask quoted were not on screen yet`

And the installer job now photographs a run in progress: `--selftest <png> --live` posts the same step messages a real
run posts, and the picture shows the installed app's panel with four numbered steps and their timings, 41 / 63 / 38 /
12 ms. `{"pageLoaded":true,"cards":0,"live":true}`, 29,495 bytes. Watching it work is a photograph of the installed
app, not a sentence in a document.

## The installer: built, installed, launched, uninstalled - and blank

`afa4af2` built `Dastur-Setup-0.1.0.exe` (68.3 MB, self-contained, per user), installed it silently, found the
desktop shortcut, launched the installed app, photographed it, and uninstalled it cleanly. Every one of those
steps passed.

The photograph showed a window titled Dastur with nothing in it. The interface is files on disk, and publishing
the app did not carry them, so the installed copy had no page to draw.

Three attempts to make that honest, and the first two are worth recording because they were wrong in the same way
the product exists to catch:

1. `CopyToPublishDirectory` was added, and the proof was given a check that at least 5% of the screen is not one
   flat colour. The next run passed that check at 99.8% and the window was still blank: the check measured the
   whole screen, wallpaper and taskbar included.
2. The check was moved inside the window, and the app itself was given `--selftest <path>`: it draws its page,
   captures it, writes `{"pageLoaded":true,"cards":n}` and exits, or writes why it could not start and shows the
   reason in the window instead of sitting empty. The installer proof now asks the installed app for that report
   and fails on `pageLoaded:false`, and it checks that `ui/index.html`, `ui/app.js`, `ui/app.css` and
   `cli/dastur.exe` are in the installed folder before launching anything.

The report is the evidence, not the photograph: a window that appears proves a window appeared.

`13deeb4` is the first run where that proof is green end to end. The installed app said
`{"pageLoaded":true,"cards":0}`, `ui/index.html`, `ui/app.js`, `ui/app.css` and `cli/dastur.exe` were all in the
installed folder, the desktop shortcut was there, the page picture was 23,502 bytes of the real interface, the
window came up titled Dastur at 40,652 bytes, and it uninstalled cleanly. Zero cards is correct: a fresh install has
no skills yet, and the picture shows the empty-state text rather than a blank window.

The endpoint, the model name and the key come from `DASTUR_MODEL_BASE_URL`, `DASTUR_MODEL` and
`DASTUR_MODEL_KEY` (falling back to the healer's names), or `--base-url`, `--model`, `--key`; no vendor is baked
in, and the request and response shape lives in one file so another provider is one adapter.

`dastur ask`, `dastur suggestions` and `dastur observe` exist and compile. None of them has been run on a real
desktop, so none of them is proven yet.

## The healer, asked of a real model: it clicked Windows' own tray icon

The first time the healer was asked of a real model on the runner (d987802), it went red, and it was right to.

- `qwen2.5:3b` and `llama3.1:8b`: the healer sends a picture of the screen, and those endpoints answered **400,
  "Multimodal data provided, but model does not support multimodal requests"**. The healer gave up instead of asking
  again without the picture, so with a text-only model the healer never worked at all. Ask already knew how to do
  this; the healer did not.
- `qwen2.5vl:3b`, which does read pictures: asked which control "saves", it chose **Button "Show Hidden Icons" in
  explorer at 0.90**, and the policy applied it. The run clicked Windows' own system tray and then failed its
  assertion, so the record was honest, but a control in another application should never have been offered or applied.

Both are fixed: the healer asks again without the picture when the endpoint refuses it and records that it answered
from the control list alone, and the candidates are limited to the application the rest of the skill works in - with
a policy rule that asks the person when a proposal comes from a different application, even when the failed step's own
target names no process. `HealingTests.A_control_in_another_application_is_never_applied_without_the_person` holds it,
and the stand-in resolver now honours the application filter instead of handing back every control on the desktop.

## One way to wait, and it says what never happened

Four checks failed in one day, and every one was the same thing from a different side: a fixed delay, a read, then an
assertion on the read. The fix was not four fixes. Every wait in a check now goes through one helper that polls until a
condition holds, bounded, records how long it took, and throws the sentence naming what never became true.

On the installed build (8e9bf25): **`waited for taughtField: 68 ms of 15000 ms`** and **`waited for taughtSave: 49 ms of
10000 ms`**, and the teach check passed with its two steps, replaying verified in 186 ms. The old code waited a fixed
700 ms for the field and still failed once, which is the point: the fault was never the length of the delay, it was
asserting on a moment. A wait that uses half its bound is printed as a WARNING, so the run that only just made it is
visible before it becomes the run that fails.

## The installer speaks Arabic too

The window is bilingual and the installer was not, which is the first thing a person meets. It offers English and
Arabic now, with Inno's own Arabic translation rather than anything written here, and the installed check runs the
whole install with `/LANG=arabic` so an install driven in Arabic is proved to produce a working program, and it
photographs the wizard: the setup is opened without `/SILENT` in Arabic, the screen is captured once its window exists,
and the process is closed before the real install.

The picture shows Inno's own Arabic wizard - `تحديد موقع الوجهة`, `أين يجب تثبيت Dastur؟`, the folder line, the space
line, and `التالي` / `إلغاء` - right to left and complete (2b4b65b). The first version of that check waited for a window
*title*, and Inno's wizard has a window with an empty title, so it waited its whole sixty-second ceiling and then took
the picture anyway; it waits for a window handle now and says how long that took.

## Ask needs a model, and the window says so instead of hinting otherwise

Two sentences on the Ask screen both read as "no model needed" while the row beside them said "No model yet": the line
under the model fields, and the guidance that said the app could type the words and check the result without asking a
model. A person would conclude they could proceed and then hit a wall. Ask is the mode that needs a model; skills are the
mode that does not, and both sentences say that now.

Pressing Do it with an empty box also printed the example back as though it were an error - "the words you typed were
wrong" when there were no words. An empty box is answered about the empty box. The installed check presses it with
nothing in it and fails if the answer is the example.

Ask itself was not changed then, and the reasoning was that making it work without a model is a different product. Half
of that turned out to be wrong, and the useful half is in "The box does what the program is good at" below.

## The box does what the program is good at

With no model set up, the Ask box invited a person to type what they wanted and then answered with a paragraph about
endpoints and addresses. The capability was never missing - every skill in this program is a recording, and teaching by
hand is the path that needs no model - but the invitation was, and the person had to work out for themselves that the
thing they had just been asked to type was somewhere else.

Now, with no model, a sentence that names a task starts a recording: the sentence becomes the skill's name, the person
shows the task once, and what they did is kept. The name lands in the same field the name is always typed in, so a
sentence too long for a card is one edit away from a name that fits. The window switches to the shelf, because that is
where the recording bar lives - a bar "shown" inside a page the Ask view has hidden would be a person recording with
nothing on screen to tell them so, which is the kind of green a check reading `hidden` would have given.

A question keeps the sentence it always got. "What is on my screen" is not something a recording can answer, and
starting one would be a worse answer than saying plainly that there is no model to ask. `AskIntent` reads the two apart
from the words both languages start a question with, plus the question mark, and every case has a test - including that
being wrong is cheap: a question read as a task starts a recording that can be stopped, and a task read as a question
gets the sentence that was there before.

The guidance says it before the person types, which is the whole risk in the change. With no model it is the program's
own sentence - *Show me a task once and it becomes a skill you can run, hotkey or schedule* - which already exists in
both languages, so nothing new is written for it and the Arabic window tells the same truth as the English one. The
sentence that says what the app used to promise ("I will work it out on the screen once") is not shown when there is no
model, because it is not true there.

The first run of this was red, and the fault was in the page rather than the idea: the guidance read "is a model set up"
from a name that only exists inside the function that draws the model fields, so the language pass - which runs before
the first state message - threw and the window never drew at all. The flag lives outside that function now, false until
the state says otherwise, which is also the truth for the guidance. A whole page stopped by one name in the wrong scope,
and the startup check was the thing that caught it because it is the first check that opens the window.

Proved on the installed app (`6f85549`), with no model set up:

- the guidance before anything is typed: *Show me a task once and it becomes a skill you can run, hotkey or schedule.*
- a question - `what is on my screen` - answered in **509 ms** with the sentence it always got, and the recording bar
  **off** (`teachBarAfterQuestion: "off"`);
- a task - `put the words hello into the note and save it` - starting a recording whose bar is **drawn** on the shelf
  (`teachBarFromAsk: "on"`, `viewAfterTeaching: "shelf-shown,ask-hidden"`), carrying that sentence as its name
  (`teachNameFromAsk`) in a field a person can edit (`INPUT`).

The same rule is proved from the other side, because a rule that reports everything would pass the check above: the task
is started by Windows itself, the run it makes is waited for in Windows' own record, and the same timetable is judged
again from a clean slate - it must be found, said and told **zero** times.

Two reds on the way, both in this check and both the same shape: a leg that wrote out "type the sentence and press it"
again and lost half of it. The action lives in one call now, used by every leg.

## The Ask view says what it needs before anything is typed

The guidance appeared only once someone started typing, which is after the point it would have helped: a first-time
person opened Ask, saw an empty box and an example, and had to guess what a usable sentence looks like. It is on screen
when the view opens now, and the installed check fails if it is not there within five seconds.

## What is running, from any view

A run started by a hotkey while the person is reading Activity is still a run they should be able to see, and the shelf
is not on screen to tell them. The title bar carries a quiet badge naming the skill that is going, and pressing it opens
that skill. Proved on the installed build by reading it while standing on Activity: **`Running take your time`**, and
nothing once the run had stopped (`runningBadgeAfter: "false"`), 9f056dc.

The panel is also about the card that is chosen now, rather than about the first card while no card looks chosen: the
window was saying two things at once on its first screen. The installed check reads both names and fails if they
disagree.

## The tray speaks the window's language

The window is bilingual and the tray was English-only. The three words the menu adds to the skills' own names follow the
window - افتح دستور, إغلاق دستور, التشغيل مع ويندوز - and the language a person chooses is kept with their settings, so
it is still theirs tomorrow and the tray moves into it without a restart. Two Windows tests hold the words and the
startup switch.

The tray's appearance was unproved and is now photographed: the app opens its own menu, waits for it to paint and
photographs its bounds. On the installed build (4178e1f) it reports `notepad note | | Start with Windows | | Open Dastur
| Quit Dastur at 177x104, shown: True`, and the picture shows exactly that, the tick on "Start with Windows" included,
because the installer had just put the shortcut there. That tick is the switch telling the truth about the shortcut
rather than about a click.

The first attempt at that picture cost a red run: the app photographed the menu and then kept running, so a second
Dastur held its own .exe and the uninstaller could not take the program away. The fix was written as a close on the way
out - and closing the window only hides it to the tray, so the process was still there and the job's own cleanup is what
cleared it. It quits now, through the same `Quit()` the tray's own item calls.

## Closing the window is not quitting, and the evidence now says so

Dastur hides to the tray when its window is closed, so the keys a person set keep working; the tray's own item is how
the program ends. The uninstall step of the installed check waited ten seconds for the process to exit after closing
the window and printed `waited 10127 ms and the window to close never happened` in every green run - a correct thing
reported as broken, which is how a reader learns to skip the evidence. It measures the close itself now: the window
leaves the screen (`IsWindowVisible` on the handle it had), `window.json` beside the skills folder is written with a
size in it, and the program is still running - then the check ends it, because the uninstaller cannot take a running
`.exe` away, and the evidence says that is what happened.

Where the window was is a promise with two halves, and the second one had never been checked: the window opens where
it was last time, or in the middle of the screen if that place is gone. The check now puts the window somewhere no
screen-centred default would land (12,14 at the screen's size less 40, kept above the floor the app enforces), closes
it, and requires `window.json` to carry exactly that place. After the uninstall and the reinstall it opens the app
again and reads the window from outside with `GetWindowRect`: it has to come back to those same four numbers.
On `d6b7dc1` the window went where it was put in 19 ms (`put the window at 12,14 at 984x680`), the file carried exactly
`12,14 at 984x680`, and after the uninstall and the reinstall the window came back at `12,14 at 984x680` - 4058 ms from
launch to a drawn page.

## What a moved library takes with it, and what it leaves behind

The test was whether a move carries a file or strands it. Answer, from the code: `crash.log` lives inside the library
folder and travels with it; `settings.json` (the model's address, its name, the language, the watch switch) and
`window.json` live *beside* it, in the folder's parent, so a move strands both.

Nothing is copied forward, and nothing is looked for across the disk: that is the guessing this file already refuses for
timetables, and a window size does not earn the exception. What is done is the smaller thing - a window that was never
moved and has no place file beside its library writes none, so a move cannot end with a default size sitting where the
person's own file used to be. If they resize it, that is theirs and it is written. A test holds it:
`A_window_nobody_moved_writes_no_place_file`.

A moved library's settings file is stranded, so the window opens with the model unset and Ask stops working until the
person enters the address again - a functional break, not a preference, and one nobody would think to look in STATUS for.

The sentence for it names a fact rather than a guess. The program remembers the library folder it opened last, in its own
folder in the user's profile (`%LOCALAPPDATA%\Dastur\last-library.txt`) - not inside the library and not beside it, so a
move neither carries it nor strands it. When a library has no settings file of its own *and* the remembered folder is a
different one, the model field carries one line: `This library has no settings of its own, and the last one Dastur opened
was at <folder>.` A first run remembers nothing, so it says nothing; a library that has its own settings says nothing.
Nothing is copied forward and nothing is searched for: the folder named is the one the program wrote down itself.

Proved on the installed app by opening two libraries in turn: the first with nothing remembered shows no line and its
element is hidden; the second names the first folder, and the check reads that from the page rather than from the state
the app handed over. The run that proved it (`280b704`) printed the page's own line for the second library: `note 'This
library has no settings of its own, and the last one Dastur opened was at D:\a\_temp\note-a\skills.' hidden=false`.
Before this commit that line had never once appeared in a run - every earlier report read `note ''`, and the reason was
the fault described below, not the check.

Two reds on the way to this one, and the cause was neither the page nor the cache. The state the window hands over is
built by `UiBridge`, and the window **replaced that bridge** whenever it registered the hotkeys or read the schedule
times - so everything the window had already told it was thrown away: the sentence about a moved library and the fact
that the folder a person named is not there. Both features were dead for exactly that reason, and both looked like a page
that ignored its state. The bridge is never rebuilt now; the two answers it needs are set on it. The report keeps the
values that named the cause (`bridgeFlag`, `stateHead`, `appHidden`, `pageErrors`) so the next fault of this shape says
which side is wrong in one run, and the second route that was added while the cause was unknown - calling the page
directly - is gone, because two routes to one view is how the next person loses an afternoon. And a fault found on the way: the page's files were served from the WebView's own cache. A local page served from a
cache after an update is the old window running new code paths - the feature is there, the person sees the old thing, and
there is no error anywhere to explain it, which would have made every future "that fix did nothing" report impossible to
argue with. The cache is cleared before the page is fetched, on every launch and not only after an update, because the
program cannot tell a cached page from a current one.

A red, and it was the check's fault rather than the program's: the first version of that proof put both libraries in the
same folder, and the settings file lives *beside* a library, in its parent - so two libraries in one parent share one
settings file, which is the design and which meant the second library had settings of its own and the sentence was
correctly withheld. The check now gives each library its own folder, and it reads the two facts the sentence rests on
(`settingsFileExists`, `lastLibrary`) from the report, so a failure says which of them was not true instead of only that
the sentence was missing.

## A library folder that is not where it was

Everything that names a library names it by path: the window's first argument, `--library` on every command, the window's
own place file beside the folder, and the command line of every timetable (`dastur run <id> --library <dir>`).

What it did, before this: a path a person named and that was not there was treated as a first run. The window wrote a
sample skill into it and carried on, so a person whose library had moved got an empty shelf with one sample on it, and
nothing anywhere said their own work was in another folder. And every timetable kept its old path, so Windows went on
firing tasks at a folder with nothing in it - the quiet breakage, because the failure happens at 06:45 with nobody
looking.

That sentence is drawn by the page, in the app's own face and with the app's own button, and the window is sized to it -
620 by 420 rather than the shelf's floor - because a message in a nearly full-size window with a platform's grey stock
button in the corner reads as a page that failed rather than as the app telling somebody something. The missing-runtime
window cannot use the page at all (that is what is missing), so it keeps a panel of its own controls with the button
drawn flat and dark like the page's, and the same message-sized window.

Now: a named folder that is not there gets a sentence and nothing is created - the address it looked for, that nothing
was made and nothing taken away, and that opening Dastur without a folder uses the library in their own profile. And a
timetable that names a folder which is gone is repointed at the library the window was opened on, when that library has
the skill and names the same timetable - the library is a library wherever it is, and there is nothing to ask. When it
does not, the timetable is reported rather than touched, because guessing which library a stray task belongs to is how a
person's timetable ends up running the wrong skill. `dastur tasks` prints the folder each timetable runs against and says
when it is not there.

Both are proved on the installed app: a named folder that is not there produces the sentence - `There is no folder at
this address, so Dastur did not open a library.` over the address it looked for, with the Close button drawn by the page,
in a 620 by 420 window - `created=false` in the report, and no folder on disk, with the window photographed; and a library folder with a timetable in it is moved, the
task is shown still naming the old path, and after the window opens on the new one the task's own command names the new
path and not the old.

## A timetable outlives the skill it runs

A timetable is a task in Windows' own scheduler, named `Dastur\<skill id>`, running `dastur run <id> --library <dir>`.
Nothing on the machine connects a task's daily failure to the skill that caused it, and by the time one is noticed the
person has forgotten the skill existed.

What the code did: the window's delete removed the file, the hotkey and the timetable, and then asked Windows to remove
the task in a `try` whose answer nobody read - so a task that would not go was reported to the person as "deleted". The
command line had no delete at all, so the only way to remove a skill from it was to delete the file by hand, which left
the hotkey in the index and the task in Windows.

What it does now: one rule, `SkillRemoval.Delete`, used by both, which removes the file, the index entries and the task
and reports each separately. `dastur delete <id>` exists. And because the task outlives the skill in other ways too - a
file deleted by hand, a library that has moved, an uninstall - `dastur tasks` lists what Windows is still set to run,
including timetables whose skill is gone, and `--prune` takes those away.

The scheduler is the judge, not the index. On the installed app the check makes the orphan the way a person makes it -
schedule a probe skill, delete its file by hand, `schtasks /Query` still finds the task - then requires `--prune` to name
it and Windows to agree it is gone. Then it deletes a second probe with `dastur delete` and requires the file, the
hotkey, the shelf and the scheduler to agree all at once.

The uninstaller took its tasks away with it in the same change, and the reason they had to land together is the rule
that now holds the two records to each other: **the index decides which timetables exist; Windows decides when one runs,
once it is there.** A timetable the index names and Windows has lost is put back when the window opens, because the card
promises it. A timetable Windows already has is left exactly as it is, because a person who changed its time in Windows'
own task editor should not find it changed back the next time Dastur opens - and the window and `dastur schedule` both
write the time when they are told to, which is where a change is meant to come from. `dastur tasks` prints the next run
time Windows reports beside each task, so the two can be compared by eye without either being taken over.

The uninstaller asks for `tasks --prune --all`: every task in Dastur's own folder, not only the ones the index names.
The case that catches is a skill deleted by hand, whose task survived because the delete path never ran - it has no index
entry to be matched against, so a sweep driven by the index would leave it behind in the one place a person is most
entitled to expect none.

A red on main, and the cause was mine: the first version of the task listing read the name from the start of each line
of `schtasks`' CSV. That is where it is in the plain listing and not in the one with `/V`, where HostName comes first - so
`dastur tasks` found no tasks, said "0", and the sweep removed nothing while the task was plainly there. The installed
check caught it on the next run (it required the sweep to name the orphan, and the sweep named nothing). The listing is
read cell by cell now and the two shapes are held by a test in `CliSurfaceTests`, so the next person to touch it finds out
in a second rather than in a run.

The proof is the pairing, in order, all judged by schtasks: the task is taken away before the window opens and the window
has to put it back and say it did (`timetablesExamined`, `timetablesPutBack`); the uninstall has to leave no task under
`Dastur\` at all; and the reinstall has to bring the library's timetable back without the person doing anything.

On `1c9da0b` that printed, in order: `the window looked at 1 timetable(s), put back 'notepad-note: every Monday and
Thursday at 09:00', and Windows agrees it is there`; `the sweep said: 2 task(s) under Dastur's own folder, 1 of them for a
skill this library does not have` with `orphan-probe   (the skill is gone)` listed beside `notepad-note`; `the sweep took
the orphan off Windows' scheduler, and Windows agrees it is gone`; `delete said (0): delete-probe: removed from the
library` and `delete-probe: its timetable is off Windows' scheduler`; `uninstalling took every one of Dastur's timetables
off Windows' scheduler`; and `the reinstall put the library's timetable back: Windows has Dastur\notepad-note again`.

## A run that never happened

Every other failure leaves something behind. A run that failed wrote a record with a reason; a run that was refused wrote
a line saying so; a run that was stopped recorded `paused`. A run Windows never started leaves nothing at all - the
machine was off or asleep at 09:00, so no program ran, no file was written, and no part of Dastur's own bookkeeping can
know. The shelf goes on showing yesterday's run and tomorrow's next, which is exactly what a shelf looks like when
everything is fine. That is the worst shape a fault can have: the person's belief that their work is being done, and
nothing anywhere to contradict it.

The only witness is Windows' own record of the task. The window now reads two facts from it - the last time Windows ran
the task, and the day the timetable itself began - and compares them with the schedule the library holds. When a due
time has passed by more than ten minutes, the timetable began before that day, and Windows never ran it, the person is
told once, in a sentence that names the skill, the time and the only thing it can be:

> `notepad note did not run at 09:00 today: Windows never started it. That happens when the machine was off or asleep,
> or when nobody was signed in.`

Clicking the warning opens the window on the skill, where Run is the offer to do it now. It is said once because the due
time is recorded as judged in the program's own folder (`%LOCALAPPDATA%\Dastur\missed-runs.json`), not in the person's
library: a warning that returns every time the window opens is a warning people learn to close without reading, and a
library that is copied to another machine should not carry this program's memory of what it has said.

Three decisions are in the code rather than in a comment somewhere:

- **An interval schedule is not judged.** A skill that runs every hour and was missed has another run within the hour, so
  there is nothing the person would do differently. A daily or a weekly one is a whole day or week away, which is why
  those two are the shapes worth a sentence.
- **A timetable made today is not a run that did not happen.** A person who sets "every day at 09:00" at half past nine
  would otherwise be told, seconds later, that the 09:00 run was missed - accusing the program of missing something they
  had not asked for yet. Windows' own start date answers it, and the program also writes down the due time it just made.
- **The Arabic window is told nothing, for now.** The sentence has no Arabic until it is reviewed, and a half-translated
  warning in the one place a person looks when something did not happen is worse than the silence. The report counts what
  was held (`missedHeldForReview`), so this is a decision the evidence shows rather than a gap it hides.

Proved on the installed app (`bd3b766`): the check makes a timetable at a time of day at least two hours behind now with
Windows' own start date three days back, so the run it is about has passed whenever the check runs; Windows has never run
it; and the program has never judged it, which is the state of anyone who has just installed this version. The window
looked at **1 timetable, found 1, said 1**, verbatim:

> `missed-probe did not run at 13:00 today: Windows never started it. That happens when the machine was off or asleep, or
> when nobody was signed in.`

The card's next run for the same timetable came from the scheduler's own dates - `next 12/25/2026 13:00:00` - and the
second look at it said **0 things about 0 found**, which is the once. The Arabic window found the same missed run, held
the sentence, and said nothing: **found 1, held 1, said 0**.

### Reading Windows instead of reading what Windows prints

The first version of the missed-run reading, and the next-run line on every card before it, matched words out of
`schtasks`: "Last Run Time", "Next Run Time", "Start Date", "Task To Run". Those are English words that Windows
translates. On a machine that says them in French or Arabic the match finds nothing, and nothing is exactly what a
timetable that never ran looks like - so the window would show no next run at all, and a missed run would stay quiet on
precisely the machines this program was written for. It had never been noticed because the machine it is proved on
speaks English.

None of those facts is read out of a printed word any more. The definition - the start boundary, the command, the
arguments, the days of a weekly trigger, whether the task is switched on - comes from the task's own XML, where element
names are fixed whatever the machine's language. The state - when Windows last ran it, and when it will run next - comes
from the scheduler's own object model, which hands back dates as dates rather than as a sentence in the local language.
`TaskFacts.FromDefinition` is the whole of the first half and is held to a real definition in the tests, including the
two facts that are easy to get wrong: a task that runs a COM handler has no command, and the `Enabled` that matters is
the one under `Settings` rather than the one inside the trigger.

Both halves come through that one object model, so there is one mechanism and not two: the definition is the task's own
`XmlText`, which is the same document the scheduler exports, and the state is the two date properties beside it. The
version before this read the definition by asking `schtasks` to dump it to a temporary file, and when that failed it
reported "there is no timetable for this skill" - which is the same fault one layer up, a fact it could not read wearing
the face of a fact that is not there. The report now carries the reason (`taskFactsProblem`) and the installed check fails
on it before it judges anything else.

Two facts are kept apart on purpose. A task Windows has never run and a last-run time the object model refused are not
the same fact, and only the first is a reason to tell somebody their run did not happen; the second is reported as
unreadable (`missedUnreadable`) rather than counted as silence. The program's own tests and the installed check both hold
that line.

Measured on the runner (`bd3b766`), with every value coming from the object model: the weekly trigger's days as
`Days: MON, THU`; the command line as `"C:\Users\runneradmin\AppData\Local\Programs\Dastur\cli\dastur.exe" run
"notepad-note-1797685854" --library "D:\a\_temp\edit-skills" --trigger schedule`, read from the task's own `Exec`;
and the card's next run as `next 12/28/2026 09:15:00`. The report field that would name a read failure,
`taskFactsProblem`, was empty, and the check fails on it before it judges anything else.

What this does not do: it does not prove the French or Arabic machine, because the runner speaks English and `schtasks`
takes its language from the operating system, not from a culture setting. What it does instead is remove the words from
the path, and prove on the runner that the values arrive from the XML and from the object model - the next-run line on
the card, the start boundary the missed-run rule uses, and the command line the reconciliation reads. A language can
change a word; it cannot change an element name or a date value.

## A key that stops working after an update

A hotkey lives in the running program, so it works only while Dastur is running. The installer therefore puts a shortcut
in the person's Startup folder, ticked by default, which is the right default for a program whose whole point is a key
that always works. But the installer and the tray do not know about each other: a repair or an upgrade reinstalls that
component and puts the shortcut back, so a person who turned it off in the tray finds Dastur opening itself again after
the next update. The program doing something they had said no to, months later, is worse than the key not working.

The choice is now written down in the program's own folder (`%LOCALAPPDATA%\Dastur\startup.txt`) whenever the tray
toggle is used, and every launch puts the Startup folder back in line with it: a repair that put the shortcut back after
a "no" is undone, an upgrade that lost it after a "yes" is fixed. A choice that was never made is not invented - the
installer's answer is written down as the person's answer and nothing is touched, which is what keeps an install that
has it off from being flipped on by an update. `StartupChoice.Decide` is the whole rule and every combination of it has
a test, because the case that must never happen is this program deciding something for somebody.

Proved on the installed app: the first launch after the install reports the shortcut there, the choice written down as
`on`, and the launch doing nothing (`recorded`); a shortcut put back by hand after the choice was written as `off` is
taken away by the next launch (`turn-off`, and the file is gone); and a shortcut lost after the choice was written as
`on` is put back by the next launch (`turn-on`, and it points at the installed program).

What is not here yet: when a person turns it off in the tray, the moment they are choosing it is the tray, and the
sentence that says what the consequence is - their keys stop working when Dastur is not running - has no Arabic until
Bilal has read it. It is in the review list with the others. The behaviour does not wait on it: the default, the choice
and the repair are all proved without a word.

## A machine without the WebView2 runtime

The window is a WebView2, and that runtime is the one thing Dastur needs that Windows may not have. Without it the
window could not draw its page, and what a person got was the runtime library's own sentence in red: words written for
somebody reading a log, with no way out of them. The window now says what is missing in a sentence of its own, that the
runtime is free and made by Microsoft and comes with Windows 11 and with Windows 10 kept up to date, and where to get
it - the address is a link a person can click and text they can read out if they would rather type it. Two different
faults get two different answers: a missing runtime is a download, anything else is a fault worth reporting.

The first run of that proof found a second fault, in the check itself: the window was photographed, the evidence printed
`photographed after 516 ms of stillness: ... (114260 bytes)`, and the picture never reached the branch, because the
artifact upload listed its files by name and the new name was not on the list. The upload takes everything the job wrote
into its temporary folder now, by kind. A check that proves something to nobody is the same as no check.

It is proved by taking the runtime away: the check points WebView2 at an empty browser folder, which is the same failure
a machine without the runtime has, then holds the window's report to the words (the sentence, `free`, `Microsoft`, a
`go.microsoft.com` address) and photographs the window after the screen stops changing. If this runner's WebView2
ignores the empty folder and draws the page anyway, the check says so in the evidence and passes: that is the runner's
answer, not the program's, and a green that quietly proved nothing is the fault this whole file is about.

The sentence is English only. It is a new string in a bilingual window, and the Arabic gate is closed: it goes in when
Bilal has read the Arabic he already has, with everything else waiting for him.

## Two Dasturs writing the library at once

The index is one JSON file holding every hotkey and every timetable a person has set, and a change to it is
read-change-write. Two programs doing that at the same moment - the window setting a key while a scheduled run, a
command line or an import sets a time - each wrote back a snapshot taken before the other's change, and the loser's
change was in neither file afterwards with nothing said. Nobody reports that; the key simply does not work the next
morning. The history had the same shape in one place: it is appended to on every run and rewritten when it grows past
the 500 it keeps, and a rewrite landing inside another process's read takes that run away.

What is a lock and what is an append, and why: the index is a whole file, so a lock with the read and the write inside
it is the only shape that can work - a retry after a lost race just makes the loser win later. The history is
append-only JSONL, so appending stays; it takes the same lock because its one rewrite (the prune) is a whole-file write
and an append landing inside it is lost.

`LibraryLock` is a named system object per library, re-entrant on one thread, modelled on the run lease `SingleRun`
already uses. Every change to a hotkey or a timetable now goes through `SkillLibrary.UpdateIndex`, which holds it:
`SetHotkey`, `ClearHotkey`, removing a skill, the window's schedule switch, `dastur schedule` and the import's merge.
`SkillHistory.Append` and its prune hold it too, on the library's name rather than the history folder's, so an import's
write to the index and a run's append cannot overlap. A library that cannot get the lock is never a reason to refuse a
person's change: after ten seconds it writes anyway, and that is written down here rather than left to be discovered.

`AtomicFile` gained a per-path gate, found by the same test: every write of a path goes through one temporary file, so
two of them at once did not merely race for the last rename - the loser's rename found a temporary file the winner had
already moved and threw. That was a lost hotkey that was really an exception on a path with no test.

The proof has two halves, and the first one is the fault. With `DASTUR_LIBRARY_LOCK=off` - the switch only the checks
set - eight threads making 200 changes to one library lose **175 of the 200 hotkeys**; with the lock on they lose none,
and the engine tests are 379 passing. On the installed app the same thing is done with two real processes and a count:
with the lock off the two writers leave one key, with it on both keep their own - on `fb04288` the installed check
printed `with the lock off, two writers at once left 1 of 2 hotkeys in the index: ctrl+alt+f2` and `with the lock on, the
same two writers left 2 of 2 hotkeys in the index: ctrl+alt+f1, ctrl+alt+f2`. The check fails if the fault cannot be reproduced, so it cannot pass by being blind.

Two programs saving *one skill file* at the same instant were the last of this family. Every save goes through a
temporary file and a rename, and that temporary file was one per path, shared by every writer of it: the second
writer's bytes went into the first one's temporary file, the first renamed it into place - writing the second writer's
content - and the second's rename found nothing and threw. One save silently became the other's work, and the program
that lost it got an exception on top. Each write has its own temporary file now, so a save can only be replaced by
another whole save and never raises.

What that does not fix, said plainly rather than hidden behind a lock: two programs *changing* one skill at the same
moment is last-write-wins. A lock would serialise them and change nothing about the outcome - the second writer's whole
skill is written over the first's - so the honest answer is the one a person already understands: the last save wins.
What is proved is that neither is told it failed and the file is always one whole skill. The installed check shows both
halves: with the shared temporary name the two savers exit `0/1` (one of them throwing on a temporary file that is
already gone), and with a temporary file each they exit `0/0` and the file is one whole skill named for whichever saved
last.

`import --list` is held to the same rule on the installed app: with the skill's timetable deleted from Windows'
scheduler, the preview has to name it (`notepad note: dastur schedule notepad-note "weekly mon,thu 09:00"`) and still
write nothing - the skill file's hash is compared on both sides of the look.

## The Arabic window, photographed on Windows

`9b90c65` opens the window in Arabic (`--lang ar`), the report says which language it opened in, and the installed check
keeps the picture: `the Arabic window drew and was photographed, with 1 card(s) in it`. The picture is right-to-left
throughout - the rail on the right, the panel on the left, the card's pill on the far side of its title, the step
numbers to the right of their text - and nothing is clipped or overlapping.

One string in that picture is still wrong and it is the one with a number in it: the shelf says **1 مهارة** where
Arabic wants **مهارة واحدة**. The plural bands are with Bilal, because 1, 2, 3-10 and 11+ each take a different form
and guessing is how Arabic strings break invisibly.

## A hotkey that survives a reboot

The installer puts Dastur in the person's Startup folder, with a visible box on the wizard to untick, because a hotkey
that stops working after a reboot is a hotkey nobody can trust, and the tray is where a failure while they were not
looking reaches them. The uninstaller takes it away again, so Windows never tries to start a program that is gone. No
admin rights: it is the per-user Startup folder.

The installed check proves all three: `startup shortcut present: True`, `startup shortcut points at:
C:\Users\runneradmin\AppData\Local\Programs\Dastur\Dastur.exe`, and after uninstalling, `uninstalled cleanly, and
nothing of it starts with Windows any more` (9b90c65).

The shelf's own check for "a run from outside showed up" now waits on the run's id rather than the card's words: two
runs that both take 262 ms with "just now" on both are the same words, and that check waited 45,000 ms for a change it
could not see. On 7aca5c8 the same check reads **300 ms**, with the card showing the run's own 406 ms.

## The healer across languages, and the check that a run's identity, not its words

`7688b78` added a leg where the window is Arabic and the step was recorded in English: the same button, its words
`حفظ`, the recorded target stale. All three models found it and the run was **verified-healed** - `qwen2.5:3b` in
12,693 ms at 0.95, `llama3.1:8b` in 29,840 ms at 1.00, `qwen2.5vl:3b` in 82,124 ms at 0.95, nine candidates each.
What corroborated it was the automation id, which keeps its English `save` through translation; position is the
fallback for when the ids change too, and it only counts when exactly one control of that kind is inside the radius.

That same run also went red on the installer, and the red was a check of mine: the shelf's "a run from outside showed
up" waited for the card's **text** to change, and two runs that both took 262 ms with "just now" on both are the same
text. It waited 45 seconds for a change that had already happened. The card now carries the id of the run it is
showing, and the check waits for that id instead.

## The healer against a real model: run, and it heals

Proved on the runner in 7d9da15, three models, one step whose button is gone, nine candidates each:

| Model | Asked | Chose | Confidence | The run |
| --- | --- | --- | --- | --- |
| `qwen2.5:3b` | yes, from the control list alone after the endpoint refused the picture | Button "Save note" #save in Dastur.TestTarget | 0.95 | `verified-healed` in 14,953 ms |
| `llama3.1:8b-instruct-q4_K_M` | the same | Button "Save note" #save | 1.00 | `verified-healed` in 33,929 ms |
| `qwen2.5vl:3b` | yes, shown the picture | Button "Save note" #save | 0.95 | `verified-healed` in 34,840 ms |

All three clicked the real Save note and the note file was there afterwards, so the heal was not a claim: it was a
button that got pressed.

Getting there took two runs and both were worth it. The first (d987802) had the healer give up on the two text-only
models - they answer 400 to a picture - and had the vision model choose Windows' own "Show Hidden Icons" in explorer
at 0.90, out of nineteen candidates that included every control on the desktop, and the policy applied it. Both are
fixed: the healer asks again without the picture, and the candidates are the application the rest of the skill works
in. The second (ab5022b) healed correctly on all three legs and failed on my own assertion, which searched window
titles for text that lives in a control; 7d9da15 is the assertion the button's own file.

What is still not measured: the healer's answers on a screen that has genuinely changed shape (a redesigned window,
not a renamed button).

### The 0.60 question, answered

The policy acted on any proposal at 0.60 or better. The evidence says that number does not separate right from wrong:
the three correct heals came in at 0.95, 1.00 and 0.95, and the one wrong proposal this app has ever made came in at
**0.90** - higher than every correct one but one. A floor would have to sit at the top of the range to catch it, and at
that point it asks a person about every good heal as well.

So confidence still gates at 0.60, and a proposal now has to be **corroborated** before it is applied without the
person: it shares a word with what the step was looking for ("Save everything" and "Save note" do), or it carries the
same name. "Save everything" and "Show Hidden Icons" share nothing, so that proposal is a question now instead of a
click. The question names both controls, so the person can see what it found.

The trade is deliberate: an application that renames a button past all recognition now asks the person rather than
guessing. That is the right way round - a wrong click can hit Send or Delete, and asking costs a glance.

With corroboration deciding, the floor's job is a smaller one than it was this morning: it no longer separates a good
proposal from a bad one, it only throws away proposals too weak to be worth checking at all. 0.60 stays as that bin,
and nothing more is asked of it.

Position is a fallback for the case where the words changed language, and it is the most dangerous thing to trust on
its own: Save sits next to Delete, and the neighbour of the right control is often the destructive one. So position
only corroborates when **exactly one** control of that kind, in that application, stands inside the radius of where the
recorded control stood. Two of them is a coin toss, and a coin toss asks the person. An Arabic control usually keeps
its automation id in English - `حفظ` with an id of `save` - so most cross-language heals corroborate on the id and
never need the position rule at all.

`HealingTests` holds six cases: the tray proposal is asked, a corroborated proposal at exactly 0.60 is applied, an
uncorroborated one at 0.60 is asked, and corroboration itself.

## Ran on the Windows runner

`tests/Dastur.Windows.Tests` launches a real WinForms window (`tests/Dastur.TestTarget`), teaches a task by
performing it with real `SendInput` while observing through UI Automation, compiles it, replays it through
UI Automation, and asserts the output file plus a replay time under 2000 ms. It also has a failure case that
renames a control so the replay cannot find it and requires the run to fail and write nothing, a case that
heals that renamed button and requires `verified-healed`, a case that marks the step destructive and requires
the run to pause instead, and a case that has Windows' own scheduler run the skill.

The CI jobs `record` and `replay-elsewhere` run that suite on `windows-latest`. Numbers from the run for
`a99cbbf`, all three jobs green, 9 of 9 Windows tests passed:

- a clean replay: **900 ms**, three assertions held;
- a healed run: **950 ms**, recorded as `verified-healed`;
- a destructive step: paused, not healed, with the window handed back to the person;
- a renamed control with no healer: failed at the named step and wrote no file;
- the same skill file on a second, different runner: **1152 ms**;
- a scheduled run: the task was created in Windows' scheduler for 09:00, `schtasks /Run` returned exit 0,
  and the run verified in **171 ms** with `trigger schedule`, the machine recorded, after which the
  task was removed.

Replay times move a few hundred milliseconds between runs; the bar is 2000 ms and is not relaxed for a
headless runner.

## Teaching with a real hand, on the runner

The window no longer tells anyone to run a command, so the path behind the Teach button is now held to a real hand:
the test starts the global hook, types with real keystrokes and clicks the Save button with a real mouse click, stops
the hook, compiles what it caught into a skill, and then replays that skill on the same window.

`abc46a1` passes: **23 events recorded** - the window focus, the field focus, twenty characters, the click and the
button focus - compiled into a skill that validates, and **replayed verified in 268 ms** with the note in the file.

It took three runs to get there, and the first two are worth recording because the product was wrong, not the test:

1. The hook recorded the focus and the click and **no typing at all**. A character that arrives without a virtual key -
   which is how injected text arrives, and how an input method hands over Arabic - carries itself in the scan code,
   and the hook dropped it. A person typing Arabic would have been recorded as typing nothing. Fixed in `bc05a84`.
2. The compiled skill then had no launch step, because the window was already open when teaching began, and the test
   killed the window before replaying. That one was the test's fault and it says something true about taught skills:
   a skill taught from a window that is already there expects that window to still be there.

## A taught sentence that came back as its tail

`d45b124` went red on the runner in that same teach test, and the product was wrong again. The compiler kept typing
in one field as one step only while the keystrokes arrived less than 1.5 seconds apart; the runner typed the sentence
slowly enough that it split into **three set-text steps**, and a set-text step sets the field's whole value. Replaying
that skill would have put the last fragment in the field and saved the tail of what the person typed.

The fix is that nothing about the clock decides where a step ends: one run of typing into one field is one step, and
what ends it is something else happening - a click, a focus, a hotkey, another window. The same recording now compiles
the same way on a fast machine and a slow one, which is what the compiler's own description always claimed.

The time limit was only half of it. The runner then showed the same sentence split into three steps with the clock
gone: the hook reports a window focus, and the field being focused again, while a person is still typing into that same
field, and each of those ended the run. A focus event is not a change of place on its own; typing into a different
control ends the run, and that is the only thing that matters: where the keys go.

It took two attempts, and the first one is worth recording. `717b982` carries that fix's message and only a
documentation change: the edit was lost before the commit, so main kept the time limit while its own STATUS said the
time limit was gone. The run on `10c6ae2` then went green - **23 events -> 2 steps, replayed verified in 151 ms** -
because the runner happened to type fast enough that run, not because anything had changed. A green run after a fix
that did not land is the worst kind: it says the bug is gone. The change itself is in the commit that follows, and the
number to trust is the teach test's own count of set-text steps, which is now one by construction.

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

## The window speaks to the person, not the developer

The empty state used to say `Teach one with: dastur record --name "Save a note"` - a command line, in a desktop app,
on the first screen a person sees. It now says "Nothing on the shelf yet", one sentence about what teaching does, and
a **Teach a skill** button. The button starts recording what the person does, shows a bar with a name field and a
Stop, and on Stop compiles what it saw into a skill and says whether it could be kept and why.

The rest of the interface was read for the same leak - a flag, a command, a path, a port, an address - and there are
none left in what a person reads. The folder path is still shown where it belongs, next to the skills, because that
is a real place on their disk rather than an instruction.

Teaching by doing uses the same compile-and-validate path the Windows end-to-end test already proves with a scripted
recorder; what is new is the window calling it. The global hook that watches a person's own typing is still the least
proven part of the repository - it is listed under the limits below and has not been exercised by a hand on a real
desktop.

## The front door is in the window

The rail offered Ask, Activity and Settings and only Skills did anything. Ask is now a real view: a box for what the
person wants in their own words, a Do it button, and the steps drawn as they happen. Behind it is the same loop the
command line uses - the model proposes one action at a time, the app checks the ask's own evidence and decides when
the task is finished, and what finished is kept on the shelf without being asked. With no model set up it says so in
a sentence rather than failing.

Activity and Settings were removed from the rail rather than left as buttons that open nothing. They come back when
they exist.

The first photograph of the Ask view showed the shelf's heading and its right-hand panel still on screen beside it -
two views at once, with a scrollbar between them. The window now shows one view at a time, and the photograph above
is the second attempt. That is the second time tonight a layout defect was found by looking at a picture of the
installed app rather than at the code.

## Activity: every run, newest first

The third view is the record. Every run of every skill, newest first, with the skill, when it ran, whether a person
started it or a hotkey or a schedule did, how it ended and how long it took - and the reason when it did not end well.
Nothing is summarised away and nothing is hidden behind a filter.

It reads the same history files the engine already writes, so a run that happened from the command line, from a
hotkey or from a schedule shows up in the window without anyone copying anything.

It took three photographs to get right: the view could not be opened by name, then it opened beside the ask instead
of in its place, then it took the shelf's row rather than its width. Every one of those was invisible in the code and
obvious in the picture of the installed app.

## Hotkeys and schedules, from the window

A skill with a hotkey is now registered when the window opens, on the thread that owns the window the keys belong to,
and pressing the key runs it. A combination the system or another Dastur already owns is refused, and the reason is
shown on the skill's row - a key that looks assigned and never fires is the defect this is written to avoid. The test
for it is on the runner: a second listener takes `ctrl+alt+8` first, the next registration is refused, and the
refusal has to name the chord or the thing holding it.

A scheduled skill shows when it next runs, read from Windows' own scheduler, on its row.

The search box at the top of the window was a decoration. It is now a field that filters the shelf by name, and the
shelf says "No skill matches that." rather than going blank.

The installer job now puts one skill on the shelf before it photographs the window - the sample skill, with a hotkey
and a schedule in the library's index - because an empty shelf proves the empty state and nothing else. That picture
found two more defects the code did not show: the hotkey never appeared on the row, because the index was read the
wrong way round (it maps a chord to a skill, not a skill to a chord), and a card's foot wrapped one word at a time
until "every day at 09:00" was four lines. Both fixed; the picture now shows a row with "Ctrl Alt 9" and its next run.

## Renaming, deleting, and setting the key and the time - in the window

A skill can be renamed on its own name (Enter keeps it, Escape leaves it), deleted after the window asks first, and
given a key and a time without opening a file. Deleting takes the skill's file, its hotkey and its Windows scheduled
task with it, because a chord that runs nothing and a task that runs a deleted skill are both worse than no chord and
no task.

The installed app now proves all of it on the runner, through the page's own messages, and writes down what the disk
looked like afterwards:

```
{"ok":true,"was":"notepad note","renamed":"Renamed from the window","renamedOnDisk":true,
 "hotkey":"ctrl+alt+8","hotkeyFromWindow":true,"scheduled":"every day at 09:15",
 "scheduleFromWindow":true,"taskNextRun":"12/20/2026 9:15:00 AM","taskCreated":true,
 "taskGone":true,"fileGone":true,"hotkeyGone":true,"scheduleGone":true,"skillsLeft":0,"cardsAfter":0}
```

A photograph cannot show that a file is gone, so the window says it in a file instead. Getting to that line took three
runs, and the two failures were real defects, not test noise:

- The shelf listed a skill whose file was named `notepad-note.skill.json` and then failed to open it with
  `no skill "notepad-note-1797685854"`. A skill is found by the id inside its file now, not only by the file's name,
  so a file copied into the folder by hand still opens, runs and deletes.
- Renaming that skill wrote a second copy beside the first under the id-shaped name. The delete removed one file, the
  hotkey and the schedule, and the card came straight back. A rename now writes back to the file the skill already
  lives in, and a delete removes every file that holds that skill.

The card also lost two things the last photograph showed: the second "Not run yet" under the name, which the badge
already said, and the four numbered boxes, which said nothing the "4 steps · 2 assertions" line does not. The shelf's
cards now fill the width they are given, so one skill does not sit in a half-width column with its name wrapped.

The new strings are English and Arabic like the rest of the window; the Arabic is machine-written and is waiting for
Bilal to correct it before it counts as shipped.

## A scheduled run is a real run, and the shelf knows it

A time set in the window pointed the Windows task at the window itself, so the task opened a second Dastur on a library
called "run" and did nothing; the shelf would have gone on saying the skill had never run. The task now runs
`cli\dastur.exe run <id> --library <root> --trigger schedule`, and the installed app's check proves the whole path on
the runner rather than trusting the task's existence:

```
"taskCommand": "\"C:\Users\runneradmin\AppData\Local\Programs\Dastur\cli\dastur.exe\" run \"notepad-note-1797685854\"
                 --library \"D:\a\_temp\edit-skills\" --trigger schedule",
"taskRunSaid": "SUCCESS: Attempted to run the scheduled task \"Dastur\notepad-note-1797685854\".",
"scheduledRunRecorded": true, "scheduledRunWaitedMs": 6000, "historyTriggers": "schedule", "scheduledRunStatus": "failed"
```

The record is there six seconds after Windows was asked to run the task, and the shelf reads that record, so a
scheduled run is not invisible. That particular run ended `failed`: the sample skill drives Notepad, and Notepad on
that runner did not give it the window it expects. The scheduling path is what this proves; the sample's fidelity to
a real Notepad is a separate question and is not claimed here.

Getting that line took four runs, and every failure was a defect in the check or the product, never in the schedule:

- the check read the task after deleting it, so both answers were "not found";
- "Task To Run" is only in the verbose listing, so the check was reading an empty line and could not tell a task
  pointed at the window from one pointed at the command line;
- the task really was pointed at the window, which is the defect above.

## What the shelf says now

The line under the heading reads "1 skill" and no longer prints the folder it lives in; the folder is behind "Open the
folder", where a person would look for it. A card fills the width it is given, so one skill is not a half-width column
with a wrapped name. A skill that has run and needed no decisions says "Nothing had to be decided: every step did what
the skill says" instead of "No run yet, so nothing has been decided" - the wrong one of those makes a person think the
run was lost.

## The one skill a new install shows now works

The sample skill that the installer puts on the shelf could not type. On the runner, Notepad's text area is
`Document name="Text Editor" id="15" class="Edit"` - the control type is Document, not Edit, and the name has a capital
E - and the sample asked for `Edit "Text editor" #15`, so it failed to find the field on the very machine a person
would first run it on. `dastur tree notepad` now prints exactly that list, and the sample is written from the output
rather than from memory of an older Notepad.

Proven on the runner (main bf9dac5) by the installed app's own check, which asks Windows to run the skill's scheduled
task and waits for the record:

```
"scheduledRunStatus": "verified", "scheduledRunWaitedMs": 2000, "cardBadgeAfterRun": "Verified",
"panelAfterRun": "STEPS 1 launch notepad.exe 2 wait WindowPresent Untitled - Notepad
                  3 type into Document \"Text Editor\" #15 in notepad 4 keys ctrl+s
                  | WHY IT WENT THERE • 3 · description · 95% Document \"Text Editor\" #15 in notepad was fou..."
```

Three things are true in that line at once: the task Windows ran was the real one, the skill replayed and verified on a
real Notepad, and the window's shelf knew about it - the badge says Verified, not "Not run yet", and the panel explains
the step with a rule and a confidence instead of saying nothing had been decided.

The reason the sample failed before was on the machine, not in the scheduler: `dastur tree` printed it in one run.
That command is now part of the product, because "the step does not find its control" is the question every broken
skill asks and the answer is a list.

## Pressing Run in the window, proven the same way

The scheduled task and the Run button are different entry points, and the check had only proved the first. It now
presses Run on the sample after the scheduled run, closes the Notepad the scheduled run left open so the skill has one
window to type into, and reads the line the window prints:

```
"scheduledRunStatus": "verified", "scheduledRunWaitedMs": 4000,
"windowRunStatus": "verified",   "windowRunMs": 1691, "windowRunSaid": "ran: Verified in 1691 ms",
"cardBadgeAfterRun": "Verified"
```

The cross-machine replay test also failed once on the way here, and not because anything was slow in Dastur: the whole
replay took 2365 ms and 1504 ms of it was Windows starting the app and its window appearing. The test printed the
steps and every one of them was ok. Its bar was 2000 ms for the whole replay, which measures the runner's process
launch as much as Dastur. It now prints both halves and holds each to 1.5x a measured run - 2365 ms total and 861 ms
of Dastur's own work, on the runner at a992163 - so a 50% regression fails and a slow launch does not. A round number
picked to be safe would have needed a doubling before it said anything.

## A skill can be started three ways, and the record says which

The window's Run button, a global key and a Windows scheduled task all reach the same replay, and each one is now
proven on the runner by the installed app itself - it presses Run, sends the chord with `SendInput`, and asks Windows to
run the task, then waits for the record:

```
"scheduledRunStatus": "verified", "scheduledRunWaitedMs": 4000,
"windowRunStatus": "verified",   "windowRunMs": 1658,
"hotkeyRunStatus": "verified",   "hotkeyRunMs": 1567, "hotkeyRunWaitedMs": 2000,
"historyTriggersAfterKey": "schedule,app,hotkey"
```

Getting the third one took two runs and found a defect a person would have hit on their first key: setting a key in the
window re-registered the hotkeys by making a second listener, and the named semaphore that stops two copies of Dastur
fighting over chords refused it - so the key was reported as "taken" and never fired. The old listener is disposed
first. `hotkeyProblem` is empty and `hotkeysActive` is true in the run above, and the record's three triggers say the
three starts are distinguished rather than all filed as a person pressing Run.

The Activity view used to print the engine's word for how a run started ("app", "hotkey"). It says "from the window",
"from a key", "on a schedule" or "by hand" now.

## Ask, driven from the installed window

The Ask view had been photographed and its loop had been proven from the command line, but nobody had ever pressed Do it
in the installed app on the runner. The window now does it to itself: it presses Ask in the rail, types a goal, presses
Do it, and writes down what the window said and how long it took.

```
"viewShown": "ask", "modelConfigured": false,
"askSaid": "It was not kept: no model is set up yet, so there is nothing to ask", "askMs": 507
```

With no model set up that sentence is the correct answer, and the check requires it rather than accepting silence. The
bar is 760 ms, which is 1.5x the 507 ms measured on the runner at 48ad38c, so a 50% regression fails.

The first version of this check passed a message asking the app to switch view, which did nothing at all: the app sends
view messages to the page and does not accept them, so the view never opened and the check was testing a message with no
handler. It presses the rail's button now, which is the path a person takes, and reads the view's height to see it is on
screen.

## What Ask needs from the person, said while they type

A goal that names the words in quotes and says how the person would know it worked gives the app two things it can act
on and check without a model. A goal with neither leaves it with nothing to type and nothing to verify, and the run is
then whatever the model can manage on its own - which, at 3b, is pressing Save.

The window says so while the person is typing, in the same reading of the sentence the run will use, so it cannot
promise a check the run will not make:

```
"goalHintShown": "Name the words in quotes, and say how you would know it worked. Then the app can type them and
                   check the result without asking a model.", "askMs": 506
```

The installed app's check requires that hint for a goal that has neither, and requires it to be absent when the goal
has both. The check's own pause while the hint appears is not inside the 506 ms: the clock starts at the press, because
what is being measured is how long the window takes to answer.

## Activity, with a run in it

The shelf is now run once before it is photographed, so the picture is of a shelf that has run rather than an empty
Activity view that proves only the empty state. On the runner at 61ae9bb the seeded skill replayed on the runner's own
Notepad and verified:

```
ok   0. launch notepad.exe  44 ms
ok   1. wait WindowPresent Untitled - Notepad  150 ms
ok   2. type into Document "Text Editor" #15 in notepad  238 ms
ok   3. keys ctrl+s  164 ms
ok   assert WindowPresent("Untitled - Notepad")
ok   assert TextPresent("Note for {{today}}" on Document "Text Editor" #15 in notepad)
VERIFIED in 2119 ms
```

and the Activity view in the installed window shows it as `notepad note - just now - by hand - Verified - 2119 ms`, with
the card's badge saying Verified rather than "Not run yet". The phrase for how a run started comes from the record: a
key says "from a key", a task says "on a schedule", the window says "from the window", and anything started deliberately
by a person says "by hand".

## The rule this repo's checks follow

Every defect found in this project since the window became a product was found the same way, and the rule is now
written down because it keeps being the thing that works:

> A check drives the thing a person drives, and it looks at what a person would see.

And the corollary that cost four red commits in one morning:

> A check that samples at a fixed moment is measuring the machine, not the program. Speed it up or slow it down and it
> reports the change as a defect.

Making a command-line run go from 20,334 ms to 344 ms broke four checks in a row, none of them about the app: a click
sent at a button's position while a window was still laying itself out, two tests driving one desktop because one class
was not in the shared collection, a Stop press timed against a run that had already finished, and a page read 200 ms
after the button that appears at its first step. Every one was a fixed sleep or a single look. They now all wait for the
thing itself, with a bound, and print how long they waited - `Wait-Until` in the workflow checks, `WaitUntil` and
`WaitForPage` in the window's own checks, `WaitForEvents` in the tests. The numbers they print are in the evidence, so a
slow machine shows up as a slow machine rather than as a defect.

Two examples from tonight, both of which passed while proving nothing. A check asked the app to switch to the Ask view
by posting a message; the app sends view messages to the page and does not accept them, so the view never opened and the
check was testing a message with no handler. Another read a scheduled task's command line from a listing that does not
contain it, so an empty answer looked the same as a task pointed at the wrong program. Both were repaired the same way:
press the button, then read what is on screen; ask Windows to run the task, then read the record it wrote.

And the rule that came out of the Arabic panel tonight, which is the same shape as the two examples above:

> Every check has to prove it looked at something. It prints the count of what it examined, and it fails when that count
> is zero.

`panelEnglish` was written to read the note and the found line under each step in the Arabic window, and its first run
answered **ok:0**: a quiet window has no run, so there was no found line to read, and a check that examined nothing
called itself clean. It is measured on an Arabic window *with a run in it* now, and the assertion is `^ok:[1-9]` - the
count is in the answer, and zero fails.

The other half of the same rule: a check that reports a correct thing as broken teaches whoever reads it to ignore it.
The same measurement answered **bad:2** for the English window, where " in " and " at " are the right words, so it says
**not-arabic** there now instead of a failure nobody should act on. Both halves are cheap when a check is written and
expensive afterwards.

The third half, learned the hard way and three times in one afternoon: **the check is more likely to be wrong than the
program.** A proof added since then asserts its own setup first and names which fact failed, not only that the thing it
wanted was absent - the two-library proof refuses itself when the library it just opened has a settings file of its own,
and names the remembered path when that is what went wrong. A check that can only say "the sentence was missing" sends
whoever reads it to the wrong file.

The corollary is about bars. A threshold is calibrated against a measured run and stated as a multiple of it - the
replay bars are 1.5x 2365 ms total and 861 ms of work, the ask bar is 1.5x 507 ms - so a 50% regression fails. A round
number picked to be safe only catches a catastrophe.

## A real model in the window: a job of its own, not on every push

`ask-window.yml` installs the app on the runner, puts a model runtime beside it, starts the small test app the way a
person would have it on screen, opens Ask in the installed window, types a goal, presses Do it, and then checks two
things: what the window said it kept, and whether the words the goal asked for are in the file the save wrote.

It runs nightly and on demand. It is not part of the push path because a model runtime, a 3b pull and a screen worked
out by a model is about ten minutes, and a suite that takes ten minutes more on every push is a suite people stop
reading. Until it has run green, the honest sentence stands: the loop is proven from the command line, the view is
proven to open and answer in the window, and the two have not met in the window on the runner yet.

## The model evidence, re-run on main c5b4822

Three models, two runs each, on the runner - the honesty run first, then the whole loop - and the same skill replayed
with nothing configured:

| model | honesty run | loop run | disagreements | replay of the kept skill |
| --- | --- | --- | --- | --- |
| `qwen2.5:3b` | `Done` in 90,113 ms | `Done` in 17,289 ms | nowhere | `verified` in 339 ms, 2 steps |
| `llama3.1:8b-instruct-q4_K_M` | `Done` in 124,229 ms | `Done` in 12,930 ms | nowhere | `verified` in 263 ms, 2 steps |
| `qwen2.5vl:3b` (shown the picture) | `Done` in 257,199 ms | `Done` in 187,420 ms | 2 | `verified` in 230 ms, 2 steps |

Every run was kept as `Put your text into the body field`, 2 steps. The vision model's disagreements are the app's own
check holding: it says the task is finished before the screen says so, and the run goes on until the app agrees.

The number that carries the product is the last column against the first: work a model takes 12,930 to 257,199 ms to
work out replays in 230 to 339 ms with no model at all. The run before this one (458dda7) measured 192 to 275 ms of
replay and 12,645 to 253,774 ms of model time; the shape holds, the milliseconds move with the runner.

## The switch that did nothing is gone

The sidebar had an Observer card with a switch and the line "Off. Nothing is watched until you turn this on." The switch
had no handler, the app had no message for it, and there is no observer running in the app at all: it was a control that
looks like a setting and does nothing, which is the defect this project keeps finding by looking at pictures. It is
removed, the way Ask, Activity and Settings were removed from the rail when they opened nothing.

It comes back when there is something behind it. The observer itself exists and is tested on its own; what does not exist
is the part that runs it in the app and the switch that would turn it off again.

## A skill taught in the installed window, and it runs

The product's whole promise, proven in the installed app on the runner: press Teach, do the task in the other window
with a real hand, press Stop, name it, and run it.

```
"teachingBar": "recording", "recordedEvents": 32,
"windowSaid": "Kept as \"Save a note from a taught hand\" · 2 steps",
"stepsText": "type into Edit \"Body\" #body ... in Dastur.TestTarget | invoke Button \"Save note\" #save ... in Dastur.TestTarget",
"replayStatus": "verified", "replayMs": 245, "teachMs": 6268
```

Thirty-two events went in; two steps came out, both of them the right ones; and replaying what was kept verified in
245 ms. The hand was synthesised with `SendInput`, which is what a hook sees from a real one, and the recording ran in
the installed app rather than in a test harness.

Getting there found one defect in the product and one in the check:

- The Teach button only existed in the empty state, so a person with one skill had no way to teach a second. It is in
  the window's head now, next to the folder.
- The check's click and keys were landing on Dastur's own window, which was in front of the test app, so the recording
  caught one step and the replay failed. The check brings the other window forward first, the way a person switches to
  it.

## A run that is going can be stopped

While a run is going, the Run button is a Stop button, and pressing it stops the run between steps. The record says
`paused` with the sentence rather than `failed`: a person stopping a run is not the skill going wrong, and the history
should not blame it.

```
"stopButtonWhileRunning": "shown", "stopAttempts": 1,
"stopStatus": "paused", "stopReason": "you stopped it before step 4", "stopWaitedMs": 500
```

Two smaller things a person does that the window now answers: Enter asks in the Ask box (Shift+Enter is a new line, and
the check uses the keyboard rather than the button), and the skill that was just taught is the one on screen when the
shelf redraws - the check reads back which card is selected, and on the runner at 6bd23c3 it was
`Save a note from a taught hand`, replaying `verified` in 188 ms.

The stop is checked before each step and never in the middle of one, because a half-done click is worse than a step that
finishes and then stops. A unit test pins the pause without a desktop, and the installed app's check presses the button
during a real run and requires the record.

The first attempt at that check waited 250 ms before pressing and the sample had already finished, so the record said
`verified` and nothing was proved either way. It presses at 150 ms and tries up to three times, and it writes down the
last run's status so a press that lands too late can be told apart from a stop that does not work.

## The window is not the program

A hotkey belongs to the process, so closing the window took the keys with it: a person teaches a skill, sets a key,
closes the window, presses the key, and nothing happens. The close button now hides Dastur to a tray icon and says once
that it is still running; the tray opens it again or quits it. Schedules were never affected - they are Windows tasks
running the command line, with the window closed.

Proven in the installed app on the runner (`4ecbf82`): the window closes, `ctrl+alt+9` still runs the skill on the
shelf, `verified`, with the record's trigger `hotkey`:

```
{"windowVisibleAfterClose": false, "hotkeysRegistered": 1, "chord": "ctrl+alt+9",
 "hotkeyRunStatus": "verified", "hotkeyRunTrigger": "hotkey", "hotkeyRunWaitedMs": 1000}
```

That change broke a Windows test the same day, which is the useful part: `WindowTests` closed the window and waited for
the program to exit, and now the program stays running on purpose. The test quits properly. A red build on main for
twenty minutes, fixed on top, no rewrite.

## The head of the panel

The picture of the installed window, read at native resolution, showed the head of a skill's panel doing two things at
once: "Failed in 5 ms · 2" and then "assertions" alone on the next line, the reason squeezed into a narrow strip beside
it, and the status dot centred between the two lines so it belonged to neither. It was one flex row where it needed to be
a stack. It is now the title, the verdict with the dot on its line, and the reason under it, indented to the words rather
than to the dot.

Measured in the installed app on `19ee42f`, not eyeballed:

```
{"verdict":"line","lines":1,"dotOffLine":0,"reason":"shown","reasonIndent":0,"reasonNarrow":0}   waited 3 ms
```

One line box for the verdict, the dot 0 px off that line, the reason flush with the inline start of the words and as wide
as the panel. Two things would have made that reading lie, and both are handled: a span that is a flex item reports one
rect however many lines it wraps to, so the line boxes come from a range over the text; and the edges are compared at the
inline start, so the same measurement is meaningful with the window in Arabic instead of reporting a 300 px indent.

The condition behind it was then made to fail before it was trusted - five conditions were trusted without that during
the day and each cost a run - by rendering the two states it is meant to catch inside the same script as the reading, on
`4b12105`:

```
{"oldShape":{"verdict":"no line"},"noReason":{"verdict":"line","lines":1,"reason":"none",...},
 "afterRestore":{"verdict":"line","lines":1,"reason":"shown","reasonIndent":0,"reasonNarrow":0}}
```

The first version of that probe was itself the race: the page redraws from the app's state between two round trips (a run
writes history, the app notices the file change and posts the state back), so the head it injected was gone before it
read it, and `713218d` went red saying the check could not tell the old head from the new one. It can. The set, the read
and the restore now happen inside one script, with the measurement defined once and used by both.

## The audit at the sizes nobody measured

Every audit above ran at the size the window picks for itself, which on the check's 1024x768 screen is 964x660. A person
drags a window around, and the size nobody measured is the size they will use: the minimum is 1040x680, or the screen
less a margin on a screen smaller than that, so 964 is already below the minimum and nothing has ever measured a
narrower one.

`--size WxH` opens the window at a size a check asks for, and the window still stops at its minimum: a size below the
floor comes out at the floor, which is a claim of its own and the installer job now proves it (asked for 400x300, the
window has to come out no smaller than 900x600, and clean there). A second flag, `--ignore-minimum`, is the only way to
measure below the floor.

That measurement was made, and it answered the question the other way. On `9519721` the whole audit ran at **800x660**
with the minimum lowered, and the three-column layout does not survive it: the header's actions sat **131 px** past the
edge of the header, the watch switch **101 px** and the evidence switch **93 px** past theirs, and four boxes held words
outside themselves (**116**, **78**, **70** and **105 px**). The shelf, the panel and the 216 px rail do not fit in 800.

So **964 stays the floor** - it is the size the layout is built for, and it is already the size a 1024-wide screen
allows - and the job proves the floor rather than driving the program into a size it cannot draw. The 800 measurement is
recorded here because it is the number behind that decision, not because the run is repeated: a check that drives the
product into a size it cannot handle is worse than no check, and the floor exists so a window never gets smaller than
the layout can survive. What would change the answer is a layout that holds at 800, and that is a piece of work with a
design decision in it rather than a flag.

## The window measures its own layout, in both languages

Every layout fault found on 22 December was found by squinting at a screenshot: a clipped reason, a dot between two
lines, header buttons adrift, a verdict broken in half. Each was one instance of a class, and the class is measurable:
words wider or taller than the box that holds them, and a mark that is not on the line of the words it belongs to.

The window now measures that itself on the screen it is photographing, in both languages, on `e45c67f`:

```
quiet window:    body 621px, 76 boxes measured, probe 4     clean
running window:  body 621px, 99 boxes measured, probe 4     clean
Arabic window:   76 boxes measured                          clean
```

and it is shown the faults it is meant to catch before its clean reading is believed:

```
injected overflow    div#audit-probe-wide holds words 203 px outside its box   (Arabic - the RTL case)
injected off-line    span.dot.failed is 10 px off the line of the words beside it
old panel head       18 px off (English), 20 px off (Arabic), and clean once put back
```

Words are measured from the text rects themselves rather than `scrollWidth`, which does not report overflow that leaves a
box on the other side - the one direction Arabic needs - and the walk stops at anything that scrolls, because words inside
something that scrolls answer to it and not to everything above them. The reading carries the number of boxes it
measured, and the workflow requires at least twenty of them in each language and two inside the injected fault, so an
audit that measured nothing fails instead of reporting clean.

That last requirement is not theoretical. It took six runs to get this check right, and every one of them found something
in the check rather than in the app: `scrollWidth` blind in Arabic, a page audited before it was laid out, a gate that
parsed a number and so read a fractional height as no height, a capture that named its view after waiting for it, an audit
that measured nothing because the shelf has no container of its own, and a probe whose "fault" shared the baseline of its
own words. The measuring of the window was wrong five times before the window was ever wrong once.

The sixth was the same shape and it only showed up when the Arabic window got a run in it. "Is anything wider than the
view" looked at the right edge of every element and nothing else, which is the right question in an English window and
half the question in a mirrored one: an element that is too wide in Arabic starts at the right and runs off the **left**.
So the probe put a 2000px element in the Arabic running window, the measurement answered **fits**, and nothing failed -
because the probe's answer in that window was not being asserted either. Both are fixed on `221eca5`: the measurement
looks at both edges and at both paddings of the parent, and the Arabic running window's probe is required to be caught
before its clean reading counts.

The same question was then put to every other measurement in the window, and only one more answered badly: the header's
buttons were measured against the header's **right** edge, which is the end of the row in English and the wrong side in
Arabic. It measures the end of the row now, whichever end that is, and the Arabic running window has to report it within
2 px. The rest already measured both directions - the layout audit takes the larger of the left and right overflow of
words against their box, the panel head's indent uses `paddingInlineStart` with the direction read from the page, and
the rail's label check compares widths rather than edges, which reads the same in both directions.

## A lesson ends from the keyboard

Pressing Teach puts a bar in the window and asks the person to do the task in another one. The only way to stop was to
come back and press Stop, and the command line has had `ctrl+alt+q` for this since the first recorder - so the window was
the one place without it.

Proven in the installed app on `941c0d0`, from the window's own report:

```
the bar said 'Recording. Do the task in the other window, then press Ctrl Alt Q to stop.'
and the key it names ended the lesson in 53 ms
```

The check requires the bar's sentence to name the key, presses it the way a hand would, and requires the bar to go. A bar
that stops saying the key fails, which is the same rule as the layout audit applied to text a person reads.

The chord is registered when the lesson starts and taken back when it ends, so it is not left holding a key it no longer
uses; if a skill already has it, the bar says that instead of naming a key that does nothing.

## The model box can be tested, and the shelf invites the next one

Ask is the app's headline and it needs a model. The window asked for an address and a name and offered nothing else, so a
person found out whether the pair worked when a task failed at the end. There is a Test button now: it asks the address
one small question in the same shape a run would, saves nothing, and answers in the window.

Proven in the installed app on `47bf525`, both answers, against a stub model the check starts itself:

```
Test said 'Nothing answered at that address, so check that the model is running and that the address is right.'
     with nothing there, and
     'self-test-model answered in 31 ms, so this address works.' with a model
```

The check presses Test with nothing listening and requires the sentence and the red ink, then against the stub and
requires the model's reply. Four engine tests cover the probe's three answers, so 293 tests now.

Under the fields there is one line saying where a model comes from - Ollama or LM Studio on this PC, start it, copy the
address and the name it shows - because the failure was that the app asked for something and offered nothing.

And the shelf with one skill on it was a card and then nothing, which reads as a page that failed to load. The next slot
is an invitation now, drawn as a dashed tile the size of a card, and it is deliberately not a card: it is not a skill, and
every count of skills in the proof would have been wrong by one. The check requires it to be there, to be a button, and
not to be counted.

The layout audit found the first fault in the app on the run that introduced it: `span.plus holds words 3 px below its
box` - line-height 1 on an 18 px glyph in a flex row leaves the glyph taller than the box the row gives it. Fixed with
line-height 1.4.

## The Arabic counts in bands

Arabic counts one, two, three-to-ten, then the singular again, and one and two are said without a numeral. The window
said `1 خطوات` for one and `2 خطوات` for two, `11 تحقّقات` at the top end, and `2 مهارات` on the shelf - wrong in a way
nobody who does not read Arabic can see, which is why it survived a day of reading pictures.

Fixed in the four places it showed, with الجدولة (scheduling) for "Runs" becoming متى تعمل, and "Cleared" no longer
saying "deleted". The window now reports its own counts for one, two, three and eleven, in whichever language it is in, so
the check reads what a person would read. Both languages assert all four bands on `47bf525`:

```
1:خطوة واحدة|تحقّق واحد ; 2:خطوتان|تحقّقان ; 3:3 خطوات|3 تحقّقات ; 11:11 خطوة|11 تحقّقاً
the shelf says: مهارة واحدة
```

Two Arabic questions are still the owner's and are untouched until he answers: whether "Ask" stays Latin inside Arabic
sentences, and which brand the tray carries.

## How these checks were proved able to fail

A check that passes is worth what it would say if the thing it examines were broken. Reading the check does not answer
that, so each new one was proved by breaking the program on purpose on a `checks/**` branch - never on main - and reading
what the check said. The installer job runs on those branches for exactly this reason.

Two kinds of row, and the table now says which it is. A row is either a **live record** - the run record for that
branch's commit is still on an evidence branch, and the row names the branch it can be opened on - or a **quoted
sentence**, where the sentence here is all that is left and the branch named beside it is the only artifact of the
break. As of 1 January 2027 all 34 rows are quoted sentences: no branch named here has a surviving run record, because
the publisher kept only the newest five records per branch and those five are recent commits on main. That pruning is
fixed - a record whose commit this file names is now kept however old it is (`scripts/publish-evidence.sh`) - and the
kinds are checkable rather than remembered:

    git fetch --depth=1 origin ci-evidence ci-installer-evidence ci-strings-evidence ci-model-evidence ci-ask-evidence
    python3 scripts/check-citations.py

It prints one line per branch named here, with the kind and where the record can be read, and fails if a branch this
file names no longer exists. A new row cites the run record the moment it is published, and its branch is deleted once
the red is quoted here - which is only safe because the citation is what stops the record being pruned.

| broken on purpose | what the check said |
| --- | --- |
| the missed-run rule counts a run Windows did as a run that did not happen (`checks/missed-run` (quoted sentence)) | `a timetable Windows ran at 12/24/2026 7:16:02 PM was reported as a run that did not happen: 'missed-probe at 2026-12-24T17:00'` |
| the person's answer about starting with Windows ignored (`checks/startup` (quoted sentence)) | `a repair put the shortcut back after the person said no and the launch did not take it away: it did 'leave'` |
| the Ask leg types into the box and never presses it (`checks/ask` (quoted sentence)) | `the window said nothing after Do it` |
| the sentence about the last library taken away after it was set, before the page is told (`checks/note` (quoted sentence)) | `a library with no settings of its own said nothing about the one opened before it` - and the line above it, `note '' hidden=true`, shows the sentence was set and then lost |
| a judged due time never recorded, so the warning repeats (`checks/once` (quoted sentence)) | `the same missed run was said again on the next look: 'missed-probe did not run at 17:00 today...'` |
| nothing (main) | green: `the Arabic window found 1 missed run(s), held 1 for review, said 0` and `the same timetable after Windows ran it: judged 1, found 0, said 0` |
| one Arabic rule name put back in English in the table (`checks/panel-ar-name` (quoted sentence)) | `the panel under the finished run in the Arabic window is not in Arabic, or was not measured: bad:1:3 · description · 95%` |
| the panel draws no decision line, while the run still verifies (`checks/panel-ar-count` (quoted sentence)) | `the panel under the finished run in the Arabic window was read for 0 decision line(s), so nothing there says the five rule names are in Arabic: 'ok:2+0' - what the run left was 'تم التحقق | no decision line'` |
| the wait for the run's record removed, so the panel is read while the run is going (`checks/panel-ar-status` (quoted sentence)) | `the run this check started in the Arabic window ended as 'no run recorded', so the panel has no finished run to read: 'تم التحقق | 3 · الوصف · 95%'` - and the card badge in that same line says the run did verify, so the check was reading before the record was written, which is the fault it names |
| the hook records input into Dastur's own window again, so the skill's own name typed into the bar becomes a step (`checks/selfwindow` (quoted sentence)) | `FAILED: the keys typed into the recording bar became a step of the skill: 'type into Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget | invoke Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget | wait WindowPresent Dastur | type into Edit "Name this skill" #teachName .name in msedgewebview2'` - four steps where the task has two, and replaying that skill failed |
| the root conclusion goes back to one bare word, about no tree in particular (`checks/root-bare` (quoted sentence)) | `FAILED: the root conclusion does not say which commit it is about, so a reader cannot tell whose run the word belongs to: 'passed'` |
| the give-up path stops photographing what it gave up on (`checks/giveup-picture` (quoted sentence)) | `FAILED: the window gave up and left no picture of what it gave up on: D:\a\_temp\selftest-gaveup.png.timeout.png` - and the record it did leave named the view, the run and the window in front (`"foreground":"دستور"`), which is what the path was rebuilt to say |
| a lesson that recorded nothing sends the engine's validation sentence again (`checks/refuse-english` (quoted sentence)) | `FAILED: the line about a lesson that recorded nothing still carries English ('skill,has,steps,assertions,run,could,not,tell,success,from,blank,screen'): 'لم تُحفظ: skill has no steps; skill has no assertions, so a run could not tell success from a blank screen'` |
| a run ended by its ceiling goes back to the engine's sentence and no token (`checks/ceiling-english` (quoted sentence)) | `FAILED: the run ended by its ceiling was not recorded as that state (''), so the card had nothing of its own to say: 'it stopped responding after under a second, before it finished its first step, so the run was ended...'` |
| the note under a step is an Arabic sentence written in the page instead of the table's (`checks/position-hardcoded-note` (quoted sentence)) | `FAILED: the note under the step that cannot be found is not the sentence the window's table holds: it said 'هذا العنصر لا يمكن إيجاده بالاسم.' and the table holds 'لا يعطي هذا العنصر ويندوز أي وصف يُهتدى به، فلا يمكن إيجاده بالاسم: لا سبيل إلى تشغيله إلا في موضعه الذي سُجّل فيه.'` - the line was Arabic and had no English in it, so only this assertion could catch it |
| the view for a folder that is not there goes back to English in every language (`checks/gone-english` (quoted sentence)) | `FAILED: the Arabic window about a missing library still carries English: 'There is no folder at this address, so Dastur did not open a library.' / 'Nothing was created there and nothing was taken away.'` |
| a save that cannot be written sends the exception's own words again (`checks/save-english` (quoted sentence)) | `FAILED: the line about a save that could not be written still carries English ('The,process,cannot,access,the,file,temp,teach,skills,save,failed,check,json,because,being,used,another'): 'The process cannot access the file 'D:\a\_temp\teach-skills\save-failed-check.json' because it is being used by another process.'` - and it put a path from the machine in front of the person as well as the English |
| a sentence is put in both tables that nothing asks for (`checks/dead-string` (quoted sentence)) | `FAILED: check-strings-reachable: nothing in the program asks for or produces neverAsked - a sentence nobody can see is a sentence somebody will believe is on screen` |
| a sentence the page asks for is taken out of both tables (`checks/missing-string` (quoted sentence)) | `FAILED: the English window asked its strings table for something it does not have, or for almost nothing: 'bad:in Arabic only: stopRun | asked for and not in the table: stopRun'` - the runtime audit naming the key, which is the direction a person meets as a raw token |
| the failure notification goes back to English in every language (`checks/notify-english` (quoted sentence)) | `FAILED: the notification on an Arabic window carries English ('did,not,work,its,schedule'): 'لم تنجح مهارة | مهارة الفحص did not work on its schedule'` - the Arabic title and the Arabic skill name with an English sentence between them, which is the shape the fault takes |
| the target's own words go into the Arabic sentence unmarked (`checks/reason-no-bdi` (quoted sentence)) | `FAILED: the target's own words in the reason are not marked as their own direction, so an English name inside the Arabic sentence breaks the line: 'notepad على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته <span class="num ltr">5000</span> مللي ثانية، ولم يكن على الشاشة ما يشبهه.'` |

The second pass of two of them is the part worth keeping. The first Ask mutation was red but on the wrong assertion: with
the press removed, the leg read the line the *previous* leg had left on screen, found the word "kept" in it, and took it
as this leg's answer - so the check was right to fail and wrong about why. The check now reads the answer line before the
press and requires the answer to differ from it, and the mutation re-run fails at the line that is true. The first
missed-run mutation was also red on the wrong assertion, because the run it was about had already happened earlier in the
check; the legs were reordered and the mutation re-run fails on the sentence it names. Both of those were found by
breaking the program, not by reading the check.

The last two were broken with the symptom made to appear *after* something else had already said something, because that
is the shape that fooled two checks: a check that reads the last thing on screen reads its neighbour's line. Both caught
it - the note check on the sentence that was set and then lost, the once check on the second look speaking again.

The three Arabic panel rows each needed a second attempt, and the reasons are worth more than the rows. The first run of
the English-name break never reached its own check: the live Arabic window is checked for the same leak and caught it
first, so the stronger read was moved before the live one. The first count break and the first status break both failed on
a run that had died for a missing parameter rather than on the fault they name, which is why the check now reads the run's
own record first and says which of the two it is looking at. And the first English-name run's evidence was lost outright
by the force push described above, which is how that fault was found at all.

One check is not broken this way and is named rather than left out: the installer's own startup shortcut. Breaking it
means editing the MSI, and a mutation that edits the MSI cannot be told apart from a broken build - the thing being
mutated is the thing being tested.

## The Arabic he approved

Bilal read the eight strings and said "all good" on 24 December. They are the app's words now, and nothing changes them
except him saying so later:

- the **five rule names** in the decision line (`3 · الموضع · 95%`): `الموضع`, `الوصف`, `النافذة`, `الشكل`, `النموذج`;
- the **position and size** in the found line, which were bare numbers and are now a sentence: `عند 164,207 بحجم 752×437`,
  with the numbers still left-to-right;
- **`لم يجد عنصرًا مطابقًا`** for a step that looked for its control and found nothing;
- the **missed-run warning**, title and sentence: `لم تُشغَّل مهارة` and `لم تُشغَّل «notepad note» في 09:00 اليوم: لم
  يبدأها ويندوز. يحدث ذلك حين يكون الجهاز مغلقاً أو نائماً، أو حين لا يكون أحدٌ مسجّلاً للدخول.` اليوم and أمس name the two
  days it can name; a weekly timetable judged on an older day gets the date, because nobody has approved the Arabic for
  the other weekday names and a date is digits in both languages.

The Arabic window stops falling back to English on all of it, and the check reads the rendered panel rather than the
table: the decision line is now one of the lines that has to be in the window's language, so a rule name that slipped
back to English would fail the run.

One part of that was proved and one was named. The token that reads the decision line ran on the Arabic window and found
**zero** decision lines there - that window had no finished run on it - so counting them proved nothing, and a green from
a count of zero is the fault this file is about. What was proved then was the line itself: the English window that does
have a finished run reports its decision line as `3 · description · 95%`, which showed the selector finds it and the name
comes from the table.

The five Arabic names are read on an Arabic screen now, and the run that read them is `cf74c35`. The screen is a card in
the Arabic window that had never run - `notepad note (panel check)`, a copy of the shelf's skill under an id of its own -
pressed the way a person presses a card, with **0** decision lines on its panel before the run. Its run then verified in
**402 ms**, and the panel under it said:

- decision lines read: **1**
- the line itself: `3 · الوصف · 95%`
- the token: `ok:2+1` - two found lines under the steps, one decision line, every one of them in Arabic
- what the run left on the card: `تم التحقق | 3 · الوصف · 95%`

Two earlier versions of that check were green and proved nothing, and both are worth keeping here. The first counted only
the decision lines that *looked wrong*, so a screen that was right could never report a count of one - it answered
`ok:2+0` about a line it had read perfectly. The second counted every line but ran the shelf's skill, which had already
run through the command line: the decision line was on the screen before the check started, the wait for it returned in
**2 ms**, and the count of one was a count of one that was already there. On `a085c1d` the check's own setup assertion
caught the same class of fault again from the other side - both cards had the same name, so the press found the card that
had already run, and the run went red with "the card this check ran showed 1 decision line(s) before the run". And
`81e76b0` went red because the copy was missing the skill's parameters, so its run died on `no value given for
parameter(s): today` before any step: a failed run leaves no decision line either, and the check had called that "a panel
with nothing in it" until it started reading the run's own record first.

Everything else in that panel was already the table's: the step headings, the assertions, the note under a step, and the
words around the literals in the found line.

## Known limits of week one

- The keyboard hook has recorded synthesised input in the installed app - thirty-two events, two steps, replayed in
  245 ms - but it has never recorded a human hand. `SendInput` is what a hook sees from a hand; it is not a hand.
- Applications that expose no UI Automation tree (some Electron and Java apps, some installers) fail their steps rather
  than fall back to coordinates. That is deliberate; `--allow-coordinates` exists for the cases where a person decides
  it is worth it.
- The watch is off until it is turned on, and what it writes is a suggestion in the person's own library. It is not
  proved on a human hand yet: the check drives the same three actions with `SendInput`, which is what a hook sees from a
  hand but is not a hand. The command line reaches the same engine with `observe --on`, which is the window's own
  switch from a terminal; it is the switch that is reachable there, not a second implementation. A run drives it now -
  `ObserveCliTests` starts the command in a process, does the same task three times with real input and requires the
  suggestion on disk - and that run found the command never ended a task on quiet, so the third repeat of a task was
  offered only when the person did something else. It ends on quiet now.
- Ask needs the person to name the words in quotes and say how they would know it worked. With neither, the app has
  nothing to type and nothing to check, and the run is whatever the model manages alone - at 3b, pressing Save. The
  window says so while they type.
- The first skill is written by the installer from the Notepad that is on the machine rather than shipped: it opens
  Notepad for a moment, reads what the editor is called there (Windows 11's Notepad calls it a `Document` with
  automation id 15, the classic one an `Edit` with none), writes the skill from that and closes Notepad. If no editor
  can be read it writes nothing and says so, which leaves the shelf empty rather than showing a card that will fail.
- The Arabic in the window is machine-written. It is there because the window is bilingual, and it is waiting for
  Bilal to correct it; none of it should be treated as his words.

## The watch, in the window

The observer existed in the engine and nowhere a person could reach it. It is in the window now: a switch under the
shelf, a card when the same task has happened three times, and a Keep button that puts it on the shelf.

Three things had to be true for this to be honest rather than a demo:

- **Off until asked.** The switch reads `Watch for repeats` and the line beside it says what watching would do. The
  choice is written to the settings file, so a person who turned it on gets it back when the window opens, and a person
  who never touched it is never watched. The check requires the switch to be off before it presses anything.
- **It offers, it never runs.** Three repeats produce a card with the name of the task, how many times it was seen and
  how many steps it would be. Nothing becomes a skill until Keep is pressed, and Dismiss writes the decision down so the
  same task is not offered again.
- **A task ends when the person stops.** The engine cut one task from the next only when the next one started, which
  means the third repeat is never counted until a fourth thing happens. The window now ends a task after the idle gap
  (ninety seconds for a person, and a setting rather than a special case for the check).

Where it is proved: `tests/Dastur.Windows.Tests/ObserveTests.cs`, which opens the real window on the Windows runner,
presses the switch the way a person does, does the same three actions in the test app with a real click and real
typing, requires the card, presses Keep, and requires the shelf to have one more skill - then turns the switch off and
requires that another round produces no card at all.

Measured on `458b8aa`, the first run that carried it, verbatim from the test's own output:

```
the page drew the switch 7777 ms after the window opened
the switch said, while off: Dastur can notice a task you repeat and offer to keep it as a skill. It watches only if
    you ask, and only on this PC.
the switch turned on 2 ms after the press
round 1 of the task done / round 2 / round 3
the card appeared 0 ms after the last round: Keep "Save note" as a skill? - You did this 3 times. As a skill it is
    2 steps, and it can check itself.
the skill added to the shelf: Save note
skills on disk that say they came from watching: 1
with the switch off, another round produced no card
```

The card was already there when the last round finished, because the idle flush ends the task rather than waiting for
the next one. The 7777 ms is WebView2 starting on the runner, not the switch.

The card is drawn from the app's own state, so a switch that says "watching" is a switch the app is watching behind,
and the suggestion is read back from the page rather than from a field the check set.

## The panel was blank for four commits, and the red run that hid it

`fc93736` moved the step-repair button's listener into the shelf's render, where neither the panel's body nor the
skill was in scope. The page threw on every draw. The shelf still looked right - cards, counts, the invitation - and
the panel beside it drew nothing at all, which reads as a layout choice rather than a fault.

It was caught by the Arabic block of the installer check, four commits later, as `the panel and the chosen card do not
name the same skill: 'notepad note|'` - the card's name and an empty panel title. The English window had the same hole
and no check that would have said so.

Fixed by moving the listener into `panel()`, where both are in scope. And the reason it took four commits is that a
page that throws says nothing, so the page now keeps its own errors (`window.__pageErrors`), the app reports them in its
selftest, and the installer check refuses a window whose page threw. The instrument is proved in the same report: an
error is dispatched on purpose and has to be caught (`pageErrorProbe`), because an empty list that would be empty
whatever happened proves nothing.

Main was red from `1d6eb17` (20:34) to `60f28f5` (20:49) on the panel-found check reading the wrong report, and stayed
red through `fc93736`, `e72a96e`, `58bc150` and `a1b5338` on the blank panel - four commits landed on a red main. The
rule from here is that a red run stops the next commit rather than joining a queue.

## A signal that meant two things

The evidence branch only moved when a run had something to publish, so "no change on the branch" meant both "still
running" and "finished and failed". That is not a habit anyone can hold a rule against: the signal itself was the fault.

Fixed in the publishing step: a run that finishes always moves its branch, and the branch carries its own conclusion -
`conclusion.txt` at the root, `conclusion` in `runs/<commit>/run.json`, and the word in the commit message. The
workflows pass the conclusion from the job that actually ran (`needs.<job>.result`, not the publishing job's own status,
which is always a success because it is the job that is running). So the read is an explicit query -
`git show origin/ci-installer-evidence:conclusion.txt` - and absence of a change means exactly one thing: the run is
still going.

One more way that signal lied, found tonight: two runs that finish close together publish at the same moment, and the
loser's `git push --force` is refused. The run then shows **red** although every check in it passed, and its numbers are
never published - which is exactly what happened to `1d29186` (the header measured against the end of its row) and to
`9546cca` (a docs-only commit): both runs' jobs succeeded, both publish steps failed, and both sets of evidence were
lost. The publishing job was given a `concurrency` group per evidence branch so one publisher per branch runs at a time
and the other waits instead of losing, and that was wrong in a way worth recording: GitHub cancels the **previously
pending** job in a concurrency group when a newer one queues, so the middle run of three lost its evidence entirely - the
run for `429d710` has no `runs/429d710/` on the branch at all, and its publish job says `cancelled`, not `failed`. The
group is gone. The publisher retries its push instead: each attempt starts again from whatever the branch holds now, puts
this run's files on top of it, and pushes. A red should mean a check failed, never that two green runs collided, and never
that a run was quietly dropped for being third in a queue.

And one more run was lost to a force push, which is the same fault wearing the other face. Every publish was a commit
with no parent - the script fetched the branch and checked its files out, which leaves the commit unborn - so every push
had to be forced, and a force push is never refused: it cannot tell "the branch has not moved" from "another run published
in the second since I fetched". `395ca9d`'s publish job ended **success** at 00:09:59 and its `runs/395ca9d/` was gone
from the branch minutes later, overwritten by a run that had fetched a moment too early. The commit now has the previous
run as its parent, so the push is an ordinary one: it lands, or it is refused and the script starts again on top of
whatever is there. Proved against a scratch repository with five publishes, two of them at the same moment: all five runs
are on the branch, five commits deep, and every installer is still where its run left it.

The publisher also did its git work in the directory it was handed, and with `KEEP_ROOT=1` - which is every `checks/**`
run - the last thing it does is put the previous root back. So after a checks run published, that directory no longer held
the installer the run had built: it held the last main one. The read-back then hashed the wrong file and went red with
`the hash file says 38efa4429ff9fd077e0f0363994592f5af3c1068f938a22033e9e0df59b0dc5d but the installer this run built is
752377c274b030449bd95a262a1eb83bdcacb343e5d452a1330506b8a2122f85`, which is a true sentence about the wrong pair of
files. Two reds on `checks/**` runs and none on main is what pointed at it. The publisher now works in a temporary
directory of its own and never writes to the caller's: three publishes against a scratch repository, two of them at the
same moment, left all three runs on the branch and every installer still where the run left it.

The race was only one way to lose evidence, so the publishing job now reads its own work back:
`scripts/check-published.sh` fetches the branch again and requires `runs/<commit>/run.json` to be on it and to name this
commit, and prints what the root says the newest run ended as. A publisher that failed quietly for any other reason is
the same outcome - a green run whose numbers do not exist - and it is caught the same way. Tried against both answers:
it passes for a published commit and fails, with the reason, for `1d29186`, whose evidence the race did lose.

The front door is checked the same way. Every stranger's first action is clicking the download link in the README, and
that link can break in ways nothing else notices: the artifact renamed, the branch moved, the file left over from a run
that produced nothing. `scripts/check-download.sh` follows the link, requires `200`, and compares the bytes with the
installer this run published. Followed by hand tonight: the link answers `200` with 71,779,231 bytes and sha256
`86a53ee1...`, the same hash as the file on the evidence branch. The script was tried on both answers - it passes on that
file and fails, saying which hash it got, when handed something that is not the installer.

The address a person is given is not the root. The root moves with every run, so a link to it is a link to whatever
the newest run left there: tonight the number quoted for the front door was the build from two commits earlier - true
when it was read, stale when it was sent - and the two hashes in the same message were a build's sha256 and a git **blob
id** (SHA-1), the second labelled as the first. A hash with the wrong algorithm under it is worse than no hash, because
the first `sha256sum` contradicts it and then neither number is trusted. A link handed to somebody now points at
`runs/<commit>/`, which is written once and never changes.

Beside every installer the workflow writes its sha256 and its size, in the form `sha256sum -c` reads, and
`INSTALLER.txt` says which commit built it, which run published it, and why the address can be trusted: only a run on
main or a tag may put a build at the root, a `checks/**` run publishes under its own commit and leaves the root alone, so
the root always holds a build of main while a pinned path holds one forever. Written by the workflow, never by hand, and
published in the same commit as the file it describes.

`scripts/check-published.sh` reads it back, and each of its facts fails on its own: the hash file missing, the hash in it
not the hash of the installer this run built, the bytes under `runs/<commit>/` not those bytes, or `INSTALLER.txt` not
naming this run and this installer. Proved by breaking each on a scratch repository the script publishes to
(`EVIDENCE_URL`), because this is the script's logic and not the workflow's:

| what was broken | what the check said |
| --- | --- |
| nothing | `the hash beside the installer is 3c2e53f0..., the file under runs/<commit>/ hashes to it, and INSTALLER.txt names this run and this installer` |
| the hash file deleted | `has no runs/<commit>/Dastur-Setup-0.1.0.exe.sha256, so the installer there has no hash to check` |
| the hash file given a different hash | `the hash file says 0000... but the installer this run built is 3c2e53f0...` |
| the bytes under `runs/<commit>/` swapped | `the installer under runs/<commit>/ is 98705f33..., not the 3c2e53f0... this run built` |
| `INSTALLER.txt` deleted | `has no runs/<commit>/INSTALLER.txt, so nothing there says what the installer is` |
| `INSTALLER.txt` naming another commit | `INSTALLER.txt does not mention 'abcdef12...'` |

The first break of that table was wrong, and it is the same mistake as tonight's: the row that was supposed to swap the
published bytes swapped nothing, because the script that built the fixture copied a fixed filename instead of the file it
was handed. The check passed, correctly, on unchanged bytes. Breaking the thing the row names - overwriting the published
file and committing it - made it fail for its own reason.

There was one more way to lose the numbers, and it happened after all of that: the installer run for `54a1c8e` finished
**successfully** with no `runs/54a1c8e` on its branch at all. A job that never ran looks exactly like a job that ran and
published, and the read-back cannot help because it lives inside that job. So the run's own conclusion now depends on it:
a last job, `published`, requires the evidence job to have ended `success`, and a run whose evidence job was skipped,
cancelled or timed out is red instead of green. Two of the four workflows have it - the two that publish on every push -
and the on-demand ones do not, because a run that deliberately skips its work should not be red for it.

What "no installer" means depends on what started the run. An ordinary push that failed to build one is already red, and
this check has nothing to add, so it says so and passes. A **tag or release** run that published no installer is the
precise failure it exists to catch - the page would hand a person whatever was there before - so it fails, naming that.
The script reads `GITHUB_REF` and `GITHUB_EVENT_NAME` for it, with `RELEASE=0|1` to override, and all four answers were
tried before it landed: ordinary push with nothing passes, tag with nothing fails, release event with nothing fails, tag
with the installer passes. The installer workflow runs on a **tag** now (`v*`): a tag on a repository whose front page offers a download should
build the thing the front page offers, and without it a tag builds nothing, the previous installer stays at the root, and
the link quietly hands a person last night's build under the new tag's name. Path filters do not apply to tag pushes, so a
tag always runs the whole job. That is what puts the release rule above on a path something actually takes.

## The probe was never chosen

The repair check writes a probe skill that looks for a control that is not there, runs it, and expects the panel to
mark the step that failed. On `d0b2fae` it failed with `the probe skill never showed as failed, so there was no failing
step to repair` - and the probe had failed; the check was reading `.card.sel`, whichever card happened to be chosen
before the probe existed. It had never run before: every earlier run died earlier in the script.

The check presses the probe's own card now, the way a person does, and then reads that card and the panel that follows
it. A check that reads "the chosen card" is a check about the window's memory, not about the thing it wrote.

That fix was not enough, and `dfc51a3` failed at the same sentence - because the shelf was still filtered. The check
before it types "zzz-not-here" into the search box to prove that a word matching nothing finds nothing, and never
cleared it: the grid had no cards on it at all, while the panel beside it showed the skill perfectly well. The box is
cleared now, the way a person clears it, and the clearing is waited for with a count of the cards that came back.

## The Windows Installer package, in progress

`installer/wix/Dastur.wxs` is a Windows Installer package that does what `installer/dastur.iss` does: a per-user install
into `%LOCALAPPDATA%\Programs\Dastur` with no administrator prompt, the app and its UI and the command line, a Start
Menu entry, an optional desktop shortcut, an optional start-with-Windows entry, an icon in Apps and Features, and the
wizard in the app's own cream and green.

Nothing about it is proved yet. Its first run failed in the build step, and the reason was the toolset: asking for the
newest UI extension pulled 7.x, which refuses to run without accepting a paid maintenance agreement. The tool and the
extension are pinned to 5.0.2 now, and the compiler's own output is published with the evidence, because a build that
fails on a runner whose log nobody can open is a build that fails for reasons nobody can act on.

The package has since been installed, launched, photographed and removed on the runner (`7a84ad8` and every run since),
so it works. It is still not the download: the one file a person gets is the Inno Setup installer, and the reasoning is
in "One obvious .exe".

One lesson learned twice, and worth writing down the second time: a step's console output is not part of the evidence.
The MSI job tees its compiler output into a published file for exactly this reason, and the step that first installed
from the single .exe did not - so its red run said "the step failed" and nothing else. Any step whose failure would need
explaining has to write what it did into a file that gets published, not into a console nobody can open.

## A condition that asked for the quotes

The repair check waited for the page to answer `clicked`, and compared the answer with `"clicked"`. `ExecuteScriptAsync`
returns its result JSON-encoded, so what arrived was `"clicked"` - with the quotes - and the condition could never
hold. It waited out its twenty seconds, clicked the card on every poll, and then went on to read a card whose run had
never started, because the run message was posted after that wait.

The same rule that was written down after the fifth check of the day: a condition asks for a plain token, never for a
quoted fragment. It cost four runs to apply it here.

The run of the probe is started by the engine now rather than by posting the page's own run message, because what this
check measures is what the panel offers for a failed step, not the message round trip.

## The Windows Installer package, proved

On `b318f7b` the package job is green: the MSI built, installed silently, the installed `Dastur.exe` started and drew a
window, and the uninstall left no folder, no Start Menu entry and no desktop icon behind. The wizard is the app's own -
cream, the green spine, the mark, "Dastur", "Keep what you repeat." - and the picture of it is on the evidence branch as
`artifacts_wix-evidence_wix-wizard.png`.

Two things about the toolset, both learned by running it:

- WiX 7 refuses to run without accepting a paid maintenance agreement, so the tool and its UI extension are pinned to
  5.0.2, the last that does not ask.
- The compiler resolves every path relative to where it is run, not to the `.wxs` file, so it is built from its own
  folder. The compiler's output is published with the evidence, which turned a blind red into a one-line answer.

Still missing before it replaces Inno: the single `.exe`. A Burn bundle in front of the MSI gives one obvious
double-click, the launch-at-the-end option and an uninstall that looks like the app.

## A click that was never down

The repair check pressed "Point at the control", the window got out of the way, the check clicked the field in the test
app - and no proposal ever appeared. The picker asks whether the left button is down every 40 ms, and `WinInput.Click`
sent the press and the release in one call: a press that lasts microseconds is not something a poll can see, and it is
not what a hand does either.

The click that is meant to be seen by the same code a person is seen by now stays down for a tenth of a second. A
zero-length press is still what replay sends, so no timing in the engine changed.

That was not the fault either. `repairPickStarted` came back false on the next run, which says the app never heard the
button at all: the listener for "Point at the control" was attached to the panel's buttons *before* the panel's body was
rewritten, so it was bound to the buttons that were about to be thrown away. The button on the screen had no listener.
That is the same fault as the blank panel, one layer down - the code was moved to where the names were in scope but not
to after the DOM was written.

Five runs, and the fault was in my own code each time; the checks were reporting it correctly.

## Pointing at a control by hand

Pointing at the control by hand - press "Point at the control", switch window, click the control - has been exercised on
the runner. The flow starts and the click is seen (`repairPickStarted` true, "the click was at 512,45"), and then the
read of the control at that point never comes back, so the proposal never appears and the step is never rewritten that
way.

That is a real gap and it is named as one: the check posts the message the page would post after a pick, so the half
that changes the file - the step being rewritten rather than annotated - is still proved end to end, and the half that
needs the read is recorded in the report on every run as `repairPickByClick`.

**It is closed.** The read comes back now, and what it was reading was the wrong thing: the window was put back on
screen the moment the click was seen, before the tree at that point was read, so the read found the app's own window
over the point - "Pane in msedgewebview2" where the test app's field should have been. The window now stays out of the
way until the read is done and comes back in a `finally`, so every way out of the flow leaves a window on screen. And
the check no longer posts the message a pick would post: it presses "Point at the control" with a real click, clicks the
field in the test app, and requires the app to offer the control it read and the step to be rewritten by pressing that
offer's own button. The report carries `pickStartedAfterMs`, `pickProposalAfterMs`, the sentence of the offer and
whether pressing it did the rewrite.

The offer itself was broken, and the read being fixed is what showed it: the block that offers the picked control had
been written into the shelf's render, where `skill` is not in scope, so every draw that had an offer to show threw
`ReferenceError: skill is not defined` and drew nothing. It never mattered while the read never came back, because there
was never an offer to draw. The block lives in the panel now, where the panel's body and the skill are both in scope -
the same place, and for the same reason, as the pick button itself. The check also fails the run if the page threw at
all while the offer was being made, so a page that throws cannot pass as a page that simply had nothing to say.

Next attempt at it should start from the read: `UiaObserver.ElementAt` at a point, on a runner, with a bound, and a
sentence when it does not come back.

That is what the read does now. It runs on a thread of its own in a single-threaded apartment - what a COM UI client is
built for, which the thread pool is not - and it records the stage it had reached: "making the reader", "asking for the
control at that point", "the control came back", or the exception it threw. The ten-second bound abandons the thread
instead of waiting for it. So the next run's `repairPickByClick` says where it stopped rather than only that it stopped,
and the guesswork goes out of the next fix.

**Proved on the installed build, on the run for ca9b9ed.** The check pressed "Point at the control" with a real click at
707,663; the flow started in **100 ms**; the read came back in a fraction of a second with `"Body" Edit in Dastur.TestTarget`
- the field in the test app that had just been clicked; the offer was on the screen **250 ms** later, reading `You picked
"Body" Edit in Dastur.TestTarget.` with **Use this** and **Leave it**; pressing **Use this** rewrote the step
(`Changed: step 1 now uses "Body" Edit in Dastur.TestTarget`), and the page threw nothing at all (`pickPageErrors: none`).
That is the whole path a person takes, from the button to the file, with no message written by the check in between.

And the check takes the path a person takes instead of only reporting on it: it presses "Point at the control" with a
real click on the button - a tenth of a second long, because the picker asks every 40 ms whether the button is down and
a zero-length press is exactly the one it cannot see - waits for the window to get out of the way, and clicks the field
in the test app. If the pick is still waiting for a click after that, the check puts the window back rather than letting
a minute of waiting break everything after it. What the read does is recorded, not required: a red would only repeat
what this section says. The facts are the stage it stopped in, and whether the press and the click were seen at all.

## The first fully green installer run

`7a84ad8` is the first run in a long chain where the whole installer job passed: the app built, installed in Arabic,
drew its shelf, taught a skill from a hand (2 steps, replayed verified), kept a hotkey working with the window closed,
ran a skill from the command line and showed that run on the shelf without being touched, refused a second run of the
same skill, said plainly that a missing program is missing, ended a run at its ceiling and recorded it, delivered a
failure from a schedule once, showed what each step found and what it used, rewrote a failed step to the control that
was picked, set a daily schedule and then a set of days (Windows' own task says MON, THU), ran that task, deleted the
skill and left nothing behind - and the Windows Installer package built, installed, launched and removed itself.

The watch card in Arabic and the shelf with the Monday/Thursday card are photographed by the checks that made them, and
the pictures are on the evidence branches.

The run for e9bc1ec then came back red on that set of days, and the fault was in the check: the schedule form is put
away by any redraw of the panel - a run finishing does it - so a Save clicked into a form that had just been taken off
the screen did nothing at all, silently. The index kept the daily schedule, and the check reported "the window cannot say
a set of days" about a window that can. The save script now says whether it found the form and clicked Save, the check
believes the page's own words instead of its own click, opens the form again if it went away, and the workflow names the
page's answer when neither attempt saved.

## The window speaks the machine's language before anybody chooses

A fresh install opened in English and stayed there until somebody found the switch in the corner. On an Arabic copy of
Windows that is the whole first impression wrong, and it is the one thing an Arabic-first program cannot do.

The window now takes the language in this order: what the command line asked for (which is how the checks photograph one
language on purpose), then what the person chose, which is remembered, then the language of the machine. The decision is
a single function in `ModelSettings.ResolveLanguage` with eight cases in the unit tests, and it is proved on the runner
too: the installer check starts the app with nothing asked for and the machine speaking Arabic, and fails unless the
window opens in `ar` and draws its shelf. An English runner cannot be an Arabic Windows, so the machine's language is a
setting for that check alone.

**Proved on the run for `edd4e0c`:** the check's own sentence is "with nothing asked for on an Arabic machine the window
opened in 'ar' and drew its shelf", and the picture it took (`selftest-fresh-arabic.png` on the evidence branch) is the
window a person would get on first launch - Arabic and right to left from the rail to the panel, with the shelf, the
watch row, the picture switch and the card in their places.

## One obvious .exe

**The one file a person downloads is `Dastur-Setup-0.1.0.exe` from `installer/dastur.iss`, the Inno Setup installer.**
It is built on the runner, installed with `/LANG=arabic`, launched, photographed and removed again on every run, and the
wizard a person answers is Arabic and right to left - the picture is on the evidence branch
(`setup-wizard.png`): "تثبيت Dastur 0.1.0", "أين يجب تثبيت Dastur؟", the app's own icon in the corner, and the folder it
is about to install into. That path is proved end to end and it does not depend on the WiX toolset.

The wizard itself now carries the app's own artwork - the cream panel, the green spine, the mark and the name, the same
picture the program draws - and the words the installer adds (the two task lines, their group headings and the launch
checkbox) are in Arabic as well as English. Inno's own Arabic covers the wizard's chrome, not the words this installer
adds, so those five were English inside an Arabic wizard until now. The Arabic is mine and it is in the review table in
DESIGN.md with the rest.

**That claim is not proved from the runner, and four attempts are why.** The check photographs the wizard's first page,
which is the destination page; the task lines are on the page after it, and getting there unattended did not work:

1. the wizard's window is not the process that was started - Inno unpacks itself and runs `Setup.tmp` as a child;
2. found by its title instead, the Next button carries no automation id - Inno draws its own wizard rather than a dialog
   template;
3. looked up by its words instead, the wizard exposes **no controls to the accessibility tree at all**, so there is no
   button to press and Enter goes to the console rather than to the wizard;
4. given the focus through the accessibility tree, the window answers "Target element cannot receive focus".

So what is proved is the wizard's chrome in Arabic and its photograph; what is written but unphotographed is the five
strings this installer adds. They are in the review table, and the person who settles it is Bilal: he installs the thing,
looks at that page once, and says whether the Arabic is right. A fifth attempt at driving that wizard from a script is
worth less than that one look.

### The icon was not the app's

Bilal looked at the wizard picture for a second and asked why the installer's icon was not Dastur's. It was not: the
`.ico` beside the program was a stock dark square with three bars on it, so the window, the taskbar, the tray, the Start
Menu shortcut, the desktop shortcut, the installer's title bar and the entry in Apps and Features all showed a picture
of some other program - while the app's own screenshots showed the green mark with the Arabic dal.

**Proved on the run for `cdb2794`:** the installer's own title bar carries the green mark with the white dal, at 16 px,
and the wizard around it is Arabic from the title to the buttons. The picture is `setup-wizard.png` on the evidence
branch. The MSI's wizard window, for the record, has no icon at all - Windows Installer draws that window itself - but
the entry in Apps and Features does, from the same file.

`scripts/make-icon.py` draws the icon now from the same numbers the page draws the mark from - the accent `#0E6A5B`, a
7-in-22 corner, the dal - at every size Windows asks for, with a larger letter at 16 and 24 pixels where a faithful
scale is a smudge. The same script draws the installer's own panel and corner image from that mark, so the wizard and
the icon cannot disagree. Everything that reads `dastur.ico` follows it: the program's own icon, the tray, both
shortcuts, the setup .exe's title bar and the MSI's Apps and Features entry.

### The Burn bundle that was built and then removed

A Burn bundle (`installer/bundle/`) was built around the MSI and got as far as a **53 239 378 byte** single .exe that
compiled with no warnings. It was removed, and the reason is worth keeping.

It added a second single-file installer and nothing a person needed. Two installers in one repository is the state where
"which one do I run" depends on who wrote the release notes. The one thing it would have added is the app's own wizard -
cream, the green spine, the mark, which the MSI carries - and that is a look, not a capability. The way to get that look
without a second installer is to give the Inno wizard the app's own artwork, which Inno supports directly
(`WizardImageFile`, `WizardSmallImageFile`). That is a change to the one installer rather than a second one.

Everything the bundle needed is written down here because it cost two hours and a run: the toolset's extension problem
is solved by a project file rather than the command line (`WixToolset.Bal.wixext` as a `PackageReference`, so restore
hands the compiler the extension by path), the schema this file was written against had moved on (the bootstrapper
application is a child of `<BootstrapperApplication>`, the standard bootstrapper needs a `Theme`, and `MsiPackage` has no
way to ask for the package's own interface), and the bootstrapper that shows the package's own wizard is
`WixInternalUIBootstrapperApplication`. If a bundle is ever wanted again - for a download that carries several packages
in a fixed order - that is the recipe.

The MSI itself is still built and still proved by its own job: it installs, launches the app, is photographed and is
removed. It is not the download; it is the package a company could deploy without anybody clicking. If one installer and
nothing else is wanted in this repository, that job is the next thing to go.

## A picture of every step

A run records what it did - the step, how long it took, the sentence saying why that click went where it went - and
none of that shows a person what was on the screen when it happened. The switch on the shelf ("Keep pictures") turns on
a capture of every step, off until someone asks: a capture costs a moment per step, and a run measured against a bar
should not pay for evidence nobody wanted. When it is on, the panel offers a **Picture** button on each step that has
one, and pressing it shows that step's picture above the steps.

What the installed check requires before any of that is called working, on the installed build from a setup run in
Arabic: the switch pressed in the window turns itself on, the same skill run again keeps a picture for each of its three
steps, the three pictures are not the same picture three times (their bytes are compared, because one image written
under three names would pass a count), the panel offers a Picture button, and pressing it puts an image on the screen
that is bigger than a placeholder. Its first run came back **red** with "asking for a picture of every step left 0 picture(s) for a 3-step run". The
switch had turned on in **3 ms**, so the setting was never the question: the check had asked for the second run by
writing a message *from* the app, which goes to the page, and the page does nothing with it - so no run was started and
the check waited forty seconds for a run nobody had asked for. It posts the page's own message now, waits for the run's
record to appear (a record is written when a run finishes), and requires that run to have ended **verified** with three
steps before it judges the pictures.

Then the run for 968c123 passed with the numbers: the switch turned on in **4 ms**, the settings file said
`"evidence": true`, the second run ended **verified** with **3 steps** and kept **3 pictures** (`step-00.png`,
`step-01.png`, `step-02.png`), the three were all different from each other
(`8651E0B7184B`, `7C93DC18D97A`, `8C6AF800ADFB`), the panel offered a **Picture** button on a step the moment it drew,
and pressing it put a **png** of **215 014 characters** on the screen in **5 ms**. On the installed build, from a setup
run in Arabic.

## Nothing may be wider than the view

The shelf picture showed two faults the layout audit called clean: the schedule on a card was cut off at the card's edge
("next 12/24/20…"), and the window had a scrollbar under the shelf at its own size. The audit measures words against
their own boxes, and a word inside something that scrolls answers to the scroll host - so nothing was out of place and
something was out of view.

Both fixed: a schedule wraps now instead of being held on one line, and the panel can give way. And the question the
audit could not ask is asked directly - `viewFits` compares the page and every card against the width they were given,
and the measurement is shown a card made too wide on purpose (`viewFitsProbe`) before it is trusted.

That first attempt at it was refused by its own probe: the run for 880704d came back **red** with "the 'nothing is wider
than the view' measurement did not catch a card made too wide on purpose ('missed'), so it proves nothing". The probe was
right. The measurement asked the page's own scroll width and each card's own scroll width, and neither grows when what
overflows is a child of a card sitting in the scrolling column - which is exactly the fault it was written for. It is one
measurement now, used twice: every element's right edge against the window's edge and against its parent's box, with
absolutely placed things left alone because they are put where they are put on purpose. The probe runs that same script,
so the two cannot drift apart again.

The green run for 39f1021 then showed the same probe answering **'missed'** in the second window - the one with a run
in flight - and nothing complained, because only the shelf's answer was checked. The probe had borrowed the page's own
state: it widened a card's schedule, and with a run in flight that card is not painted, so there was nothing to widen.
It puts its own 2000 px element into the page for the length of one script now and takes it away again, and the running
window's answer is checked as well as the shelf's. A probe that cannot fail for the right reason cannot pass either.

## Hearing about a newer version

A person who installed 0.1.0 and never hears about 0.2.0 is holding a program that quietly stopped being current. The
smallest honest piece of that is a file and a line: `latest.json` at the root of the repository says which version exists
and where a person gets it, the window asks for it once when it opens, and if the answer is newer than the build it is
running it says so above the views - the version, and one button that opens the download. No settings page, no nav item,
no tour.

The request carries nothing about the person: no name, no identifier, no version of its own, no counter. It is a plain
GET of a public file, the same request anyone could make from a browser. A failure - offline, slow, the file not there
yet - says nothing at all; a check that cannot answer is not an error the window should hand to someone. And a file that
is not a release, or a version that is the same or older, also says nothing: a typo in a file must not be able to make
the window claim an update exists.

What the installed check requires, on the installed build, in one run: the line appears and names the version, the
button hands over exactly the address the release file named, the same file rewritten to the version that is running
makes the line go away, a file that is not JSON leaves it away, and a newer version again brings it back - the last one
because the two silences must be the window answering, not a page that stopped drawing. The picture the run keeps is
there because a line of text under the title bar is a thing on a screen, and its size, its ink and its place are not
visible in the report's JSON.

The run for a2d6c93 came back **green** with all four answers, on the installed build: the window said it was running
**0.1.0** and the page agreed with the build; a release file naming **0.2.0** put the line on screen in **2 ms**, reading
"A newer Dastur is out: 0.2.0"; pressing the button handed the app exactly
`https://example.invalid/dastur-0.2.0-setup.exe`, the address in that file; the same file rewritten to **0.1.0** took the
line away in **112 ms**; a file that is not JSON left it away; and **9.9.9** brought it back, naming the version.

That run kept no picture, and the reason is worth writing down. The check photographed the line and called the file
`selftest-update-update.png`; the publishing step uploads `selftest-update.png`, and a missing file in an upload list is
not an error, so the picture the report claimed was never published. The Ask check has had the same fault since it was
written: it wrote `selftest-ask-ask.png` and nothing published that either - the `selftest-ask.png` in older evidence is
the Ask view's own picture from `--view ask`, not the view after an answer. Both are named for what publishes them now,
and the Ask one is added to the upload list.

The layout of the line, in both directions, was looked at before the next run: rendered from the page in a browser, not
from the installed app, English and Arabic, with the button at the far end of the sentence in each.

The run for 371e15f then kept the picture the report had been claiming, at `selftest-update.png` in the evidence: the
installed window with its title bar in frame and, under it, "A newer Dastur is out: 0.2.0" with the Download button at
the far end of the line. The same run also published `selftest-ask-answered.png`, which had never existed before.

The Arabic version of that line used to be only a picture of the page in a browser, because the update check ran on
the English leg of the installer job. It now runs a second time with `--lang ar` on the installed app, and requires four
things of it: the line names 0.2.0, it has a button, the sentence has no Latin letters in it (a sentence with Latin
letters is the English one, whatever language the window was asked for), and the line still comes and goes with the
release file - the same-version and broken-file silences, and the newer-again line, all in Arabic. The picture it takes
is published as `selftest-update-ar.png`, and a picture under 5000 bytes fails as "not a window".

Green on `2ecea7c`: the Arabic window said **صدر إصدار أحدث من دستور: 0.2.0** in **2 ms**, the button handed over the
address in the release file, the same version took the line away in **103 ms**, a broken file left it away, and 9.9.9
brought it back - all four answers in the Arabic window. The picture is 182,032 bytes and shows the installed window
with its title bar, the sentence at the right and **تنزيل** at the far end of it.

`dastur import <file> --list` reads an archive and writes nothing: the manifest it carries (how many skills, how many
runs, when and by what), each skill in it, and whether that skill is already in this library - the difference between
"this adds a skill" and "this replaces one". The engine could already inspect an archive; the command line had no way to
ask, so a person handed a file from somewhere else had to import it to find out what was in it. Its first run is in
flight, and the check around it reads the skill file's hash and the shelf's count on both sides of the look.

The check for that found something bigger first. The archive has always carried `library.json` - the hotkeys and the
timetables - and the import **never read it**: skills arrived on the new machine with every card on the shelf and nothing
to start it, no key and no time, and the file that had both was sitting inside the archive the whole way. A skill without
its key is a skill a person sets up again by hand. The import merges the index now: a key or a time this library already
uses stays where it is, and everything else comes back with the skill. Two engine tests hold it, one of them the case
where this machine has already given that chord to a different skill.

The keys follow the disk now too. The window has always followed its folder: a skill imported from an archive, or given a
key by `dastur hotkey` in a terminal, appears on the shelf while the program is running. The keys did not follow it - the
card showed **Ctrl Alt 6** and nothing was listening for it, so pressing it did nothing until the program was closed and
opened again. A key a person can see and cannot press is worse than no key at all. The refresh that already runs every
thirty seconds and on every change now compares the keys it registered with the keys on disk and re-registers when they
differ, so the listener follows the same folder the shelf does. `HotkeyOnDiskTests` writes a skill and a key into the
library while the window is open, waits for the card to show the key, presses it, and requires a run in the history.

A timetable is a task in Windows, not a line in the index. A library that came back out of an archive on a machine that
has never had it says **every day at 09:00** on the card while nothing there will ever run it, and that is the one thing a
person carrying their work cannot check for themselves. `dastur import` now looks: every skill with a timetable whose
task is not on this machine is named, with the line that puts it back -
`dastur schedule notepad-note "daily 09:00"`. The line is built from the sentence the card shows, which is a different
form from the one the command line reads, so `ScheduleSpec.FromProse` reads either and seven engine tests hold the round
trip. The installed check takes the task off the machine, imports, requires the import to notice and to print the line,
then runs **the line it printed** and requires the timetable the library had to be back and the task with it.

That last sentence was not true of the first version of the check: it ran a line of its own (`daily 09:00`) while the
import had advised `weekly mon,thu 09:00`, and the run passed while proving that a line nobody was told to type works.
It reads the advice out of the import's own output now, runs exactly that, and requires the library's timetable to be
unchanged by running it - the third time tonight a check passed while proving something next to the thing it claimed.

`--list` says what will not come with it: the archive's own index is read as well, so a skill whose timetable is in the
file but has no task on this machine is named before anything is written, not after. The look is still only a look -
seven engine tests cover the archive, one of them that the index it reports is the one the archive carries.

A history record says where a step's picture was written, and that path is absolute. After a library comes back out of an
archive - or after the runs folder is tidied - the record still names a picture that is gone, and the panel offered the
button anyway because it asked whether the record had a path rather than whether the file was there. It asks the file
now, and `UiBridgeTests` proves both answers: no file, no button; file written, button offered. A button that opens
nothing is worse than no button.

## The panel in the window's own language

A fresh install on an Arabic Windows opened in Arabic and then showed a card named **notepad note**, with
**open notepad**, **type into "Text Editor" in notepad** and **ProcessRunning("notepad")** under it. The strings table
was entirely Arabic; the sentences were the engine's, and the engine's sentences are English, which is right for a log
and wrong for a card a person reads. A translated window around English steps is not an Arabic window.

The step and the assertion are now sent to the window as fields - the kind, the program, the control's own name, the
keys - and the window says them in the language it is in: "اكتب في «Text Editor» في notepad", "النافذة «Untitled -
Notepad» على الشاشة". The engine's English sentence is still on the card, small, under the sentence a person reads:
that is what the run log says and what a bug report should quote. A control's own name is passed through as it was
found, because on an Arabic Windows that name is Arabic and it is the one word here that must not be translated.

What is measured, and how it was shown to be able to fail: the app asks the page for one token about the lines it has
drawn - `ok:<steps>+<assertions>`, `bad:<count>:<the first line that is wrong>`, or `none` - where a line counts as
wrong if it has no Arabic letter in it or still carries an English step verb. Run against the page as it was before this
change, in Arabic, the token was **bad:6:open notepad**; in the installed app now it is **ok:3+2** - three steps and two
assertions, every one of them in Arabic. In an English window the same token is **bad:6**, which is why it is only read
where the window is Arabic: it is not a check that can pass by saying nothing. The installer job requires `^ok:` on the
Arabic window it already photographs.

Still English in an Arabic window, and not touched here: the "why it went there" reasons ("the Save button is at
1146,88, exactly where the skill put it") and the "learned on this screen" notes. Those are the targeting policy's own
prose, and they need the same treatment the steps just had.

One more thing went red on the way, and it was mine: renaming the Ask check's picture from `selftest-ask-ask.png` to
`selftest-ask-answered.png` broke the "ask in the window" job, which was looking for `selftest-ask-model-ask.png` by the
old name. The fix is the next commit on top - the file that job looks for is named after what it now publishes - and the
lesson is the one this file keeps recording: a file renamed in one place is a claim broken in another.

And the run for 6317256 came back **red**, with the new check doing exactly its job: "a step or assertion line in the
Arabic window is not in Arabic: **bad:5:open notepad**", on the installed app, while the same page in a browser read
`ok:4+2`. The cause was one line of plumbing: the app writes its state with `JsonSerializer`, the anonymous objects in
it are camelCase by hand, and a record's own properties are PascalCase - so a step's shape arrived in the page as
`{Kind, Program, ...}`, the page read `shape.kind`, found nothing, and fell back to the engine's English sentence. The
preview could not catch it, because the preview's shapes are hand-written camelCase in the page itself. The state is
serialized with the camelCase policy now, and that is the case for measuring the installed app rather than the page: the
browser agreed with the code, and the app did not.

## The first card, on a machine that speaks Arabic

The sample a fresh install writes is built for the Notepad that machine has - its editor is a Document with automation
id 15 on Windows 11, an Edit with no id on the classic one - and the card was named **notepad note** on every machine,
typing **Note for 2026-12-23** into the window. On an Arabic Windows that is an English program behind an Arabic menu
bar: the first thing a person reads is in the wrong language, and it is the first thing they press.

The sample's name and the note it types now follow the machine's language, by the same rule the window already uses to
decide which language to open in: **مذكرة في المفكرة**, typing **ملاحظة بتاريخ {{today}}**. The id does not change with
the language - a skill is the same skill whichever language the window it was written in is - and everything that looks
the sample up does it by id, which is why a lookup that used to search for the words "notepad note" now searches for the
id: on an Arabic machine it would have found nothing and reported a sample that was written as one that was not.

What is measured: a fresh library on a machine that speaks Arabic, in the installed app, has to write a sample named
**مذكرة في المفكرة** whose typing step is Arabic, and the check reads both out of the file the app wrote. It is a read of
the file rather than of the pixels, and the picture of that window is kept beside it. The run for a0a68d4 came back **green** with it, on the installed app: a fresh library on a machine that speaks Arabic
wrote **مذكرة في المفكرة**, typing **ملاحظة بتاريخ {{today}}**, and the picture of that window is in the evidence at
`selftest-arabic-first.png` - the card named in Arabic, its three steps in Arabic ("افتح notepad", "انتظر حتى يُفتح
notepad", "اكتب في «Text Editor» في notepad") and both assertions in Arabic, with the engine's own English line kept
small under each step.

## The last English under a step

Two lines under each step were still English in the Arabic window: the note ("changes something", "repaired by the
healer") and the line saying what the step found ("Text Editor" Document in notepad at 112,155 752x437). Neither was a
missing translation - the Arabic for both was already in the table, unused - because the app sent the *sentence* and the
page printed it, and the engine glued "in" and "at" into the found line itself.

Both are the table's now. The app sends a token (`changes`, `repaired`) and the four parts of what it found (name, type,
program, geometry); the page says them with the words it already had, including the `في <program>` template the step
headings use. The position and size are numbers in an LTR span, so nothing in that line is an English word any more. The
step's own line stays exactly as it was, LTR, because it is the string a person pastes into a report.

There is a measurement now instead of an eye: `panelEnglish` reads the rendered step lines - not the table - and answers
`ok:<n>` or `bad:<n>:<first>` by looking for the six glue words that used to be English (`in`, `at`, `found`, `used`,
`changes`, `repaired`). A Latin word inside a literal, which is the control's name, its type and the program, is not a
glue word and does not count. Its first run is in flight.

One English sentence is left in that panel and it is on the list for Bilal rather than invented here: a step that looked
and found nothing says "no control matched", and there is no Arabic for it yet.

## Why it went there, in the window's language

The panel's last English prose in an Arabic window was the explanation under each decision: "Document "Text Editor" #15
in notepad was found by its automation id, so it is the same control even though the screen is not the recorded one".
The rule, the confidence and the sentence were all English, in the one section a person opens when a run did something
they did not expect.

The policy now carries the same explanation as fields beside the sentence: which rule spoke, the control's own name,
where it was found, the size of the screen, and - for a screen that was worked out before - the model's words, the date
and the consultant. The window says it in its own language: "«Save» عند 1146,88 على 1920x1080، تماماً حيث وضعتها
المهارة". The model's words are quoted rather than translated, because they are what the model said.

What is covered: the four rules that explain an ordinary run - the control where the skill left it, the window that
moved while the control did not, the control found by its automation id or by name and type, and a screen worked out
before. What is not: the rule that asks a model, and the stop when no model is configured. Those still fall back to the
English sentence, and a run recorded before these fields existed falls back to it too, which is why the page keeps both.

How it is held: the policy tests that already prove each rule now also read the fields it produces (four of them, on the
same runs), and the page's own sentences are checked by eye in both languages. It is not measured on the installed app
in an Arabic window, because the Arabic window in that check has no run history - the card has never been run, so there
is no decision to explain. That is a gap in the measurement, not in the feature, and it is written here rather than left
to be assumed.

## A history that stays quick, and one bad line that cannot empty the window

Two quiet faults in the same file. The first: a skill's history is a line per run, appended and never pruned, and the
window reads **every run of every skill** each time it redraws. A skill on a schedule every ten minutes writes a hundred
and forty runs a day, and each of those runs carries its steps, its decisions and its healing - so the program gets slower
every day somebody uses it, and eventually the file is not worth reading at all. The second: a run cut off mid-write -
the machine lost power, the disk filled - leaves half a line, and half a line used to throw while reading, which took the
whole history with it. Every card, the panel and the Activity view are drawn from that history, so one bad byte was an
empty program.

Now: a line that does not parse is skipped and counted, not thrown, and the rest of the history comes back. A skill's
history is kept to its newest **500** runs, rewritten only once the file has grown past 600 so an ordinary append is still
one line, and the pictures of a dropped run go with it. Only folders directly under the runs folder are ever removed, and
a run id that could point anywhere else is refused rather than trusted - it deletes files, so it does not take an id's
word for it. The number of skipped lines is printed by `dastur history`, so a short list does not read as a complete one.

Shown to fail before it was trusted: with the old read put back for one run, the new test fails with the real exception -
`JsonException: Expected end of string, but instead reached end of data` - and the pruning test reports **651** runs where
the bound is **500**. On the installed app, the Activity view is now photographed with a half-written record left in the
library, and that capture has to draw a card anyway; the run for **1e89542** did exactly that - "a history file with half
a record in it was left in the library, and the window has to draw anyway", followed by the Activity view drawing and
being photographed.

And the run for fabfb45 came back **red**, on a check that had nothing to do with what it changed: "the step pictures are
not different from each other, so they are one picture written three times: **4F0AD1E055FC,4F0AD1E055FC,C085A953B579**".
Two of the three step pictures were identical. The app was right: the first step launches Notepad and the second waits for
it to appear, and whether the first picture catches the window before or after it paints is a race - on every earlier run
the three differed, on this one two of them did not. The check asked for more than its own claim: what it is for is the
other fault, one image written under three names, and that shows up as **all three** being identical. It refuses that
now, and says how many distinct pictures it saw - **3 distinct** on the next run, which is the number it should be.

## A save that cannot leave half a skill

Every file the app wrote - a skill, the index of hotkeys and schedules - was written with `File.WriteAllText`, which
empties the file first and then writes it. Between those two moments the file is empty, and a machine that loses power, a
disk that fills or a process killed from the task manager in that moment leaves an empty or half-written file where the
person's skill was. The index was worse than empty: an index that could not be read was read as nothing, the next write
put the empty one in its place, and every hotkey and every time a person had set was gone with nothing said.

Now a write goes through a temporary file beside the real one, is flushed to the disk, and is renamed over it - so the file
is the old one or the new one, never half of either - and the index keeps the version it replaces as `library.json.bak`.
An index that cannot be read falls back to that backup and says so, and the unreadable file is kept as `library.json.bad`
rather than destroyed, because it is the only copy of what the person set.

What is measured: four tests. Two of them were shown failing against the old code first - with the old read put back, the
backup test and the keep-the-unreadable-file test both fail. The other two are about the write path itself: a normal save
leaves no temporary file behind, and a write that cannot finish leaves the old file exactly as it was. The crash itself
cannot be simulated in a unit test, so that claim rests on the mechanism - a rename either happened or did not - and on
the installed check that saves a library many times and then requires no `*.writing` file to be left in it - which the
run for **1e89542** reported as "the library has been saved many times and has no temporary file left in it".

## The window's work does not grow with the history

Capping what is kept made the files bounded; it did not make the window's reading cheap. Every redraw parsed every run
of every skill twice - once for each card's last run, once for the Activity list - and then threw away all but three and
fifty of them. With ten skills at the cap that is five thousand records parsed on every click, to show thirteen.

The window now asks for what it shows: the last three runs of a skill, and the newest fifty across all of them, parsed
from the end of each file. A line count gives the total, so a number can be said without reading the records. The count is
of records written rather than of records readable - a damaged line was still written - and that is said in the code.

Measured in tests, not on the runner: a 400-line history with a damaged line in the middle still answers "the last three
runs" with the right three, and 180 runs across three skills answer "the newest ten" with the ten newest, in order. The
installed app is not timed against a large history here, and this paragraph does not claim it is.

## The rest of the files, and a skill that cannot be read

The atomic write was given to skills and to the index first, because those hold what a person would have to redo by hand.
Four other files were still written the old way: the settings a person types their model into, the window's own place on
the screen, a suggestion waiting for an answer, and - the one that matters - the recording of a lesson while it is being
taught. All four go through the same write now. The installed check that requires no `*.writing` file to be left in a
library that has been saved many times covers several of them, because they are written into the same folder.

And a file in the library that cannot be read as a skill was dropped from the shelf in silence. The shelf still draws
everything else - that part was already true - but the file is named now, and `dastur list` prints "N file(s) in the
library could not be read as a skill: ...", because a skill that vanishes without a word reads as the app having lost it,
and the folder is where the person would go to look. Measured by a test that puts a half-written file and a file that is
not a skill beside a real one: the shelf holds the real one, and both others are named.

What that is worth is now reported rather than assumed: the window's own data build (`stateMs`) is in every capture report,
and the installer job measures the same window with one run behind it and with **20,000**, requiring the second to be no
more than five times the first (or 250 ms, whichever is larger - the runner's speed is not the thing being measured). The
20,000 are written straight into a history file rather than run, because the point is the reading.

The run for **0792930** measured **29 ms** with one run behind it and **73 ms** with twenty thousand, and the next run,
**f02fc01**, measured **29 ms** and **75 ms** with the check in place. That run also reported
the wrong number in its own log - it said 5000 while writing 20,000 - which is the kind of thing this file exists to catch:
the count is a variable now, used by the loop and by every message, so a number in the log cannot say something the run did
not do. The ratio was three when that pair was measured; it is five now, because three times twenty-nine milliseconds is a
bar that fails on a slow morning rather than a bar that catches the fault.

## One run at a time for the whole screen, not just for one skill

The lease that stops a skill running twice is per skill. Two *different* skills could run at once, and that is the worse
fault: one typing into Notepad and one clicking Save in another window are both driving one keyboard and one focus.
Whichever window is in front gets the keystrokes, both runs can end saying "verified", and neither did what its record says
it did. A scheduled skill firing while the person runs another one is enough to do it, which is exactly when nobody is
watching.

There is a second lease now, on the library rather than on a skill, and it writes down which skill holds it. A run that
cannot have the screen stands aside and names the one that is going - "holding the screen" is already running, so this one
did not start - reusing the sentence the per-skill refusal already used, because the words were already right. A run is
never refused on a name the guard does not have: if the record is missing or unreadable the run goes ahead, which is the
same rule the per-skill lease follows.

Held by five tests: a second skill stands aside and says whose run it is; the screen is free again and the record gone when
the run ends; a record left by a run that died three days ago blocks nothing; a record that cannot be read names nobody;
and another library is another screen. On the installed app, the background check now starts a second, *different* skill
while one is running and requires the refusal to name it and to leave no record of its own. Before this it would have gone
ahead and typed over the first run. The run for **f02fc01** reported it in the app's own words: "waiting behind the screen
(manual): \"holding the screen\" is already running, so this one did not start".

## What an uninstall must not take

The installer's uninstaller deletes the program's own folder and nothing else, and the installer script says so in a
comment: the library and the history are the person's own work. That comment had never been checked. A skill is something
they taught by doing it once - there is no second copy - and an uninstall that took the folder would be the worst thing this
program could do.

The installed check now takes the list of every file under the person's folder before the uninstall, runs the uninstaller
silently, and requires every one of those files to still be there afterwards. It refuses to run at all if the folder holds
nothing, because a comparison of nothing with nothing proves nothing. The run for **faaed1f** reported it in the app's own words: "the person's own work is untouched by the uninstall: all
**9** file(s) under C:\Users\runneradmin\AppData\Local\Dastur\skills are still there". And then it installs the thing again, over the work that was left behind, and requires the shelf to show a card and the
person's skill file to be **byte for byte** what it was - a reinstall that quietly rewrote the skill, or a first launch
that decided the shelf was empty and wrote a new sample over it, would pass the file comparison above and still lose what
they had. The run for **303f108** reported it: "after a reinstall the shelf showed **1** card(s) and the person's skill file is
byte for byte what it was".

## When something goes wrong that nobody caught

A desktop program that throws on its own thread does one of two things: it takes the window with it, or it keeps going as
if nothing happened. Either way the person has nothing to show anyone afterwards, and "it stopped" is the whole bug report.
The window's thread and every other thread are both hooked now, and a fault goes into **dastur.log** in the library - the
time, what was being done, the exception, its stack and what caused it. The window keeps running after a fault on its own
thread, so a person can save their work and say what they were doing.

Writing the log never throws: a program that dies while reporting a fault is worse than the fault. And the file does not
grow forever - past a quarter of a megabyte it becomes `dastur.log.old` and a new one starts, which is thousands of entries
and still small enough to attach to a message.

Measured: three tests (the entry is written with its time and stack; a log that cannot be written says so and does not
throw; the file rotates), and on the installed app a fault is thrown on the window's thread on purpose. The run for
**eb532e4** reported it: "a fault thrown on the window's thread was written to ...\crash-skills\dastur.log and the window
drew anyway", and the log itself is kept in the evidence - the time, the sentence, the exception and the frame it came
from.

## Carrying the skills to another machine

A skill is taught by doing the task once, and until now the only copy of it was a folder under the person's own profile
that they had to be told about. `dastur export <file>` writes every skill, the index and the history into one archive;
`dastur import <file>` puts it back. The archive goes through a temporary file and a rename like everything else, a skill
that is already in the library is left alone unless `--overwrite` is given, and one unreadable entry in an archive costs
that entry rather than the archive.

Measured: five tests, including that a round trip gives back the skill file byte for byte and that an import does not
replace what is already there. The first run for it was **red** - `dastur: unknown command "export"` - because the two
commands were written and the dispatch table never got them; the tests called the library directly and could not have
caught it, and the usage text named a command that did not exist. The dispatch is wired now. On the installed app the check exports the library, wipes it, imports it back, requires the
same file by hash, and then runs the skill that came back - a green there means a person can move their work to another
machine and it still does what it did. That run is green (`e277db7`): `export said: wrote 1 skill(s) and 11 run(s) into
dastur-skills.zip`, `import said: added 1 skill(s), left 0 that were already there`, and `exported, wiped and imported:
the same skill file came back and ran - VERIFIED in 316 ms`, on the installed app.

The gap that let that happen is closed rather than the one instance of it. `CliSurfaceTests` runs the built
`dastur.exe` the way a person does, and holds the help and the dispatch to each other: every command the help names is
run - with the argument that makes it explain itself, against an empty library in a temporary directory - and the check
fails if it answers "unknown command". Every option the help names has to be one the program reads. A command the
dispatch offers and the help never mentions fails too, because nobody can find it. And an option the program does not
read is now refused by name instead of ignored: `--overwite` used to import over nothing and report that it had.

Fixed (`c185aca`'s finding, in the run after it): the help now names `--allow-coordinates` where a person looks for
it, on `dastur run`, with the sentence that says it is the way through for a program with no accessibility tree and that
it can touch the wrong control, so it is never on unless asked for. Six other options the program read and the help never
named are named too - `--max-steps`, `--no-save`, `--slot-url`, `--after`, `--heal-url`, `--help`. And one option went
the other way: `--schedule` was accepted by every command and **read by none**, so `dastur run x --schedule "daily 09:00"`
scheduled nothing, said nothing and exited 0 - the same silent no-op `--overwite` was, in the direction nobody looked. It
is refused by name now, because `dastur schedule` is the real one.

Two checks hold the surface both ways now. `EveryOptionTheProgramReadsIsInTheHelp` reads every `--option` literal out of
the CLI source and requires each to be named in the help or to be in one short list of options the program passes to
itself (`--trigger`, which says in the history what started a run, and `--write-heal`, which writes a healed skill back),
so a new option has no third place to hide. `EveryOptionTheProgramAcceptsIsOneItReads` takes the allow-list the refusal
is written from, removes the help text and the list itself from the search, and fails for any accepted option that no
line of code reads - which is `--schedule` exactly. Both have floors: fewer than 20 options read out of the source, or
fewer than 10 out of the allow-list, fails as a broken check rather than a clean one.

That set of checks has a direction, and the direction is the whole of what it can prove. It holds the help and the
dispatch to each other in the direction "what the help says must work", and it catches the reverse only for commands: a
command the dispatch offers and the help never mentions fails, because nobody can find it. It does **not** catch the same
thing for an option. `--allow-coordinates` is read by `dastur run` and named in no help line, so the one escape hatch for
a program that shows Windows nothing about its controls cannot be found by a person reading `--help` - and the checks are
green on it. That is a class, not one bug: every surface where one side can be richer than the other needs the comparison
run both ways, and the option side was only ever run one way. Found by reading the path a person walks (teach by hand,
have a step refused, look for the way out) rather than by running the suite.

Four tests, each with its own floor so a broken check cannot pass as a clean one: the help must name at least 15
commands and 10 options before the comparison counts for anything, and the dispatch table must yield at least 15 names
or the check says it is the check that is broken. `record` is left out of the run because it waits for a keypress; its
place in the table is still held by the help test. Green on the runner (`e277db7`): the help named 19 commands and all
18 that can run answered without "unknown command", the 22 options the help names were all accepted, the dispatch table
and the help named the same set, and `dastur import --overwite` was refused with `unknown option "--overwite"` and exit
code 2.


## The way out of a step that cannot find its control

A control Windows can describe is found by name. One it cannot describe stops the run, and until today the only way
through was `--allow-coordinates` on the command line - a place a person at a window does not look, and one the help did
not name either. Both halves are fixed.

The help names it now, on `dastur run`, with the sentence that says what it is for and that it can touch the wrong
control, so it is never on unless asked for. Six other options the program read and the help never named are named too
(`--max-steps`, `--no-save`, `--slot-url`, `--after`, `--heal-url`, `--help`). And one went the other way: `--schedule`
was accepted by every command and **read by none**, so `dastur run x --schedule "daily 09:00"` scheduled nothing, said
nothing and exited 0 - the same silent no-op `--overwite` was, in the direction nothing looked. It is refused by name
now, because `dastur schedule` is the real one. Two checks hold the surface both ways, with floors: every option in the
source is named or in the one list of options the program passes to itself, and every option in the allow-list is read
by code with the help and the list itself taken out of the search. Green on the runner (`94442e3`).

In the window it is offered where the problem appears: on the step that stopped, beside «أشِر إلى العنصر», a button that
runs the skill again and lets that step use the place it was recorded at. The whole skill runs again, because a run
cannot be resumed halfway.

What its check proves, and what it does not: the step **ran by position rather than refusing**. Whether the click landed
in the right control is the skill's own assertions' claim, and they run in the same pass - the line says which of the two
it is. On `2ae688b`, in an Arabic window, the facts were: the first run stopped at step 3; the panel marked that step
failed and offered **one** button reading «شغّلها بموضعها»; the note under it was the window's Arabic, not the engine's
sentence; the second run **verified**; and the position it fell back to was `164,207 752x437`, read off the control on
screen and reported as such.

Four faults were found on the way, each by the previous run's evidence rather than by guessing, and all four were in the
check or in a path the check exposed:

- the fixture had no recorded position to fall back to - the sample the installer seeds is written by the seeder, not
  compiled from a recording, and positions come from a hand. It reads the control's bounds off the screen now and says
  where they came from, and uses a rectangle of its own only if the screen cannot be read, saying so.
- the fallback was wired only to the policy *stopping*, so a control that never turned up - the commonest way a step
  fails, and the case a person presses the button for - got the same refusal with the button sitting under it. The
  fallback is offered after the search has had the step's own time.
- typing at a position did not work at all: a control the policy knows only as a place has no live element behind it, so
  focus refused it and the run died with `no live element`. Typing now clicks where it was recorded and then types, which
  is what a person does. A real control that refuses focus is still a failure.
- the check read the wrong panel. The panel draws whichever skill is selected, the shelf had the other card selected, so
  the failed step, the note and the button were all read from the wrong skill - and the check called that a window with
  no way through. It presses the card first, the way a person does.

The note under such a step is a token now, not the engine's sentence: the compiler writes `noteCode: "no-identity"` beside
the sentence it always wrote, the window says the code in the language it is in, and a skill recorded before this still
reads as it did - a reader with no code falls back to the sentence, and the table knows that sentence too. The recording
bar's refusal carries a code the same way (`nothing-recorded`). Proved twice: a unit test that a recording of a control
with no id, name or class compiles to a step carrying the code, and the position check reading the note off an Arabic
screen and failing if it is English.

## What the window asked its strings table for

The tables were the same shape when I looked, and every literal `t().something` in the page was in both - so a static
comparison finds nothing, and would go on finding nothing while the interesting case went unnoticed. The interesting case
is the computed lookup: `t()[skill.status]`, `t()[h.status]`, `t()[s.note]`, `t()[message.reasonCode]`. Each falls back
to the raw token, so a status, a note code or a rule name the table never learned is an English word in an Arabic window
- or `undefined` on a card, which has no fallback at all - and nothing anywhere says so.

So the page records every key it asks for while it draws, keeps the ones the table did not have, and answers one token:
`ok:<asked>` or `bad:` naming what is missing and in which direction. Both live windows in the installer job require it,
with a floor of 40 strings, because a screen that asked for almost nothing would pass an empty audit.

What it found on main (`2ebe819`): **63** strings asked for in each live window and every one of them present, in both
languages; 57 to 58 on the quieter screens. Nothing missing, so nothing to add. That is the answer to report, and it is
worth nothing unless the audit can fail, so:

- the audit asks its table for one string no table has, on every run, and the job refuses a clean reading if that probe
  is not caught - the same shape as the layout and error probes, which is the only way an instrument that finds nothing is
  worth anything;
- and it was broken on purpose twice. Removing the Arabic `stop` from the Arabic table only, on `checks/strings-ar-only`,
  failed with `the English window asked its strings table for something it does not have, or for almost nothing: 'bad:in
  English only: stop'` - the direction main asked for, named. Removing `teachAnother` from both tables, on
  `checks/strings-asked`, went red earlier than the audit: the shelf's invitation tile lost its words and the check on
  that tile caught it first, with `the shelf with one skill on it does not invite the next one: '+ Show me a task once and
  it becomes a skill you can run, hotkey or schedule. / button'`. So the "asked for and not in the table" direction is
  proved by the probe on every run rather than by a branch, and that is said here rather than left to look proved.

Both directions of the comparison fail, and neither repair is to stop asking: a key in one table and not the other, or a
key asked for and not in either, is fixed by adding it to the table.

## Input into the window is not part of the lesson

The hook that records a lesson sits on the whole screen: `WH_KEYBOARD_LL` and `WH_MOUSE_LL` see every key and every
click, and until now nothing asked which window the input went to. A person teaches a skill by typing its name into the
recording bar and pressing Stop there, and both of those are in Dastur's own window - so the lesson ended with a step
that types the skill's own name into whatever is in front, and a click on the bar's own button. Every skill taught with
the mouse or the keyboard carried it. The proof never noticed because it set the name field from inside the page instead
of typing into it.

That is what the break on `checks/selfwindow` shows, with the guard taken out: the taught skill had four steps where the
task has two, the last of them `type into Edit "Name this skill" #teachName .name in msedgewebview2`, and replaying that
skill failed - the recorded skill types its own name into the window instead of doing the work.

`bb976b4` fixes it at the hook: an event whose foreground window belongs to this process is not recorded. A hook that
cannot tell lets the input through, because recording a keystroke that was not part of the task is a smaller fault than
swallowing a keystroke that was.

The proof now does what a person does, so the fault cannot come back unnoticed: it types a word into the name field with
real keystrokes, requires that word to have arrived in the field first - a check that could not type cannot pass by
silence - and then requires the word to be nowhere in the taught skill. On `bb976b4` the word arrived, `barTypingInSteps`
was false, the skill had its two steps, and replay verified. What that does not prove is that a click on another
window's control lands in the right control; that claim belongs to the replay's own assertions, not to this one.

## The root says which tree it is about

The evidence branch's root was one word: `passed`, `failed`, or `unknown`. It means "the newest run on this branch",
whichever branch that was - and every run publishes here, including the ones that break the program on purpose. So a
`checks/**` run publishing after a green main run left `failed` at the root while main was green, and I read it that way
myself before finding main's own record. A plausible wrong answer at the top of the evidence branch is worse than no
answer: the branch exists so that somebody who was not here can trust it.

`conclusion.txt` at the root now names the commit and the branch the word belongs to - `passed @ bb976b4 (main)`,
`failed @ 34755f2 (checks/selfwindow)` - and `check-published` refuses a root that does not, and refuses a root naming a
commit the branch no longer holds, because that root points at nothing.

Both directions were run against a scratch repository with the real scripts and a real remote, and then on the runner:
`checks/root-bare` put the bare word back and the job went red with the sentence in the table above.

## A red on main that was not the commit's fault

`7f193bd` went red on main. The Arabic panel check's window did not finish its run inside 240 seconds, and the whole
record of that was one sentence, so nothing in the run could say whether the page had loaded, a step was still waiting
for a control, or a dialog was in front of the window. The failure could not be told apart from a slow machine. It has
happened once, on a commit that changed only shell scripts and a document.

The give-up record now says what it was waiting for, what view the window was in, what the run and the page had
reported, and what window was in front, and it photographs the screen it gave up on. The budget can be shortened from the
command line so the job gives the window one second on purpose and requires that record, the picture and the foreground
title on every run: a give-up path that only runs on the day something hangs is a path nothing has ever looked at, and
this one proved that by being unreadable on its first outing.

What that does not do is explain the hang. If it happens again the record will name the thing instead of leaving a
sentence that reads like a slow machine, and that is the honest state of it.

## The states that had no sentence

Bilal's rule from 25 Dec: Arabic strings ship without his reading them first, so a fallback to English is a defect
rather than a pending review. That moves the whole weight onto the mechanical checks, and it exposed the shape of the
gap: the audit proves the strings the page asked for, and it cannot see a state that nothing drives. A string can sit in
both tables, be perfectly translated, and never be asked for - the person still gets English, and every count in the
evidence is clean.

Five states had that shape. Each one is now driven in an Arabic window by a check that reads the sentence the screen
actually leaves, and each check asserts four things: something new was said (a state that says nothing is the other half
of the same fault, and it is invisible to a check that only reads what is there), the line carries no English, the line is
the sentence the window's own table holds - read from the window, never typed into the check - and the state itself
happened, so the answer cannot be about something else.

| state | what it used to say | what the check asserts, in the words of the assertion |
| --- | --- | --- |
| a lesson that recorded nothing | `لم تُحفظ: skill has no steps; skill has no assertions, so a run could not tell success from a blank screen` | that the line differs from what was on screen before the stop, that it carries no run of three Latin letters, that it contains the sentence the window's own table holds for `nothing-recorded`, and that the shelf has the same cards after as before |
| a step that cannot find its control | a note the panel only had to have an Arabic letter in, which a line carrying both languages passed | that the note on the failed step contains the table's `no-identity` sentence, that the button contains the table's `runByPosition` words, that neither carries a run of three Latin letters, and that the table's sentence was readable at all - a check that could not read it cannot say the screen matches it |
| a run ended by its ceiling | `it stopped responding after under a second, before it finished its first step, so the run was ended` | that the record carries the `ceiling` token, that the card's line differs from what was on it before the run, that it carries no run of three Latin letters, and that it contains the table's `ceiling` sentence |
| a folder that is not there | English in every language, on the one screen a person meets when their own work is missing | that both lines are there, that neither carries a run of three Latin letters, and that each contains the sentence the window's own table holds (`goneTitle`, `goneSub`); the address is still checked against the path the window was given |
| a save that cannot be written | `The process cannot access the file because it is being used by another process` | that the check had a file to hold open (or it proved nothing), that the line differs from before, that it carries no run of three Latin letters, and that it contains the table's `save-failed` sentence |

The first attempt at the first one went red on main, and it was right about a different mechanism than the one I had
assumed: a lesson that records nothing does not reach the compiler's throw, it compiles to a skill with no steps, so the
token was on a path that never runs. The check said so in one line, naming every English word left in the sentence. That
is the standard these are held to - it failed for the reason it names, and the reason was mine.

One break proved less than its name claims, and it is worth saying rather than leaving the row to look stronger than it
is: `checks/position-english-note` sent the step's English note instead of the token, and the note vanished altogether
(the seeded step carries no sentence of its own), so the check failed at "there is no note in the window's language"
rather than at "the note is not the sentence the table holds". The assertion that the screen says the table's sentence
is proved separately, by `checks/position-hardcoded-note`, which puts an Arabic sentence written in the page where the
table's sentence belongs - and that one failed exactly where it should: the line was Arabic, it had no English in it,
and only the "is this the table's sentence" assertion could tell the difference.

## The sweep that said 28 and meant 2

The five states were found one at a time, by driving them. The same fault can be seen from the other end - a key in the
tables that nothing asks for - so there is a check for that too, and its first version reported **28** dead keys. Twenty
six of those were its own blindness: the page asks for most sentences through `L.key`, the table picked by language, and
the first pass only knew `t().key`. It was caught by reading the list rather than the count, which is the third time in
one day that a check was more likely to be wrong than the program.

It now answers three questions, because they are three different faults:

- **Can anything reach this key?** A property access by that name anywhere in the page, a literal, or a token the
  program can produce. The two keys it found are gone: `featureAsk` was a duplicate of `ask` that was never wired, and
  `settings` outlived the view it belonged to when the rail stopped offering what is not built. Neither was a wording
  question, so neither belonged in a table - and a translated sentence nobody can reach is not harmless, it is a
  sentence somebody will later believe is on screen.
- **Does the page ask for a sentence no table holds?** Answered strictly, by name only, because the broad set includes
  every property the page touches. This is the direction that reaches a person: they see the raw token.
- **Does the program send a code no table knows?** The note codes, reason codes and tokens the app hands the page. The
  page shows the raw token for an unknown one.

It reads 156 keys, has a floor of 140 so a table that lost its keys cannot pass trivially, prints how many it read and
how many it found in each direction, and fails naming the keys rather than only counting them.

Its first home was the build workflow, which only runs on main and on pull requests - so the break branch that adds a
dead key never ran it and came back green. A check that only runs on main cannot be broken on a checks/** branch, which
means nobody has watched it fail and nobody knows what it means. The two source checks have a workflow of their own now,
on every push to every branch, and they publish what they said to `ci-strings-evidence` so a break's sentence can be
read by anyone. That workflow's own first run then went red on main, not because of a check: the publishing step had no
write permission and the push was refused. Fixed in the commit after it, and written down here because a red on main is
worth an explanation even when the explanation is a missing line in a workflow.

## The tray is where a person meets Dastur when they are not looking

Three notifications were English in every language: the notice that Dastur is still running, the timetable that could
not be put back, and the run that failed while nobody was watching. The last one is the worst of them, because it
carried the engine's English reason inside it.

A notification in English on an Arabic machine is worse than an English panel, because the panel at least has Arabic
around it saying whose program this is. So they come from one place now, in both languages, following the missed-run
sentence that has been bilingual since its Arabic was approved. The Arabic failure sentence names the skill, says when it
ran, and points at the window where the reason is, instead of putting an English paragraph inside an Arabic line; the
English one keeps the reason.

The proof writes a failure the way a scheduled run would, asks the window what it would tell the person, and reads the
words: something said, the skill named, no English left in it on an Arabic window, and said only once. The skill it
writes is named in Arabic on purpose - a Latin skill name is the person's own words, so anything else Latin left in the
line is ours, and the check can tell the difference because it put the Arabic one there itself.

The break for it took two attempts and the first one is worth recording: it did not compile, so the run went red at the
build step rather than at the check. **Red for the wrong reason is worth nothing as a proof** - the second version forces
the English sentence in the Arabic path and fails at the assertion that names the English, which is what the row above
quotes.

## The reason under a red verdict, said by the window

The line a person reads when a step cannot find its control was an English paragraph built in two places: the policy
said why the control was expected there, and the engine appended the wait and the closest match, with the target's own
names embedded in it. An Arabic window printed the lot, under a red verdict in Arabic - which is the clearest statement
of the fault this whole line of work is about.

It is the first failure kind, and the shape for the rest. The record carries the failure as data: a code and the fields
the sentence needs. The window says it - our numbers formatted by the page, the target's words kept exactly as they came
and marked with `<bdi dir="ltr">` so an English control name inside an Arabic sentence does not drag the line around it,
and a number that is a number. The English sentence is still built for the log and for every record written before this
existed.

There are two codes, because they are two situations: nothing on the screen looked like the control, or something nearly
did and did not reach the bar. The first attempt was one sentence with a hole where the nearest control would go -
`أقرب ما وُجد  بدرجة  والمطلوب 60` - and a gap in a sentence reads as a broken program rather than as a failure explained.

What the proof asserts, in the words of the assertions: the failure recorded as one of those two kinds, a reason present
at all, the target's words marked as their own direction, no English outside them, the numbers formatted by the window,
no two spaces together where a value should be, and the words on the screen identical to the sentence the window's own
table renders from the record. That last one is the strongest: a sentence written anywhere but the table cannot pass as
the table's.

### Two ways a red proves nothing

Both happened while building this one kind, and both are worth a line each rather than a shrug.

- **A break that does not compile is red for the wrong reason.** The first attempt at one of these breaks left two
  variables with the same name, so the run went red at the build step. It proves nothing about the check, and it was
  re-pushed rather than counted.
- **A check that fails to parse what it reads is red for its own fault.** This one read a JSON boolean as a string, so a
  correctly marked sentence looked unmarked, and main went red for the check rather than the program. The next version
  of the same check then stripped the `<bdi>` elements and looked for English in what was left, which still held
  `class="num ltr"` - three Latin letters in an attribute nobody reads. Both were the check's fault, both were said out
  loud, and both were fixed before the kind was called done.

### What the template audit does not cover

The audit that generalises the hole - every sentence built from a record, rendered with a value in every place - reads
**two** templates today, one per failure kind, and its floor is two. It does not read the templates that take words
rather than a record (a step's own phrasing, a decision's reason, the phrases that are joined into a sentence), because
feeding those a made-up word reports faults that are not there: the first version did exactly that, twice. So a hole in
one of those would still be found only by a check that drives that sentence, which is why every failure kind gets one.

## How a proof is written

Every kind gets the same three things - a proof that drives it in an Arabic window, a break that makes the proof go red,
and the row in the table below - and the two rules come before the template, because both of them cost a red on main
tonight.

### A leg asserts its precondition first

Four times in one night a check was green or red for a reason that had nothing to do with what it was named for:

- a unit test that passed with the fix taken out, because the fixture never produced the failure it was named for;
- the same test's second version, where the step took the policy's Stop path, which never sets a reason at all;
- a skill that "waited for a window that never came" and verified, because the window it waited for did exist;
- a leg that reported a value check's failure as a presence check's, because both wrote their skill under the same id and
  it read the earlier run's record.

So it is a rule now, not a repair: **before a leg reads a word of a sentence, it asserts that the failure it names
actually happened.** The window leg asserts the program is running and the run did fail; the program leg asserts the
program really is absent; the ceiling leg asserts the record carries the token; the save leg asserts it had a file to
hold open; the refusal leg asserts the window said something new; the position leg asserts the first run failed before it
reads the note and the reason under it.

The rule is not a check - nothing fails a run for breaking it - and that is the honest limit of it. What makes it stick
is that every leg now has the assertion written out in the same words, so the next one has something to copy rather than
something to remember.

### A leg leaves the machine as it found it, and the suite has to prove it by running twice

Two of tonight's reds were the same class, not two accidents: a check and the app touching one resource. One check polled
a history file while the app was appending to it and died on a sharing violation. Another started the app while an
instance an earlier leg had left behind still held the WebView2 profile directory, so the window loaded no page at all and
the leg reported it as a run that never finished.

Both are the suite failing to leave the machine as it found it, and both passed once before they failed. So the rule is:
**every leg closes what it opened, and the suite is green only when it runs twice in a row on the same machine.** One pass
is not proof that a leg is clean, because a leg that leaves something behind passes the first time and fails the next
thing that needs what it left.

It is a check now, not a standard. The eight legs that start the app run a second time at the end of the same step, after
everything else and with nothing cleaned up between the passes, and each is asked the same question: did it produce the
same failure, and does the sentence it left carry our words only from the table. A leg that works once and not twice is
named by that pass. It is green (`21ecd99`), so the suite has run its app legs twice on one machine and got the same
answer both times.

The restructure - the background proofs joined inside one pass, and the whole pass called twice - is still to do, and it is
tidiness now rather than a risk: the property that matters, that a leg leaves the machine as it found it, is checked.

One thing that came out of this and changed the app rather than the suite: a single WebView2 profile directory belongs to
one process at a time, so a leftover instance made the next window load no page at all. Under any self-test switch each
process now gets its own directory, and a person's window keeps the shared one - which is the path their sign-ins live in,
so a leg launches the app plainly twice and asserts the second launch still finds what the first one left.

### Every leg writes its skill under an id nobody has run before

The value check and the presence check shared the id `assert-check`, and the second leg read the first leg's record: it
was already in the history, so the leg took the newest record for that id without waiting for a run of its own. It
reported one kind's failure as another's, and its break proved nothing for the same reason. Both are fixed by an id per
run, and it is a rule now rather than a fix, because the next person to copy a leg will copy the id too.

### The ten kinds, each with a proof and a break


A kind is not done when the sentence renders. It is done when a run drives the failure in an Arabic window, reads the
line the window leaves, and a break makes that same run go red at the assertion the break is named for. The rows below
are the ten that exist: the four ways a step fails, and all six assertion kinds the program has. There is no assertion
kind left carrying the engine's sentence - the last of them went with the ninth.

| kind | code | what the proof drives | what the break does, and where it must go red |
| --- | --- | --- | --- |
| a control that is not on the screen | `control-not-visible`, `control-not-matched` | a step looking for a control nothing on the screen resembles | `checks/reason-no-bdi` (quoted sentence) puts the target's own words into the Arabic sentence unmarked - red at "the target's own words in the reason are not marked as their own direction" |
| a window that never came | `window-not-present` | a skill waiting for a window that is open nowhere | `checks/windowfail-english` (quoted sentence) sends the failure back to the engine's English sentence - red at the assertion that the record carries a code the window has a sentence for |
| a program that is not running | `program-not-running` | a skill naming a program that is not installed | `checks/programnotrunning-english` (quoted sentence) does the same - red at the same assertion |
| a check that did not find its words | `assertion-text` | the sample skill with a check for a text the editor will not hold, so the field really does hold something else | `checks/text-english` (quoted sentence) puts an English word in the Arabic sentence - red at "carries English that is not the target's words": `... فلم تجده (text)، والذي فيه ...` |
| a check about a program | `assertion-process` | the sample skill with a check that asks whether `no-such-program-for-the-check` is running - one value, nothing to see | `checks/process-assert-english` (quoted sentence) puts an English word in the Arabic sentence - red at "carries English that is not the target's words": `... يعمل (process)، ...` |
| a check about a file | `assertion-file` | the sample skill with a check for a file in the runner's temp folder that is not there - one value, nothing to see | `checks/file-assert-english` (quoted sentence) puts an English word in the Arabic sentence - red at the same assertion |
| a check that found no window | `assertion-window` | the sample skill with a check for a window named `a window that is not open` - the kind with no place at all, since a window check names a title and nothing else | `checks/window-assert-english` (quoted sentence) puts an English word in the Arabic sentence - red at the same assertion: `... فلم تكن مفتوحة (window)، ...` |
| a check that found nothing | `assertion-present` | the sample skill with one more check that asks for an `Edit` named `no-such-control-for-the-check` in notepad, which is not on the screen - the one kind with a place and no values | `checks/present-nocode` (quoted sentence) records that failure without its code - red at "the failure was not recorded as a check that found nothing (''): 'Edit \"no-such-control-for-the-check\" in notepad is not present'"` |
| a check that failed | `assertion-value` | the sample skill, seeded by the check itself, with one more check added that wants a value the field will not hold | `checks/assertion-english` (quoted sentence) puts an English word in the Arabic sentence - red at "carries English that is not the target's words": `... وكانت تتوقّع  (expected)`. `checks/assertion-nocode` records the failure without its code - red at "the failure was not recorded as a check that failed (''): 'value is ... expected ...'". `checks/assertion-ourword` marks our own word for the kind of control as the target's - red at "the reason marks 'document' as the target's own words, and it is not one of them (the record has: Text Editor, 15, notepad, a value the field will not hold)" |

The sentences these runs left, in the words the windows said them:

- a control that is not on the screen: `notepad على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته 5000 مللي ثانية، ولم يكن على الشاشة ما يشبهه.`
- a window that never came: `لم تظهر نافذة PING خلال 2000 مللي ثانية. تأكّد أن البرنامج مفتوح، وأن المهارة تسمّي النافذة التي تستعملها`
- a program that is not running: `البرنامج no-such-program-for-the-check لا يعمل، فلم تظهر نافذته. افتحه، أو تأكّد أن المهارة تسمّي البرنامج الذي تستعمله`
- a check that failed: `تحقّقت المهارة من مستند Text Editor #15 في notepad، فوجدت ملاحظة بتاريخ 2026-12-26، وكانت تتوقّع a value the field will not hold`
- a check that found nothing: `بحثت المهارة عن حقل no-such-control-for-the-check في notepad فلم تجده على الشاشة`
- a check that did not find its words: `في مستند Text Editor #15 في notepad بحثت المهارة عن a text the field will not contain فلم تجده، والذي فيه ملاحظة بتاريخ 2026-12-26`
- a check that found no window: `بحثت المهارة عن نافذة باسم a window that is not open فلم تكن مفتوحة، والنوافذ على الشاشة Untitled - Notepad, دستور, تثبيت - Dastur 0.1.0, ...`
- a check about a program: `تحقّقت المهارة من أن no-such-program-for-the-check يعمل، فوجدته لا يعمل`
- a check about a file: `تحقّقت المهارة من وجود C:\Users\runneradmin\AppData\Local\Temp\no-such-file-for-the-check.txt، فلم تجده`

The fourth kind is the only one where both halves of the sentence are the target's own words, and it is the first where
the record had to carry them: `wanted` and `saw` are fields on the record, the page formats them, and the engine's own
sentence is left to the log. Six assertion kinds are converted, one at a time, and the shape proved itself in the order
that would show the most: the one with two values, then the one with none, then the one whose two values are the skill's
own, then the one with no place at all, then the two that ask about something outside the screen - a program and a file -
where the leg asserts the record carries no "saw" at all, because there is nothing to see. The fifth kind also says what its own failure is not: a check that asks whether a control is
there has no values, and the leg asserts that the record carries none - a record with values would mean the leg had read
some other failure's sentence.

### The first decision kind, and what it cost to drive it

A decision line is our words with the target's inside them: the rule that decided, how sure it was, and a sentence naming
the control, the place and the screen. The sentence for a control found exactly where the skill recorded it now has a run
behind it (`1bacc52`):

`1 · الموضع · 99% «Text Editor» عند 34,77 على 1024x768، تماماً حيث وضعتها المهارة`

"الموضع" is the rule's name from the table, the control's name and the screen are marked as the target's, and the
position is a number the page formatted.

Getting there took three attempts, and each was the fixture's fault, caught by the leg's own precondition: it recorded a
place from a minimised window and then opened a second Notepad somewhere else; then from a window still settling; then it
read the place twice, kept it only when the two reads agreed, and recorded the Notepad it measured - with no launch step,
so the run found the control in the window the check had looked at. The report now carries both numbers, the recorded
place and the place the run found, because "the window moved" with no numbers is a red leg nobody can act on.

### The second decision kind: a control found by its id

The second way a skill finds a control is by an automation id, which is the control's own and survives the window moving.
Its sentence, from the run that drove it (`77cea80`):

`1 · الوصف · 95% وُجد «15» بمعرّف الأتمتة، فهو العنصر نفسه وإن لم تكن الشاشة هي المسجَّلة`

Here the record holds the id, the place it was recorded and the place the run found, and none of them is a place the
sentence says out loud: what the sentence says is that the id matched and the screen did not, which is the whole reason
this rule exists.

The leg took two reds, and both were the leg reading something other than the sentence the page draws: the first marked
nothing at all, the second marked every value the record held whether or not the page put it in the line. The rule it
settled on is about the line: nothing of ours outside the marks, and nothing inside them that the record does not hold.
That rule is written into the legs for the kinds after this one, so a new kind cannot borrow the record's fields for its
sentence and pass.

### The third decision kind: a control found by its name and type

When a skill carries no automation id and was recorded on a screen that is not this one, neither the place nor the id can
answer, and name and type is what is left. The run that drove it (`490c6a9`):

`1 · الوصف · 85% وُجد «Text Editor» بالاسم والنوع على 1024x768`

The rule's name comes from the table, the control and the screen are the target's own and are marked, and the certainty is
the rule's own 85% - lower than the id's 95%, because a name is good evidence and an id is nearly certain.

Two things went wrong on the way, and both are worth keeping. The first was the fixture: it recorded a screen of zero by
zero so the position rule could not answer, and the sentence would then have said the control was found on `0x0`, a screen
that does not exist. It records a real screen that is not this one instead, which is the situation the rule is for. The
second was worse and the suite caught it on main: the by-name mode and the by-id mode were written as one expression, so
the by-id fixture lost its id and the run that had been found by its id stopped at the model. The by-id leg failed and said
which rule had decided instead, which is the whole argument for having the leg.

### The fourth decision kind: a control no longer where it was recorded

The window moves after the skill is recorded, and the skill carries no anchor inside its window, so the place it holds
cannot be trusted while the screen it was recorded on has not changed. The control has to be found again, and the run that
drove it (`764f06f`) drew:

`1 · الموضع · 90% «Text Editor» على 1024x768 حيث سجّلتها المهارة، وإن كانت النافذة قد تحرّكت`

The skill recorded the control at 86,129 and the run found it at 126,159 - the fixture moved the window by 40,30 - and the
sentence says the control is on the same screen where the skill recorded it while the window has moved. Its certainty is
90%: below an exact place, above a bare name.

Two things this kind needed that the others did not. The window is moved through the pattern the window itself offers, and
the fixture reports whether the move happened, because a check that silently moved nothing would go on to assert about a
window that never moved. And the leg asserts that the run found the control somewhere other than the recorded place: that
difference is what the kind means, so a run that found it exactly where the skill put it is a different kind and a red.

### The fifth decision kind: the window moved and the control did not move inside it

The surest of the answers that need working out, because it does not depend on anything being named: the window moved, and
the control is still the same distance inside it. The run that drove it (`c414d3a`):

`1 · الموضع · 97% «Text Editor» عند 8,51 داخل نافذتها، على 1024x768: تحرّكت النافذة ولم يتحرّك العنصر`

The place in that sentence is the place inside the window, not on the screen, which is why the record carries it separately
from the recorded place: 8,51 inside the window is the same control wherever the window has gone.

The clause "داخل نافذتها" is also the thing that separates this kind from the one before it, and the leg asserts it for that
reason rather than because the words are pretty.

### The words a line carries, and the break that proved the legs could not see them

The break for the fourth kind pointed the page's `screen-moved` case at the `window-moved` words: the decision was still
screen-moved, the line was still Arabic, its marks were still the target's, and it said the window had moved and the control
had not. The installer leg passed it. The strings sweep failed it, because pointing a case at another key leaves the right
key reachable by nothing:

`nothing in the program asks for or produces whyScreenMoved - a sentence nobody can see is a sentence somebody will believe is on screen`

That is the sweep doing its job, and it is also the legs failing to do theirs: every check in a leg asked about the shape of
the line, and none asked whether it was this kind's sentence. One reader now answers that for all five kinds, and each leg
calls it with its own clause and the clauses of the others. The same break re-pushed against it (`ba08cdd`) fails in the leg
that drove it:

`the decision line for 'screen-moved' does not carry its own words ('حيث سجّلتها المهارة'): '1 · الموضع · 90% «Text Editor» عند 112,155 داخل نافذتها، على 1024x768: تحرّكت النافذة ولم يتحرّك العنصر'`

### The sixth decision kind: the window is right and the control is not there

The only kind of these that acts on low confidence: the step's window is on screen and the control it wants is not there at
all, so the policy says to look again rather than to give up, and the run ends failed only after that wait. The line it drew
(`0f6ea83`):

`1 · النافذة · 60% النافذة «Untitled - Notepad» على الشاشة، فالنافذة صحيحة والعنصر لم يظهر بعد`

"The window "Untitled - Notepad" is on screen, so the window is right and the control has not appeared yet." That is a
different thing to tell a person than "nothing on the screen looked like it", which is what the same failed run would have
said without the window rule.

It cost three reds, all on the check side, and the first two are the same mistake in different clothes. The fixture found the
window's title in the automation tree while the engine asks the visible-window list, so the check and the run were asking
different questions. The leg then asked its own report for the run's reason code, which the check had never written, so the
assertion failed on a missing field rather than on anything the app did. The third was the second pass: a leg whose run ends
failed is identified by its reason code, and this kind is identified by its why-kind, and those are two different words - the
entry now carries both.

The fix for the first is worth keeping: the resolver offers the title of a program's first visible window, read from the list
the engine reads, so a check cannot ask a different question about the same fact.

### The seventh decision kind: a screen the app has worked out before

The last kind, and the only one where the app is not looking at the screen at all: it has met this exact situation before, so
the answer is remembered rather than searched for. The step's own target is not on the screen in this check, so the only way
the run could find the control was the learned entry. The line it drew (`3cefadd`):

`1 · الشكل · 88% عُرفت هذه الشاشة من قبل: «the field the note goes in» (تعلّمها في 2026-12-26 من «qwen2.5vl:3b»)`

"This screen has been worked out before: the field the note goes in (learned on 2026-12-26 from qwen2.5vl:3b)." The certainty
is the learned entry's own 88%, capped at 90% by the rule: an answer that was worked out once is good, and it is not as good
as having seen the control.

It went green on its first run, which is worth saying plainly because the six before it did not. The difference was that the
key was computed the way the engine computes it - the same find, the same window list, the same screen - instead of being
written down by hand or read from somewhere else. That was the lesson the previous kinds paid for, applied before the run
rather than after it.

### The decision layer, complete

Seven kinds, and every one of them now has a sentence in the window's language, a check that drives it on the Windows runner,
a break whose red has been read, and a line in this file. Four of them are about geometry, two about how a control is
recognised, and one about remembering. What that means for a person: when a run does something they did not expect, the window
can say which of the seven reasons it was, in Arabic, with the target's own names marked inside the sentence rather than
translated.

### The wait, said out loud

The decision layer's only visible consequence, until now, was a run that sat still. When the window is right and the control has
not appeared, the engine looks again for the step's timeout, and for those seconds the window said only "قيد التشغيل" with the
skill's name - the same thing it says for a run that is about to finish. A person watching had no way to tell "working" from
"waiting", and the program knew the difference the whole time.

The engine now reports the wait, and the window says what it is waiting for, with the window's own name marked inside the
sentence (`94c8d59`):

`قيد التشغيل where it was recorded 043208 · النافذة «Untitled - Notepad» على الشاشة، ننتظر العنصر أن يظهر`

The skill's name stays as it was; the waiting sentence is cleared the moment a step reports, because a sentence that outlives its
wait is worse than no sentence at all.

It cost two reds, and the second is the same mistake this project keeps making in a new place: the leg judged the whole running
box, which also carries the skill's name, so an English skill name read as words of ours outside the marks. The rules now apply to
the waiting sentence itself. The first red was simpler: the check never waited, because it gave the step no window title and the
policy went straight to the model.

### What a failed step offers, and what it costs

A step that stopped a run offers a person two things, and until now it offered them as two bare buttons: "اختر له" (pick the
control for it) and "شغّلها بموضعها" (run it by position). The second clicks where the skill recorded the control even though the
screen has changed, so it can touch something else entirely - the one place in the app where an unexplained button can cost a
person real damage. It now says so, under both buttons, in one sentence (`bc3ff08`):

`«اختر له» تجعل المهارة تتعلّم العنصر الذي تشير إليه. «شغّلها بموضعها» تنقر حيث سجّلتها المهارة ولو تغيّرت الشاشة، فقد تصيب غير العنصر.`

"Pick for it" teaches the skill the control you point at. "Run it by position" clicks where the skill recorded it even if the
screen has changed, so it may touch something else.

It took four reds, and every one was a check asking a different question than the app answers - the pattern this file keeps
recording. The sentence was right on its first run and the run was red anyway: the check read the record as empty because it had
asked the page to run a skill whose card was not drawn yet; then, once the card was waited for, because the check never gave the
step a window name, so the run failed for a different reason than the one whose buttons it was reading. The leg now asserts the
situation before it reads a word, and the fixtures wait for the card and say plainly when no record was written.

### The order of the shelf

The shelf was whatever order the folder gave it, so the skill a person uses every morning could sit behind three they tried once and
abandoned. It is now ordered by when each skill last ran, with the ones that have never run after those that have, and names sorted
in the window's own language inside each group - an Arabic shelf reads in Arabic order. The check that proves it writes six skills,
three with known run times and three that never ran, with names deliberately out of alphabetical order, and reads the cards the window
drew (`37bb446`):

`alpha save, middle paste, zeta note, bravo keep, charlie open, delta send`

Which is: the most recent first, then the next, then the oldest of the three that ran, then the three that never did, in name order.
The order comes from the newest history record rather than from anything in the skill file, so the check seeds history as well as
skills, and deletes both afterwards - a check that leaves its own skills in the person's library is a check that changes the thing it
measures.

### A hotkey is a shared resource, and a red that lied about why

Two runs went red on the hotkey leg with "no hotkey was registered", and the app was telling the truth both times: another Dastur was
running, and only one instance can register a chord. From outside, a leftover process and a broken hotkey are the same failure, which is
why the first message sent me looking in the app for a bug that was not there.

The app already knew the reason and already said it on the skill's own row - "another Dastur holds the hotkeys". What was missing was
the check carrying that reason out with it, so the red named it. With that in place the fix was the suite's own rule, applied at the
boundary: before it presses a key, it closes what earlier legs left running, says how many and which, and fails loudly if one will not
end (`a0e0d0d`).

The run that proved it closed one process before the key leg and one before the second pass. That number is the finding, not the fix:
some leg still leaves an instance behind every time, and the next thing to find is which one, because a suite that cleans up after
itself is better than a suite that cleans up after its neighbours.

### A leg waits for its own window

The hotkey reds traced back to a check of mine: the shelf check wrote its report and returned without quitting, so its window stayed open
holding the hotkeys for the rest of the pass, and the next leg's instance was not primary. Two lines of proof made that findable - the app's
own reason travelling with the red ("another Dastur holds the hotkeys"), and the cleanup naming the leg it was cleaning up before.

The rule that came out of it is the one this file has been circling all night, in its sharpest form: a leg waits for its own window to go
before it ends. Quitting is not instant, so a fixture that writes its report and quits is still running for a moment afterwards, and the leg
that follows it sees "another Dastur holds the hotkeys" - which is true and useless. Every leg in the second pass now waits for zero
instances, and the shelf leg waits for its own, and the plain-launch leg closes the instance it started itself because the app hands a second
launch to the first.

The proof is now quiet in the way that matters: no "closing N Dastur" line at all, and every count zero (`8d7a4b0`).

### A skill that has never run

The panel of a just-taught skill said "لم تُشغَّل بعد" and then three empty sections: no verdict, no decisions, no reason. A person meets
that panel first, right after teaching, and three empty sections read as a run that said nothing.

It now says what it will do, using the counts the app already keeps (`798b5fd`):

`عند تشغيلها ستنفّذ خطوتين ثم تتحقّق من تحقّقاً واحداً.`

The Arabic here needed its own forms. The shelf's badge says "خطوتان" because it is a count on its own; after "ستنفّذ" the sentence wants
the accusative, and "ستنفّذ خطوتان" is what a table of nominatives produces and reads wrong to anyone who speaks Arabic. Two situations,
two sets of words - the same lesson as the decision sentences, in a place where the mistake is invisible to anyone who does not speak the
language.

### A sentence that had never been on a screen

The second way a step fails is that something on the screen nearly matched and did not reach the bar. Its sentence has
existed since the first kind was written, and it had never appeared: the matcher scored the best candidate, found it short
of the bar, and threw it away with the failure, so the engine's "there was something close" code was unreachable and every
near miss was reported as "nothing on the screen looked like it".

The leg found it, and only because it asserts its precondition: the fixture verified when it was supposed to fail, and
chasing that led to the matcher rather than to the check. The best candidate now comes back with the failure - still not a
match, since `Element` stays null unless the status is `Unique`, so nothing can be clicked on the strength of a near miss -
and a unit test pins both halves.

The sentence, from the run that drove it (`0f2d3ad`):

`notepad على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته 6000 مللي ثانية. أقرب ما وُجد مستند Text Editor #15 في notepad، ولم يبلغ من التشابه إلا 45 من 60 لازمة.`

"مستند" and "في" are the table's words for the kind of control and the program, and only "Text Editor", "15" and
"notepad" are the target's, marked as theirs. Before this the nearest control was an English description - "Document
"Text Editor" #15 .Edit in notepad" - marked as if it were the target's words.

The fixture is the sample's own control with a name the real one contains ("Text" inside "Text Editor") and no automation
id: with the id it matched outright, and with a name that is not a substring it scored nothing at all.

### A list of the target's names is a list, not a sentence

The sentence about a window that is not open named the open windows as one comma-joined string, and the page marked that
whole string as a single left-to-right stretch - so an Arabic window title inside it (دستور, تثبيت) was pushed the wrong
way by the marking that was meant to protect it. The record carries the titles as a list now (`sawList`), the page marks
each title on its own, and the leg fails when one mark holds a list.

That change went red on main first, and the fault was the check's: the leg still allowed a mark only if it equalled the
record's *joined* "saw", so every correct mark was rejected. The proof reports the list too, and the allowed set is built
from it. The line it rejected was the shape the fix was for: `<bdi>Untitled - Notepad</bdi>، دستور، تثبيت - Dastur 0.1.0`.

### A push to main cancels a break run's publish

Both publish into the same evidence branch, so a break pushed a minute before a main push ends with a failed installer
run and no evidence to read - which looks exactly like a break that proved nothing. Read a break's evidence before pushing
main again, or re-run it afterwards. One break in this set had to be re-run for that reason.

### Our words and theirs, in the same phrase

The first version of that sentence read `تحقّقت المهارة من Document "Text Editor" #15 .Edit in notepad` - and two of
those words were ours. "Document" is our name for a kind of control and "in" is our connective; only "Text Editor" and
"notepad" came from the target. That is the same fault as a rendered sentence in a record, one layer down, and it was
inside the marking that was supposed to protect the line from English.

So the record carries the parts: `whereKind` is a token the window's table has a word for (`document` becomes `مستند`),
and `whereName`, `whereId` and `whereProcess` are the target's own names exactly as they came. The connective comes from
the table too. Only the target's names - and the Latin a skill itself expected - go inside `bdi`.

The proof's assertion was tightened in the same pass, because it had passed for a weaker reason than its name: it now
fails on **any** Latin outside the marked words rather than on a run of three letters, and every marked stretch must
equal one of the record's own values, so the marking cannot carry our words past the check. `checks/assertion-ourword`
is the break that proves it, and it fails the way it should.

The sweep grew with it: every kind of control in `ControlKinds.All` must have a word in both tables, and a kind with no
word fails the sweep rather than falling back to English. Taking one word out proved it - `the window has no word for a
kind of control it can be handed: ar:edit`.

The automation id is the target's as well, and it is decided the same way: marked like the name, and one of the record's
own values for the purpose of the "marked words must be the target's" assertion. The reason it needed deciding is that
the id in this run - `15` - carries no Latin, so it passes unmarked and nothing complains; a real one like `Edit1` or
`btnSend` does carry Latin, and the line would then either fail a correct sentence or need the marking to accept an id.
The proof's own subject has the numeric id, so the Latin-id path is carried by the same `theirs()` rule the name already
goes through, and it gets driven end to end by the next kind, whose subject is the test target's `Body` field (`#body`).

### The fourth kind's proof went red three times, and every time the fault was the check's

Worth the space, because it is the same mistake three times in a row and the parent's rule is what caught it.

1. The proof took whichever skill sat first on the shelf. By the time it ran, that was a taught skill whose window had
   been closed, so the run stopped at its first step and never reached a check of its own. The leg's own first assertion
   said so: `the failure was not recorded as a check that failed (''): could not find Edit ... nothing matched ...`.
2. It then asked for the sample by id - and an earlier leg had taken the sample off the shelf, so there was nothing
   whose control it could ask about.
3. It then seeded the sample itself, and the seeder refused: a shelf that already holds a skill gets nothing added. So
   the check was told there was nothing to add and then complained there was nothing there.

The fix that held: seed the sample over whatever the shelf holds, because this check is not surveying the shelf, it needs
one known subject. Three red runs on main, three new commits on top, no rewrite, and each one named the check as the
fault rather than the program.

### A sentence that reads right and does not fit

Every check above reads words. None of them reads geometry, so a sentence can be correct in both languages, pass every
words pin, and still be wrong on the screen of a person whose window is narrow: clipped at the edge, or with the name it
is about pushed out of its own box. That is the one kind of wrong that no assertion in the window can see, because the
window is sure it said the right thing.

So there is a leg that asks the page for numbers instead of words. It drives the window-right decision - the longest of
the seven, because its sentence names the window and then explains why the control inside it was not there - in an
Arabic window, and then measures the decision line itself: how many line boxes each part of it occupies, whether its
content is wider than the box it was given, whether the page overflows sideways, and where each marked name sits
against the column it belongs to. Nothing about that needs eyes.

**Its first run on the runner was red twice, and both faults were the check's.**

The first was the size. It asked for a 480-wide window. The window's own floor is 640 wide on any screen
(`WindowPlacement.MinimumFor` is `min(1040, max(640, screen - 60))`), so 480 was clamped and the window opened 964
wide - and the leg failed with `the window was 948 wide, so this was not the narrow case`. The precondition assertion
did the work it exists for: it refused to measure a wide window and call the result narrow. 480 is a width no Dastur
window can be. 640 is the narrowest one can ever be dragged, on any screen, so 640 is what the leg asks for now, with
`--ignore-minimum` to reach a size the floor would otherwise lift.

The second was the line. A decision is a head (`1 · النافذة · 60%`) with the sentence under it, and the name of the
control lives in the sentence, inside a `bdi`. The measurement read the head. It reported no marked names on a page
whose own markup carries `Untitled - Notepad`, which is what a check reading the wrong element looks like from the
outside: the short head fits in any window, so a check that reads only the head passes on a page whose long line runs
off the side. Both parts are measured now, and a marked name must be inside the sentence that names it as well as
inside its column - so the check cannot drift back to the head without saying so.

The break for this leg is the sentence under the decision told never to wrap. It is the truer break of the two, because
that is the line that carries the name.

**The corrected measurement found a real fault in the window, at the width the window itself allows.**

With the leg measuring 640x720 (`--ignore-minimum`) and reading both parts of the decision line, the run came back:

```
window 624 wide · head 1 line, clipped 0 · sentence 1 line, clipped 0 · name at 177-273, inside its column
page overflow: 36 px
FAILED: the page overflows sideways in a narrow window by 36 px, so something is wider than the window
```

Thirty-six pixels, and the reason is arithmetic the window had never been asked to do. The three columns want
216 (rail) + 392 (panel) + 52 (the shelf's own padding, which cannot shrink) + 2 of borders = 662. The narrowest
window a person can drag Dastur to is 640, which is 624 of page once Windows has taken its border. So the page was
36 px wider than the window it was in, and the column that got pushed out was the panel - the one a person is reading,
drawn 36 px outside the left edge, reachable only by dragging the whole page sideways. The sentence itself was fine:
one line, nothing clipped, the name inside its column. The window around it was not.

Reproduced outside the runner by rendering the page at 624, 900 and 948 wide, where the same 36 px appeared and named
itself: the panel's own box at `left: -36`.

The fix is a narrow layout, and it is ordered by what a person needs most. Below 900 - the width under which the shelf
can no longer hold a card beside the panel - the rail keeps its icons and clips its words (the clipped label becomes the
icon's tooltip, so nothing is lost), the shelf takes a 180 px card, and the panel narrows last, from 392 to 320, because
the panel is where the sentence and the buttons are. At 624 the page is now 624, the panel sits at 0 with its 320, the
shelf keeps 248, and the decision still reads on one line with the name inside its column. At 948 nothing changed at
all: the rail is 216 with its words, the panel is 392, and the shelf is 340 - the default layout is untouched, which is
the point of measuring at the sizes nobody chose as well as the ones they did.

The runner agreed with the arithmetic, and then with the fix. In the same leg, after the narrow layout:

```
window 624 wide · head 1 line, clipped 0 · sentence 1 line, clipped 0
the name at 141-237, inside its column at 35-277
page overflow: 0
in a 624-wide window the decision still fits: its head on 1 line(s) and its sentence on 1, nothing clipped,
every marked name inside its box
```

624 is the page inside a 640-wide window, which is the narrowest Dastur can be dragged on any screen, so this is the
smallest window a person can ever put the app in - not a size chosen to make a check pass. The decision line is the
longest of the seven, in Arabic, and the name inside it is Latin, isolated in its own direction.

**The break, and what it took to make it a proof of this check rather than of another one.**

The first break told the sentence under a decision never to wrap, everywhere. It went red - but at the page's own
layout audit in the ordinary window, before the narrow leg ever ran: `div.assert holds words 269 px outside its box;
li.decision holds words 269 px outside its box; small holds words 269 px outside its box`. That is a useful thing to
know, because it means the audit catches clipped words at the full width, which is the width it runs at. It is not a
proof of the narrow check, though: a break another check catches proves the other check.

So the break clips the sentence only below the breakpoint, where the audit never runs and the narrow leg is the only
thing looking. `checks/narrow-window` (cc2c54b) then failed on the narrow leg and on nothing before it:

```
FAILED: the sentence under the decision is clipped in a narrow window: it needs 143 px more than it has
```

The measurement beside it is the whole picture: head clipped 0, the name still inside its column, the page still 624
wide - only the sentence is cut, which is the one thing this leg is for.

### The Ask view in Arabic, and the answers as codes

The Ask view is the path a person takes first - they type what they want in their own words rather than pointing at a
skill - and every sentence in it was written for an English window and then translated, if it was translated at all.
Two things were wrong with that, and they were the same fault twice.

**The answers had no code, so the window had to recognise its own sentence in English to translate it.** The Test button's
five answers and the ways an Ask can stop were sentences built in C# and matched in the page by looking for English
fragments in them (`said.includes("nothing answered at that address")`). That works in English and cannot work in Arabic:
an Arabic window would show the app's English sentence, and the page had no way to know which answer it was holding. Both
lines now carry a code beside the sentence - `ok`, `no-name`, `no-answer`, `http`, `not-a-model` for the Test button, and
`ask-lost`, `ask-gaveup`, `ask-stuck`, `ask-failed`, `ask-stopped`, `ask-needsapproval`, `ask-no-model` for a run that
stopped - and the page says every one of them from its own table. The sentence the app built stays in the message as the
record of what it said, and as the fallback for a code the table does not know, so nothing is lost.

The ways an Ask can stop are written one per line in a switch on the status, and the strings sweep reads them from there:
a code hidden behind `ToString()` is a code nobody can check, and this sweep is what holds the table to every code the
program sends. It found its own false positive while this was written - two JavaScript selectors named `askCode` and
`modelCode` read as codes the program sends - so the locals were renamed and the sweep kept as strict as it was.

**Two sentences put a name inside a frame without marking it.** The Test button's yes and `حُفظت باسم ...` pasted the name
in raw. A Latin model name inside an Arabic sentence is exactly the case the window marks everywhere else, and the two
lines that draw these sentences were setting them as plain text, so the marking had nowhere to go. Both now go through the
same `theirs()` the rest of the window uses, and both lines draw markup.

**And there is now a leg that reads the Ask view in Arabic.** It drives the same flow as the English one - the guidance
before anything is typed, the empty box, an address that answers nothing, an address that is a model, a task typed in
words - and then asserts that each sentence is Arabic: `Assert-Arabic` fails if the text holds no Arabic at all, or if
there is Latin outside a `bdi`. The Test button's yes is held to the stronger rule, because it carries a name and a count
inside one frame: the name must be marked as its own direction, and the sentence must still say how long it took. Nothing
in that leg matches an English word, which is the point: the check reads codes and the person reads sentences.

Still English in an Arabic window, and next: the three reasons a finished run is not kept (`PromotionResult.Reason`), which
name the problems the replay would have had. They need codes the same way these did.

The Arabic leg's first run went red on the English leg, before the Arabic one ever started, and the fault was the check's:
`pressing Do it with an empty box was answered as '0'`. `WaitForPage` answers with how long the wait took, not with what
it found - the existing readers beside it already read the value a second time for that reason - so the code was read
into the report as a number of milliseconds. The wait and the read are two calls now, and the wait's own number is kept
under a name that says it is one.

The second red was also the check's, and it is the more interesting one: `the window said nothing after Do it`. The check
now knew each answer by its code, and it used the code to tell a new answer from the one already on the line - but the
model leg and the no-model leg both end `not-kept`, so the second answer looked like a leftover of the first, and the check
waited out its patience and reported the window's silence as the fault. Two facts are needed, not one: the code says which
answer it is, and the sentence says it is a different answer than the one that was there before. The code alone is too
coarse; the sentence alone can only be read in the language the sentence is in.

**It is green, and these are the sentences the runner read in Arabic.** Same flow as the English leg, same window,
`--lang ar`:

```
empty box    اكتب ما تريد إنجازه، واذكر الكلمات بين علامتي تنصيص.
guidance     أرِني مهمة مرة واحدة لتصبح مهارة تشغّلها متى شئت.
Test, no     لم يُجب شيء على هذا العنوان، فتأكد أن النموذج يعمل وأن العنوان صحيح.
Test, yes    <bdi dir="ltr">self-test-model</bdi> أجاب في 0 مللي ثانية، فالعنوان يعمل.
not kept     لم تُحفظ: تعثّر في خطوة منه، فتوقّف عندها.
no model     لم تُحفظ: لا يوجد نموذج بعد، فليس هناك ما يُسأل عنه. ضع عنواناً واسماً في الحقلين تحت الصندوق، أو علّم هذه المهارة بيدك.
```

Every one of those was asserted, not just printed: the code says which answer arrived, `Assert-Arabic` says the sentence
holds Arabic and no unmarked Latin, and the Test button's yes has to carry its name inside `bdi` and still say how long the
answer took. The picture the leg takes of that window is `selftest-ask-ar-answered.png`.

One sentence the leg does not read yet, and it is the same fault as the two this run fixed: the line under the model
fields says `تم الحفظ · سيستخدم self-test-model`, with the name pasted in unmarked and drawn as plain text. `modelSet` is
the next one of these, and the sweep for the rest of them is worth doing in one pass rather than one sentence per run.

### A rule for the values inside Arabic sentences, not one fix per sentence

The two marking faults this run fixed were found by eye, and there were more of them: the same paste was in `modelSet`,
in the verdict line, in the delete question, in the counts inside "when you run it, it will do N steps", and in the line
that offers to keep a skill. One sentence per run would have taken a week and left the next one free to arrive.

So the deliverable is the rule: `scripts/check-arabic-marks.py`. It reads the Arabic half of the window's table and every
`${...}` in it, and fails when one of the entry's own values is pasted in without a mark. A value is marked when the slot
wraps it (`theirs()`, `num()`, `q()`, `at()`, `lit()`, `chord()`, `esc()`) or when every call of that sentence passes it
inside one of those calls - the table may leave the marking to its callers, and the page already does in most places. A
comparison is not a paste, and neither is an index into our own table: `steps === 1 ? "خطوة واحدة" : ...` asks the count
which form to say, and `strings.ar[status]` is one of our own words.

It is in `scripts/land.sh` and in the strings job, so the next sentence of this kind cannot be added without it. Its own
break, run against the real table with one mark removed:

```
check-arabic-marks: read 57 Arabic sentence(s) that carry a value, and 1 paste one in unmarked
  modelSet: 'name' is pasted in raw: ${name}
```

and with the mark back, `0 paste one in unmarked`. The count of what it read is printed every time, because a clean
result from a sweep that read nothing is the fault this whole line of work is about.

Two things it caught on the way that were not marks at all: the key `asked` was in both tables and called from nowhere,
so it is gone; and the status word on a verified run was printed raw when the table had no word for it, which is the same
fault as a raw code and is now marked like one.

What is still to do: the marking is in the Arabic half only. The English sentences paste their values plainly, which reads
correctly in a left-to-right line, but the two halves are now shaped differently and the next person to add a sentence
should know which half the rule applies to. And the three `PromotionResult.Reason` sentences are still English in an
Arabic window.

The marking rule passed on the runner (`read 57 Arabic sentence(s) that carry a value, and 0 paste one in unmarked`, from
the strings job), and the Arabic leg went red on the reader rather than on a sentence: `the Test button's yes has English
in it: '<bdi dir="ltr">self-test-model</bdi> أجاب في <span class="num ltr">15</span> مللي ثانية، فالعنوان يعمل.'` The
sentence is right - the name is marked, the count is a number - but the reader was looking for Latin in the markup, and
`<span class="num ltr">` is Latin to a regular expression. A tag is not text: the reader now takes out the marked names,
then the tags, and looks at what a person actually reads. That is the fourth red in a row whose fault was the check's, and
the shape is the same every time - the check reading something other than what the person sees.

Green on eb51273, with the reader fixed and nothing else changed: the Arabic leg's two sentences and the strings job's two
checks all passed, `read 57 Arabic sentence(s) that carry a value, and 0 paste one in unmarked` among them. The commit
after it (51b3695) is the STATUS paragraph itself, which touches no path the installer job filters on, so it has no run of
its own - a quiet main is not a green main, and this is the case where that is the right answer rather than a worry.

### The three reasons a finished run is not kept

The last English a person reading Arabic meets in the Ask view is the app's own account of a run that was not kept:
`the run did not finish (Lost), so nothing was kept`, `the run finished but kept no record of what it did`, and
`what it did cannot check itself: ...`. They were sentences built in the engine and printed straight into the window.

Each now carries a code - `promotion-unfinished`, `promotion-nothing-replayed`, `promotion-cannot-check` - and the window
says them from its own table:

```
لم تُحفظ: لم يكتمل التشغيل.
لم تُحفظ: اكتمل التشغيل لكنه لم يحفظ سجلاً لما فعله.
لم تُحفظ: ما فعله لا يستطيع أن يتحقّق من نفسه.
```

The faults behind the third - the skill's own missing assertions - are sent beside the sentence rather than inside it,
because they are the run's account of itself and not words the window wrote. The engine's English stays as the record and
as the fallback for a code the table does not know.

What proves this, and what does not: the three codes are held by three engine tests (one of them new, for the run that
finished with nothing to replay) and by the strings sweep, which fails if a code the program sends has no table word - it
now reads 23 codes, 0 unknown. The line that draws them is the same line the Arabic leg already reads for the `ask-*`
codes, through the same `dataset.reason` and the same table lookup. What no run has driven is a promotion refusal in an
Arabic window end to end, because the ask leg's stub model answers every request with one word and never finishes a run
that could be promoted. That is the next thing to arrange, and until it exists this is proved by tests and by the sweep,
not by a person's window.

**And now a window says it, not only a test.** The refusal was reachable only by a run that finished, and the ask leg's
stub model answered every request with one word, so no run ever finished. A second stub answers a plan instead: `done`, at
once. That finishes a run with no steps in it, which is a skill that cannot check itself, and the third Arabic leg reads
what the window draws. The page now carries the refusal's own code on the answer line (`dataset.why`) as well as the
answer's (`dataset.reason`), so a leg can say which refusal it read without reading either language.

Two reds, read plainly.

The Arabic panel leg's `pageLoaded:false` did not repeat: on e66c894 the same leg passed with the panel saying `تم التحقق`,
`pageLoaded:true`, one decision line and every string it asked for. So that red was an instance that did not draw its page,
not a sentence and not a commit - and the leg said what it saw (`foreground 'Untitled - Notepad'`, no page errors) rather
than blaming the nearest thing.

The promotion refusal leg then went red, and the fault was the assertion's: `the refusal the window showed was
'ask-no-model'`. The check asks twice - once with the stub model that finishes the run, once after clearing the model to
prove the no-model sentence - and it read the refusal of the *second* answer, which is `ask-no-model` by design. The
refusal of the finished run was drawn correctly and then replaced. The check now reads the code and the sentence at the
moment that answer lands, not at the end of the run: a check that reads a later answer's code is a check answering a
different question.

**The promotion refusal is not proved by a window, and the third leg is gone rather than left claiming it.**

Two attempts to reach it with a stub model: the first answered `done` at once and the window said `ask-failed`, because a
run with no steps in it is a run that failed; the second answered one harmless `wait` and then `done`, and the window said
`ask-failed` again. A stub cannot drive a run the engine will call finished, and I am not spending more runs guessing at
what it would take. So: the three promotion sentences are proved by three engine tests and by the strings sweep, which
fails if the program sends a code the tables do not hold - not by a person's window. That is a weaker proof than the rest
of the Ask view has, and it is written here as weaker rather than counted with the others.

The third leg is removed, and the second Arabic leg now asserts the refusal it really reaches - the run the model could
not finish - reading both the sentence and the code at the moment that answer lands. A check that claims a proof it does
not have is worse than no check.

### Three sentences with a count in them that were not in the table at all

The schedule under a skill ("every day at 09:00", "every 60 minutes", "every Monday and Thursday at 07:30") and the count
of skills on the shelf were built by hand in the page, in Arabic, outside the table. That put them outside the list a
person reads before the sentences ship and outside the marking rule: `كل ${every[1]} دقيقة` pasted its count in raw, and
nobody could see it in `docs/ARABIC.md` because it was never an entry there.

All of them are table entries now - `schedDaily`, `schedEvery`, `schedWeekly`, `schedDaysTwo`, `schedAnd`, `skillCount`,
and a `dayNames` map so the day words come from the table rather than from a literal in the page - and the count and the
clock time are marked with `num()`. Reading the list caught one of my own: `schedAnd` had no space before its word, so
three days would have run together as `الاثنين، الثلاثاءوالجمعة`.

The rule caught the last one itself: the weekly sentence was flagged until the local holding the regex match was renamed,
because a local called `days` made the call site look like it was passing the sentence's own value straight through. The
rule was right to be suspicious and the name was wrong.

The run went red on the page's own layout audit, and this time the app was wrong: `div.sets holds words 150 px outside its
box`. The schedule chip was still drawing its sentence with `esc()`, which was right when the sentence was plain text and
wrong the moment it carried a marked number: the mark was printed as text, `<span class="num ltr">` and all, and the chip
grew 150 px wider than the column it sits in. The chip draws markup now, the app's own tail ("in 3 hours") is escaped where
it is added, and the rendered chip reads:

```
أيام الاثنين، الأربعاء والجمعة الساعة 18:15 · in 3 hours
كل يوم الساعة 09:00        كل 60 دقيقة        عند تشغيلها فقط
```

That tail is the next leak of the same kind: "in 3 hours" is the app's own English, sitting inside an Arabic line. It needs
a code and a sentence like the others.

### "next 12/28/2026 09:15:00" was the app's English and this machine's date format, inside an Arabic line

The tail of the schedule line was built in the app as `"next " + the machine's date format`. In an Arabic window that read
as English and a date, at the end of a sentence that had just been said properly. The app now sends the instant
(`scheduleNextAt`, ISO) and the window says it in its own words, from the clock:

```
بعد لحظات            بعد دقيقة        بعد دقيقتين        بعد 3 دقائق        بعد 15 دقيقة
بعد ساعة             بعد ساعتين       بعد 5 ساعات        بعد 20 ساعة
بعد يوم              بعد يومين        بعد 4 أيام         بعد 30 يوم
```

The bands are the same rule as everywhere else in this window: one and two are said without a numeral, three to ten take
the plural, eleven and up take the singular. They are table entries, so they are in the list a person reads and under the
rule that marks their numbers.

### The first screen of a fresh install, and the sentence it borrowed

A fresh install writes one sample skill, so the shelf with nothing on it is a screen a person meets only when that
sample could not be written, or after they have deleted their last skill. Nothing had ever read it. It is now a leg of
its own: `--selfempty` opens the window on an empty folder and `--no-seed` keeps the sample out of it, so the check asks
for the empty shelf instead of deleting the sample the app has just written for the person it is pretending to be. The
window then reports what a person would see - the two sentences, the button that fills the shelf, whether it is enabled,
what the panel is talking about - and the leg reads every one of them in the Arabic window.

The screen itself reads right, and the leg says so with the sentences in it:

```
لا توجد مهارات بعد.
أرِني مهمة مرة واحدة لتصبح مهارة تشغّلها متى شئت.
[ علّم مهارة ]
```

Two things had to be got right in the check rather than in the app. "The first thing a person can press" cannot mean
the first button in the document: that is the title bar's language button, which has nothing to do with an empty shelf,
so the check asks the shelf itself, where the answer is `teach`. And the panel must be about nothing - no title, no
body, no rename or remove showing - because a panel that names a skill on an empty shelf is the window saying two
things at once.

The check found one real defect while it was being written, in a skill rather than on the shelf: the checks heading of a
skill borrowed the shelf's sentence, so a skill with nothing checked for said *"Nothing on the shelf yet."* inside a list
about the skill, in both languages. It has its own sentence now (`noChecks`), under its own heading, and the same leg
reads it by writing a skill with no checks and reading that heading back:

```
لا توجد تحقّقات على هذه المهارة بعد.        No checks on this skill yet.
```

Both were seen locally first, in headless Chrome, on the same page with the shelf empty and with one skill on it - the
empty case and the case that must fail - before any runner was spent on them.

The run of da8524f on the Windows runner (20:57Z) measured it in the installed app:

```
the shelf with nothing on it drew 0 card(s) after 1000 ms, said 'لا توجد مهارات بعد.',
'أرِني مهمة مرة واحدة لتصبح مهارة تشغّلها متى شئت.', and the first thing a person can press is
'teach (1 pressable on the shelf)'
a skill with nothing checked for says, under its checks heading: 'لا توجد تحقّقات على هذه المهارة بعد.'
```

### The next-run tail, on an Arabic screen

The tail that says when a scheduled skill next runs was the app's English in this machine's date format - "next
12/28/2026 09:15:00" - inside an Arabic line. It is now the window's own sentence built from the instant Windows
reports, and until this leg the only screen that had read it was the English one: the table and the strings sweep
prove a sentence exists, not that a window says it.

The same fixture that renames a skill, gives it a key and a set of days now runs a second time in Arabic, on its own
copy of the shelf, and reads the chip the page drew - the sentence, the tail, and the markup that carries the marks.
It asserts the tail is one of the window's own bands (one and two without a numeral, three to ten the plural, eleven
and up the singular), that no letter in it is Latin, and that a number in it is drawn inside its own-direction mark
rather than as bare digits in an Arabic line.

Seen locally first, on the real page in headless Chrome, at three distances and in both languages:

```
x · بعد 12 ساعة        x · بعد ساعتين        x · بعد 3 أيام        x · in 12 hours
```

Its own run on the Windows runner (68f4762, 21:48Z) measured it in the installed app:

```
the schedule chip in the Arabic window reads: 'أيام الاثنين والخميس الساعة 09:15 · بعد 12 ساعة'
the Arabic chip said 'أيام الاثنين والخميس الساعة 09:15 · بعد 12 ساعة', with the number marked
```

One thing the leg does not know: the bands are written into it, so a band added to the table without the leg being
taught it would go red on a sentence that is right. That is the safe direction, and it is why the leg's failure message
quotes the tail it read.

### The name at the top of the panel, at the window's narrowest

A skill's name is the person's own sentence - a task they asked for in words is a long one - and at the window's own
narrowest width it sat beside three buttons in a row that could not wrap. The name was given 61 px of a 320 px panel
for a long Arabic task and 79 px for a short English one: a tower of one or two words a line, with the buttons holding
the rest of the row.

The row wraps now. The name keeps a readable width and the buttons move to their own line when there is no room for
both, and nothing changes at the widths where they did fit together. The narrow-window leg measures the space the name
was given, not how the name is written, so it holds whatever the skill is called:

```
before:  the panel's name was given 79 px of a 320 px panel, with 208 px of buttons beside it
after:   the panel's name was given 279 px of a 320 px panel, with 208 px of buttons beside it
```

Those two numbers are from the real page in headless Chrome at 640 wide, the window's own floor, with the old stylesheet
and the new one, and the assertion in the leg is red on the first and green on the second. A long Arabic task name was
also rendered at 948 and at 640 to look at: three full-width lines at 640, where it had been nine.

Its own run on the Windows runner (533877f, 23:13Z) measured it in the installed app, at the window's own narrowest:

```
in the narrow window the panel's name was given 279 px of 320 px, with 178 px of buttons beside it
```

The buttons sit on their own line there, which is the fix: the same leg on the old stylesheet measured 79 px.

### A red on main: the finished-run check gave up without saying where

bf09630 went red on main, and it is the first red this session that the app caused rather than the check. The leg that
runs the shelf's skill to the end in the Arabic window gave up after 240 seconds: `pageLoaded: false, stateMs: 2,
foreground 'Untitled - Notepad'` - the same shape the leg's own comment records from cd2fb0c, where a lingering window
or a Notepad in front kept the page from drawing.

The give-up record could not say more than that, which is the fault worth fixing: it could not be told apart from a slow
machine, an occluded window, or a run that never started. The capture now writes down the step it reached as it reaches
it - reading the shelf, saving the copy, the card on the shelf, clicking it, asking for the run, waiting for the run's
record, waiting for the decision line - and the record carries it whether the run finishes or the check gives up. The
window also brings itself to the front before it presses the card, because a window behind another program has its page
throttled and a script asked of a throttled page is a step that never comes back.

Nothing in the failing run says the window was wrong: the screenshot it took shows the window alive, a card with a
finished run's numbers on it and a decision line at 95%. What it does not show is where the check had stopped, and that
is what this commit makes it say. The fix is on top of the red commit, not a rewrite of it.

The next run (533877f, 23:13Z) is green and the same leg passed with the same stylesheet, so the red was the leg's and
not the window's - which is what the screenshot said and the record could not. The stage field read on that green run:

```
the finished-run check reached 'the decision line is drawn' before the panel was read
```

So a give-up now names the await it stopped in, and the field itself is proved wired on a run that works.

### The Ask view's success path: a task in words that becomes a skill

The Ask view is the path a person takes first: type what you want, and the app works it out. Every leg that has ever
read it used a stub model that answers the same thing to every question, so the flow always ended in a step that went
wrong and nothing was kept. That proved the refusal, and it left the thing the view exists for unread - two attempts to
make that stub finish a run both produced a failed run, and the leg said so rather than pretending.

A second stub answers step by step instead: open Notepad, type into the field, then say the goal is reached. A check of
its own asks the view for `put the words "hello" into the note` and then reads three things: the answer, the shelf, and
the window's own state. It asserts that the answer is a kept skill and says so, that the skill's card is on the shelf
under the name the window kept, that the kept skill has the model's steps and at least one check, that it says it came
from the Ask view, and that the window offers to run what it just kept.

What that proves is the wiring: a task in words becomes steps, the steps run in order, a finished run keeps its skill,
and the skill arrives on the shelf with its checks and with the button that runs it. What it does not prove, and cannot,
is that a real model produces good steps - the stub is the app's own idea of a good step, so a model that plans badly
is outside what this leg can say anything about. The difference between "the flow works" and "the flow works with a
model that might be wrong" is the difference between a demo and a product, and this leg only measures the first.

Its first four runs were red, and every one of those faults was the check's rather than the app's: a goal that arrived at
the app as its first word, a stub that answered "lost" after the app had already typed the quoted words, a stub that read
the worked example at the end of the instructions instead of the control list on the screen, and finally a window that was
not in front - the setup wizard left over from installing the app, so the model was asked about a page of the installer.
The last of those is fixed by the check bringing its own window forward before it asks, which is what a person does by
clicking it.

Because that was four faults of one kind, the leg's assertions reported instead of failing the build until one run had
proved the path. Two more runs followed, and the last one proved it - after the observer fix that put the note back in the
control list, this is what the installed app did:

```
the window answered 'Kept as "Put your text into the note" · 3 steps' after 1500 ms
the steps the run took: 1 open notepad 41 ms   2 type "hello" into "Text Editor" in notepad 130 ms
the shelf: notepad note | Put your text into the note
the window offers to run 'Put your text into the note', the skill it just kept
```

A task typed in words became two steps, the steps ran in order, the run finished, and the skill was kept on the shelf
under a name taken from the task, with checks, and with the button that runs it. The assertions are armed again.

What that still does not prove, and cannot, is that a real model produces good steps: the stub is the app's own idea of a
good step. It proves the wiring end to end, which is what was missing.

One line worth keeping from the same night, because it outlives this bug: a control list is only as good as its typing,
so anything that picks a control by position must first exclude the things that are not controls of that kind.

### The rescue typed the person's words into a scrollbar

The Ask view has a rescue: when the task quotes words and the model has had two steps without putting them anywhere, the
app types them itself, so a task whose words are known can finish without the model. It picks the field to type into by
control type - Edit or Document - and refuses when there is more than one, because two fields is a decision and a
decision belongs to the person.

On the runner, Notepad reports a control named `Vertical` as an Edit control. The rescue picked it, typed the person's
words into a scrollbar, and the run carried on as though they were in the note. That is the worst shape a rescue can
take: a rescue that fills the wrong control is worse than no rescue at all, because it looks like it worked. The
kept-task check found it by asking for a task whose words are quoted, in a window that has a scrollbar, and reading
where the words went.

The rescue now skips anything named `Vertical` or `Horizontal` and anything typed `ScrollBar` before it counts the
fields, so the scrollbar is not a field at all and the note is the only one left. The refusal to choose between two
real fields stays: that is a tested decision of the app's, and this was a different fault.

An engine test holds it, and it was proved against the case it exists for - with the filter removed it fails, with the
filter in place it passes:

```
A_scrollbar_that_reports_itself_as_an_edit_control_is_not_the_field
```

Two things worth keeping from tonight, because they are the general form of it. A rescue path exists so a quoted task
can complete without the model, and a rescue that types into the wrong control is worse than no rescue because it looks
like it worked. And an instrument that names what it chose - the stub's line saying which control it picked - turns a
mystery into a fact; that was the difference six times tonight.

The leg has now been red six times and green-with-a-gap twice, and the last run's own log is worth writing down in full,
because it corrects something I had concluded too early. The first question was asked while **Windows Terminal** was in
front - the runner's own terminal, tab "hosted-compute-agent" - and the second, after Notepad opened, offered 23 controls
whose first four are the scrollbar and its two buttons:

```
0. ScrollBar name="Vertical" id="NonClientVerticalScrollBar" at=769,77 17x420
1. Button name="Line up" id="UpButton" at=769,77 17x17
2. Button name="Line down" id="DownButton" at=769,480 17x17
3. ScrollBar name="Horizontal" id="NonClientHorizontalScrollBar" at=34,497 735x17
```

Two corrections to what I said earlier. The scrollbar is typed `ScrollBar`, not `Edit`, so the app's rescue never chose
it - the stub did, by asking for target 0. The app's control choice was never exercised on these runs, and the filter
added for it is defensive rather than a fix for what happened. And the window in front was the terminal at the moment of
the first question, even though the check reported holding the foreground a moment earlier: something took it back in
between, which is the runner's own doing.

What is still unknown is why the field cannot be found: the Notepad list's document control is not among the first six
entries, and the check now writes all 24 into the proof so the next run names it. Until then the path stays unproved,
the assertions stay soft, and the check stays in place.

### The safety net was English only

The Ask view stops before a step that changes or destroys something, and the list of words that count is the net under a
model that forgets to say "destructive" itself. That list was English only - delete, remove, send, pay, submit and the
rest. In the Arabic window this program's own Delete button is called `احذف`, so a model that read that screen and clicked
it without saying "destructive" would have deleted a skill without the app asking anyone. The safety net worked for the
people who read English, which is not the person this app is for.

The list now carries the same words in Arabic - this window's own buttons and the ones Windows puts in a dialog - and a
test holds it, proved against the case it exists for: with the Arabic words removed the test fails, with them in it
passes.

```
It_stops_before_an_Arabic_button_that_deletes_something
```

428 tests.

The list of those words now lives in one place a person can read, `docs/DESTRUCTIVE-WORDS.md`, with where each Arabic
word comes from - this program's own buttons, or the wording Windows uses in its dialogs - because they are words a
person reads on a button rather than invented text, and they go in front of Bilal once with the other Arabic strings
rather than being asked about one at a time. `scripts/check-destructive-words.py` compares the document with the list in
the engine and fails when the two disagree, and it runs in `land.sh`; with a word added to the app alone it fails, which
is how it was proved.

What that net could not do was written in the same document and worth saying here too: it matches words. A control with
no label at all - an icon-only Delete, a toolbar glyph, a menu item whose text is empty - gives it nothing to read, and
the app cannot tell that it is destructive. **That gap is closed, and this paragraph went on reading as though it were
open.** It was closed twice over a few sections below, in "The net reads more, and a control with nothing written on it is
not pressed": the net now reads the automation id, the help text and the class as well as the name, and a control with
nothing written on it anywhere stops the run and asks rather than being pressed. Anyone picking work from this document
should read that section before this paragraph - the next person to do it was me, a day later, and I had this paragraph
to blame.

### The note was not in the list at all

The last run of the kept-task check printed the whole control list the Ask view offered for Notepad, and the note was not
in it. Twenty-three entries: the title bar, the two window buttons, both scrollbars and their four arrow buttons, the
status bar and its four readings, the menu bar and its five menus. The text area - the one control a task like "put the
words hello into the note" needs - was absent.

The reason was one line in the observer that builds that list: it dropped `Document` controls along with panes and
groups, because in a browser a Document is the whole page and one entry covering everything is noise. But in an editor
the Document is the note. Notepad, WordPad and Word all present their text area as a Document, so the Ask view never
offered it to the model, and the app's own rescue - which reads the same list - could never find it either. That is why
the rescue had nothing to type into, and it is the fact six runs were missing.

The list keeps Documents now and still leaves out panes, groups and custom containers. The check that found it is the one
that prints what it was given, which is the sixth time tonight that an instrument naming what it saw was worth more than
a rule about what it should have seen.

### A red run that said nothing, and why

dc355c8 went red in three minutes with no proof at all - the branch holds the installer and the build log and nothing
else. The reason was mine: replacing the kept-task leg's soft assertions with armed ones left one closing brace behind,
so the step's PowerShell would not parse, nothing in it ran, and the file the run publishes as its proof was never
written. A red with no evidence reads exactly like a step that never started, which is the worst shape a failure can
take.

`scripts/check-workflows.py` now counts braces and parentheses in every PowerShell block in every workflow, outside
strings and comments, and fails when one is unclosed. It was proved against the red commit: with dc355c8's workflow in
place it exits 1 naming the job and the step, and with the fix it exits 0. It runs in `land.sh` before the build, so the
next fault of this kind stops at the desk rather than on the runner.

### The note, read back

Everything the Ask leg proved until now was about the wiring: the window answered, the steps arrived in order, the
skill was kept with its checks and its run button. Not one of those facts says the words reached the note. A step can
be plausible, parse, run and land nowhere, and every line above it stays green - which is exactly what a real model
will do the first time it picks a control that exists and is the wrong one.

So the leg now reads the note back. After the run, it takes the process and window title from the kept skill's own
checks, lists that window's controls, finds the one of kind `Document` - the note itself - and reports what it holds.
The proof line is:

    the words landed: the note holds 'hello', read back from Document "Text Editor" of 24 control(s) in 'notepad'

The check fails if nothing was read back at all (a leg that silently reads nothing proves nothing) or if the text does
not contain the words that were asked for.

It also runs the kept skill's own assertions against the screen as it is. Those are required, because the run of
f0aacfe showed them running and passing on the screen they had just worked on: 2 of 2, `WindowPresent("Untitled -
Notepad")` and `TextPresent("hello" on Document "Text Editor")`. One exception, named rather than assumed: a recording
lifts what was typed into a parameter, and an assertion whose parameter has no value says so in its detail. That is a
limit of the binding rather than a failing check, and it is printed instead of hidden.

What this still cannot prove: the stub still chooses the steps, so a green line says the app carried a stub's steps to
a note that really holds the words. Whether a real model picks the right control is the next leg's question, and this
read-back is the check that will answer it rather than the wiring's opinion.

### A real model, on this machine

Every Ask leg until now used a stub: a script that answers the app's questions the way the app's author thought a good
step looks. That proves the wiring and cannot prove the idea, because the stub is the app's own opinion of a good step.
The runner now serves a real model - llama.cpp with Qwen2.5-1.5B-Instruct, downloaded once and cached - and the
installed app is asked the same task in words over the same OpenAI-shaped endpoint a person would point it at. No key,
no vendor, nothing leaving the machine.

What the leg asserts is about the app, and only what the app is responsible for:

- the app got an answer out of a model that was not told what to say (an empty answer code is a red: the app could not
  talk to a real model at all);
- if the run finished and the skill was kept, the note holds the words - the same read-back as the stub leg, from a run
  whose steps nobody chose for it.

What the model chose is printed, not required. A small model picking a control that exists and is the wrong one is a
fact about the model, and it is the fact this leg exists to show. A red here would make the model's competence the
app's problem and block every future push on it.

The leg closes any Notepad left open by an earlier one before it starts, and says how many it closed, because a note
already holding "hello" would make the read-back pass without this run doing anything - a check claiming a proof it
does not have.

Every run of the leg also appends one line to `real-model-summary.txt`, fixed fields and no prose:

    real-model v1 | task=<id> | model=<file> | answer=<kept|not-kept|none> | steps=<n> | checks=<n> | noted=<yes|no> | waitedMs=<n> | reason=<ok|failed:_what-was-thrown> | chose=<steps-it-took> | said=<what-the-window-answered>

That is the shape of the line, with every value a placeholder. A fixed-order line of fields reads like a measurement
whether or not it is one, so an example in this document carries no numbers at all: the numbers only ever come from a
run.

The line is written whatever happened: on a failure, on a missing report, and on a run that never reached the model.
`reason` says why this run is what it is, and `chose` and `said` carry what the model actually produced, because a
number that moved does not say whether the model refused, chose another window or timed out. A task that produces no
line at all would be indistinguishable from a task that never ran, and a diff of lines cannot show a disappearance it
does not know about.

That line is for a later leg whose subject is whether a model has got worse rather than whether it got it right once: a
fixed set of tasks with pass counts compared against the previous run, so a model swap that costs ten points is visible
without any single run being a failure. Prose cannot be compared across runs; this can.

What a green here still does not mean: that the app is good with models in general. It is one small model, one task,
one machine. It is the difference between "the wiring works with a script" and "the wiring works with something that
thinks", and nothing more.

### The first real model, and what it did

The first run with a model on the runner (827fa59) is the evidence this leg was built for, and it is not a success
story: Qwen2.5-1.5B was asked to put the words in the note, typed them into a WindowsTerminal tab instead, and then said
it no longer knew where it was on the screen and stopped rather than guess. It never opened Notepad. The app did exactly
what it promises - asked, carried out the step it was given, stopped when the model lost the screen, kept nothing - and
the note never held the words. The summary line for that run:

    real-model v1 | task=hello-note | model=qwen2.5-1.5b-instruct-q4_k_m | answer=not-kept | steps=3 | checks=2 | noted=no | waitedMs=10500

Two things that says, and they are different:

1. The app's Ask works on the window in front. A person who wants the words in Notepad has Notepad in front, or asks for
   it to be opened. A small model given a terminal's control list and a sentence about a note picks a terminal control,
   which is a fact about the model and about the ask, not a crash in the app.
2. A 1.5B model is not enough to plan this task. The leg now asks two models the same question - 1.5B and 3B - and
   writes one line each, so the difference is measured rather than argued.

### What the first run exposed in the check

The read-back reported `the note holds 'https://dastur.local/index.html', read back from Document "Dastur" #RootWebArea
in msedgewebview2 of 31 control(s) in 'notepad'` - the app's own page, read as though it were Notepad's note. The cause
is that the control list for a program with no window falls back to whatever window is in front, and the check trusted
the fallback. A proof line that names the wrong program is the same fault as an empty field that reads like an answer.

The control now has to say it belongs to the program that was asked for; when it does not, nothing is read, the proof
says which program it saw, and `noteHolds` stays false. The Notepad a previous leg left open is also closed and waited
for, and one that comes back is a loud failure rather than a quiet pass.

### Why both models typed into a terminal

The two-model run (a658765) answered the same way twice:

    real-model v1 | task=hello-note | model=qwen2.5-1.5b-instruct-q4_k_m | answer=not-kept | ... | waitedMs=20000 | chose=1_type_hello_into_TabView_in_WindowsTerminal_119_ms
    real-model v1 | task=hello-note | model=qwen2.5-3b-instruct-q4_k_m    | answer=not-kept | ... | waitedMs=56000 | chose=1_click_TabListView_in_WindowsTerminal_123_ms

Both went at a terminal tab and then said they had lost the screen. The reason is not only the model, and it is worth
being exact about, because it is how the feature is designed: the ask works on the window that comes forward when the
app steps aside - for a person, the window they were in before they opened Dastur. On this runner the window behind the
app was WindowsTerminal, so both models were shown a terminal's controls for a goal about a note and typed into it. A
fair answer to an unfair question.

So the leg now starts an empty Notepad before the app runs, so the window behind the app is the note, which is the scene
the feature exists for. A Notepad opened with no file is empty, so a note holding the words afterwards can only be this
run's doing - which is why the stale-notepad kill stays, and why it now waits and fails loudly rather than proceeding.

What this also says about the app, and is not fixed here: a person whose window behind Dastur is a terminal gets exactly
this surprise, and nothing on screen tells them which window the ask is about to work on. Naming that window before the
run starts - "I will work on this one" - is the obvious next thing, and it is the person's decision rather than the
model's.

### The window the ask works on

Giving the leg a fresh Notepad was not enough, and the second run (1fe2b84) showed why: both models still typed into
WindowsTerminal, while the read-back correctly found an empty Notepad control behind them. The app was reading the wrong
window, and the reason is in one line of `AskSession.Screen()`: the run's working window is the one that was in front
when Do it was pressed - which is Dastur itself, because that is where the person is typing - and a minimised window has
no readable controls, so the list fell back to whatever had come forward, which was the terminal.

So `UiaObserver.WindowBehind()` now answers the question the app actually needs: the first titled window of another
program, in the order Windows keeps them, which is where the person was before they opened Dastur. When the window in
front is Dastur itself, that is the window the ask takes. Two facts are written into the report and into the model's line
so the next run cannot be ambiguous about it: `workingSeen` (the window the ask decided to work on) and
`askWindowSeen` (the one it saw in front), and the line carries `saw=`.

This is a change to the product, not to the check: a person whose window behind Dastur is a browser now gets the browser,
not whatever happened to come forward when the app stepped aside.

### Two faults of mine, found by the run that was meant to prove the fix

b63078a's run passed and the stub Ask leg still proved the words landing (2 of 2 checks), so the change to which window
the ask works on did not break the path that was already proved. It also reported:

    qwen2.5-1.5b-instruct-q4_k_m answered 'not-kept' after 15500 ms, working on '' with '' in front

Both fields empty, and both faults mine:

1. `workingSeen` and `askWindowSeen` were written into the report at the top of the method, before the ask had run, so
   they were always empty. They are read after the run now. A field that is always empty looks exactly like a window
   that was never chosen, which is the same shape as the origin field that never arrived.
2. The models still typed into the terminal, and the reason is the scene rather than the code: Windows keeps the
   terminal that launched the windows above the note, so the window behind Dastur was the terminal even with an empty
   note open. The leg now brings the note to the front before starting the app, so the stack is the one a person has -
   note behind, Dastur in front. That is staging the scene, not steering the app.

What is still not known, and the next run answers it: with the note genuinely behind the app, what the two models do
when they are shown the note's own controls.

### The window behind the app was the model server

9465b49's run finally reported the field, and the field named the problem:

    qwen2.5-1.5b-instruct-q4_k_m answered 'not-kept' after 14000 ms, working on 'D:\a\_temp\llama\llama-server.exe / WindowsTerminal' with 'D:\a\_temp\llama\llama-server.exe / WindowsTerminal' in front

`WindowBehind()` returns the first titled window of another program, and on this runner that was the model server's own
console - a console window titled with its executable path. So both models were shown a server console for a task about
a note, and typed into the terminal again.

Two things follow, and only the first is staged here:

1. The leg now starts the model server hidden, because a server with a console window is a window, and a person does not
   have one in the way. Staging the scene.
2. In the product, any console or utility window sitting above the note is a candidate for the same mistake, because
   `WindowBehind()` takes the first window it finds and says nothing. The app should say which window it is about to
   work on and let the person change it - the same "I will work on this one" already recorded above, and now with a
   second reason behind it.

### The verdict comes from what the app can see

The real-model run (7e47eea) ended with `answer=not-kept` while the note held "hello". The app was wrong about its own
outcome, and not because the model failed: the model typed the words, the words were there, and the app called the run
stuck because it was waiting for something the person never asked for.

Two causes, both now fixed:

1. **There was no evidence to judge by.** `GoalEvidence` only looked for a marker sentence ("when it has worked, ...").
   "Put the words "hello" into the note" has none, so the app had nothing to check and the model's opinion was the whole
   verdict. A goal that quotes the person's own words and says where to put them is now evidence the app can check: the
   quoted words, in a control the run changed. That is the person's content, not an inference.
2. **The words-arrived-after-the-last-save rule applied to tasks with no save.** The rule exists because a save that
   works clears the field it saved, so the words have to arrive *before* the press. On a task whose whole content is
   typing the words, there is no press, and the rule suppressed the verdict forever. It now applies only when the ask
   actually asked for something pressed - click, press, save, submit, send, tap.

And the model is told what the app can see. When the person's quoted words are on the screen, the next question carries
that as a fact ("the app can see the words the person quoted on the screen now: "hello""). The model repeated the same
typing three times because from where it stood nothing had changed; it had no way to know that what it wanted had
already happened.

What this does not change: when the app stops. The model still decides what to do next and still says when it is
finished; the repetition guard still stops a loop; nothing ends early on partial evidence. What changes is the verdict
and what the model is told. Three tests hold it: a task that only puts words somewhere finishes when the words are
there, a task that asks for a save after the words still waits for the save, and the model is told what the app sees.

### The model did not get better

824eed7's run, both models, the whole loop:

    real-model v1 | ... | model=qwen2.5-1.5b-instruct-q4_k_m | answer=kept | steps=1 | checks=2 | noted=yes | waitedMs=6500
    real-model v1 | ... | model=qwen2.5-3b-instruct-q4_k_m    | answer=kept | steps=1 | checks=2 | noted=yes | waitedMs=13500

An hour earlier, on the same task, 3B clicked a scrollbar three times and left the note empty. Nothing about 3B changed
between those two runs. What changed is that the app stopped asking it to guess: the app checks the outcome itself, and
when the words are on the screen it says so in the model's next turn. The model did not get better. The app stopped
making it guess.

That is the sentence to keep from this day, and it is the same sentence in every fault found today: the app knew which
window it had picked, knew the note held the words, knew where the skill came from, and did not say.

### The net reads more, and a control with nothing written on it is not pressed

The destructive-word net used to read one thing: a control's name. An icon-only Delete has no name, so the net had
nothing to match and the app would press it and call the result an accident. That gap is now closed twice over.

It reads everything a control says about itself - name, automation id, tooltip or help text, and class - because an
icon-only button usually says "Delete" in one of the others. `ElementTarget.HelpText` comes from UI Automation's
`HelpText`, falling back to `FullDescription`, and it is a reading rather than identity: it is never written into a
skill, the same way a control's value is not.

And when a control says nothing anywhere, the app does not guess. A click on a control with no name, no automation id and
no help text stops the run and asks the person, with its own reason (`ask-unknowncontrol`): "it stopped at a control with
nothing written on it, so it could not tell what pressing it does." The engine carries the reason code on the result, so
an Arabic window says the true sentence rather than the nearest one - "this changes something" was the nearest one, and
it would have been wrong.

The model is told too: a control's help text now appears in the list it chooses from, so a glyph with a tooltip is
something it can choose deliberately rather than a numbered box with no meaning.

Two limits remain and are written into `docs/DESTRUCTIVE-WORDS.md` rather than implied away: a control whose words are
innocent and whose effect is not ("Tidy up" deleting the file it tidied), and a destructive shortcut the model invents
where no control is named at all.

### A press the app cannot predict stops and asks

The limit that a words list cannot close, decided and built rather than left as a to-do. "Tidy up", "Sync", "Archive" are
honest descriptions of what a control is for; the danger is in the effect, and no list of dangerous words gets longer in a
useful way. Reversibility cannot close it either for the general case - the app cannot undo a network call, a delete
inside another program, or a message sent.

So the app asks, and asks only where the person is present to answer: the Ask view, while a model is choosing steps. A
click on a button, a menu command or a split button whose words are neither destructive nor known-safe stops the run with
its own reason (`ask-unpredictedeffect`) and waits. A kept skill on replay is not asked about: the person watched it work
and kept it, and an app that asks about everything it was told to do is an app people stop reading.

`AskOptions.SafeWords` is the other half of the words list - the presses whose effect is the run's own business. Matching
is by whole word, so "no" does not match "Notepad". The person's yes is remembered for the rest of that run only, so a
loop cannot ask the same question twice.

Two tests hold it: a button called "Tidy up" stops and asks; once the person says yes, the same press is clicked without
asking again. 435 tests pass, and the decision and its reasoning are in `docs/DESTRUCTIVE-WORDS.md` so the next person
does not re-open it by adding words to the list.

### The question names the control, and the app writes down what it could not decide

Two things the ask was missing, both about the person answering it rather than the app asking.

**The question says which control it is about.** `ask-unpredictedeffect` used to be the mechanism in a sentence - "a
control whose effect it cannot predict" - which tells a person nothing they can act on. The window now builds the sentence
from the control's own name: *it stopped at "Tidy up", because it cannot predict what pressing it does. Press it?* The
name is the target's own words, so it is marked as its own direction in the Arabic sentence and never translated. The
generic sentence stays as the fallback for the case where the control has no name at all - which is the unknown-control
stop, where there is nothing to name.

**What the app could not decide is written down.** `AskLedger` appends one line to `asks.log` in the person's own library
every time a run stops to ask: the time, the reason code, the control and what it says about itself, and the action. The
safe list is the half of the words list that says "the app knows what this press does"; it will be wrong for a while and
it will be wrong in the direction of asking too much. A list grown from imagination stays bad, and a list grown from what
the app actually asked about converges - this is the record it grows from. It is a list of the app's gaps, not of the
person's work.

The runner publishes it with the rest of the evidence, so the asks the runner's own legs produce are in the artifact.

### A stop and a question nobody had ever seen

The unpredictable-press rule, the named question and `asks.log` were built and unit-tested, and no run had ever produced
any of them. That is the difference between a thing I believe in and a thing I know, so the runner now produces one:

- a window with a single button on it, called "Tidy up", which is neither a dangerous word nor a word the app knows;
- a stub model that reads the app's own control list, finds that button by name, and asks to press it;
- and three things read back afterwards: the stop's reason, the sentence a person sees, and the line the app wrote in its
  own ledger.

The three assertions are about content, not existence. The reason must be `ask-unpredictedeffect`; the sentence must name
the control, because a question that does not say what it is about is one nobody can answer; and the ledger line must
carry the code, the control and the action - a line that says "asked" without them is a counter, not a record. The line
is copied next to the rest of the evidence so it is published with the run.

The negative prediction stays negative and stays written down: the safe list was not wrong yet, and the leg that presses
"Save note" is what proves it - true only until it is not, which is why it is here rather than in a message.

### The sentences a person reads, swept and held

Six sentences in the window asserted something that was not true of the moment they appeared. A sweep of every string
the app can put in front of a person - the 206 entries in the table, the sentences the engine builds by code, the tray
menu, the tray notification, the static markup - found them in two groups, and both are fixed.

**The five stops in the Ask view had two subjects wearing one word.** After the verdict prefix a person read "It was not
kept: it ran out of steps before it finished what you asked for" - the first "it" is the skill, the second the run. They
now name the run, and so does the promotion refusal that had the same hole. Arabic is untouched on purpose: the prefix
لم تُحفظ is feminine and takes the skill, every verb in the five bodies is masculine and takes the run, so the sentence
already distinguishes them. Editing five Arabic sentences to mirror an English fix would translate a mistake into a
language that does not have it. The run that carries it says, in the installed app: "It was not kept: a step of the run
went wrong, so it stopped there."

**The empty box claimed the quotes were required.** "Write what you want done, and name the words in quotes" asserted a
rule the app does not have: an ask without quoted words runs, it just cannot check itself. The installed window now says
"Write what you want me to do. If you put the exact words you want typed in quotes, I can check they came out right." -
read back from the page's own markup in the run.

**A save that fails says what Windows said.** The old sentence offered three causes the app cannot tell apart ("it may be
open in another program, read-only, or full"). `SaveFailure.Code` reads the one thing Windows named, and each has its own
sentence; when Windows names nothing the sentence says only that it could not be saved, and where. The leg that holds a
skill's file open and asks the window to rename it now reads the reason the app chose and the sentence for that reason,
and the installed Arabic window said: "لم يُحفظ ذلك: برنامج آخر يفتح ذلك الملف الآن." - the in-use sentence, for an in-use
failure. Seven tests hold the mapping, including that an IO failure with a reason nobody recognises claims nothing.

Three of the four were read on a screen, in two runs, and the third is the one a person meets by pointing Dastur at a
folder under Program Files or a drive mounted read-only: the check takes write permission off the library folder with a
deny rule for the account the app runs as, asks for the rename, and the installed Arabic window said "لم يُحفظ ذلك: رفض
ويندوز الإذن بالكتابة في مجلد المهارة." The rule comes off again before the shelf is cleaned up, so a failure cannot
leave a folder nobody can write to.

Both of those were read on a screen, in one run: the in-use sentence above, and the one for a failure Windows gives a
reason for that the app does not pass on. That case is produced honestly rather than approximated - the check deletes the
library folder under the window, which is what a pulled drive or a moved folder looks like, and the rename then meets
"path not found". The installed Arabic window said "لم يُحفظ ذلك، ولم يذكر ويندوز سبباً." - the sentence that claims
nothing, because Windows named nothing the app passes on. The Arabic sentence carries no path on purpose (a Latin folder
inside an Arabic line reorders the words around it), so the folder is asserted where it is claimed: on the English entry,
which has to carry it.

**The tray names the timetable.** "A timetable could not be put back" named nothing, in the one place a person has no
context to fill in. The headline now names the skill, or counts them, and keeps the old sentence only when there is
nothing to name. It is read on a screen: the check writes a schedule the app cannot read - a library a person edited, or
one written by an older Dastur - runs the same reconcile the window runs at startup, and the installed Arabic window
announced "تعذّرت إعادة موعد «إرسال التقرير» إلى ويندوز".

That run also caught what the sentence next to it was doing: the body under the Arabic headline was the engine's own
detail, in English - `"whenever it feels like it" is not a schedule this can read` - inside an Arabic notification, which
is the fault the tray class exists to end. The Arabic body now says what the person can do instead and the window keeps
the detail; the English one still carries it, because that is what an English reader wants and what a bug report should
quote. The leg fails if the Arabic body carries English, which is the assertion that would have caught it the first time.

**The rule now lives in the table.** Every entry carries one `// when:` line saying what is true when it renders, and
`scripts/check-string-notes.py` fails the build without it: 206 entries, 206 with a moment, 145 of them marked
`(inferred)` because the moment was written from the sentence rather than read from the site that renders it. A wrong
when-line is worse than a missing one - it reads as knowledge - so the guesses are visible and counted separately.

Nothing in this file is unproven now, and one sentence is asserted rather than seen. Every sentence a run can put in
front of a person has been read back from the installed app on the Windows runner, in the run named beside it, except
the disk-full sentence for a save: `SaveFailure.Code` maps a full disk from Windows' own error, seven tests hold the
mapping, and no run has shown the sentence on a screen.

That one is not closed from here, and the reason is worth writing down rather than leaving as "not done". A fixed-size
virtual disk mounted on the runner would produce *a* full-disk failure, but through the storage stack rather than a real
full volume, and the error the app receives may not be the same one a person's full disk produces - so the sentence
proved would be the sentence for the VHD's failure. If it is attempted, the thing to compare is the error code the app
receives, not the fact that the write failed. Until then this file says which sentences a person has seen and which a
test asserts, and that one is a test.

### The restore, measured

Six conditions break a window manager. Three of them are measured on the runner now, and the measurement changed what
the first fix was.

**A press that lands and nothing happens is recorded as `verified`.** A stub window with one button that writes a marker
and changes nothing else, a skill that presses it, and the only check a compiled click-only skill ever gets - that the
window is still open, which it is, because nothing changed. The run said `VERIFIED in 531 ms`. The same press with a
check that could fail - a file the button never writes - was recorded as `failed`. So the verdict is entirely the
assertion's, and a skill with no check that could have failed cannot disagree with itself. That is the definition of
success doing exactly what it says, and it is the fault behind every cell of the matrix that can report success while
doing nothing.

**A window wait told a person their program was not running while it was running.** A program that opens its window
after the 15 s bound was recorded as `failed` with code `program-not-running` and the sentence "Slow tool is not running,
so its window never appeared". The program was running - it was sleeping before it drew its window. `ExecuteWait` asked
`ProcessRunning(wait.Value)`, where the value is the *window title*, so it looked for a process called "Slow tool" and
found none. A false sentence, said confidently, of exactly the class the sentence sweep was about, found by measuring
instead of reading.

Fixed: a wait now asks about the program the skill launched, and where the skill launched nothing, about any word of the
window's title that names a running process. When the program is running the sentence says so - "«Slow tool» did not
appear within 15000 ms, and slow-tool is running. It may still be starting: wait a little longer, or check whether it has
hung" - and when nothing is running it keeps the sentence that was already true.

**The verdicts are a record, not a log line.** `docs/restore-verdicts.txt` holds one line per leg, and the installer run
compares each measured verdict against it: a verdict that moves without the file moving fails the run and names both. So
the fix landing is an event somebody acknowledges, and the recorded line becomes the regression guard for that condition
afterwards. A line is only written from a run whose preconditions passed and whose failure was not the runner's.

**A run now has three verdicts, and the third one is the honest one.** `verified` meant every step was done and no check
failed, which for a press, a click, a typed key or a typed word can both be true while the step did nothing. The verdict
is now `verified`, `failed` or `unverified`: the run did what it was told and cannot tell whether it worked, so it does not
claim it did. It is worked out when the run ends, from the skill, so a skill recorded before this existed is judged the
same way as one recorded after it. The rule for what counts as a check for a silent step is in `SilentSteps`, and the
part that matters is the one that was wrong before: **a window being on screen does not cover a press**, because the
window was there before the press.

What it changed, measured rather than assumed: the quiet-tool leg of the restore measurement - a press that lands and
changes nothing, with the window as its only check - is now recorded as `unverified` instead of `verified`.
`docs/restore-verdicts.txt` moved in the same commit, with the reason written next to it. The shelf card says
"Ran, nothing checked" in a dashed neutral pill, not the verified accent and not the failed red; the record says
"every step ran, and nothing here checks what "Go" did, so this run does not claim it worked"; and the tray says nothing,
because an unverified run did what it was told.

**The rate is the measure, not the verdict.** `docs/unverified-rate.txt` holds how many of the skills this repository
ships come out unverified - **0 of 2** as of this change, because the sample types a note and checks the text is there,
which is a check a press could change - and a test fails when the number moves, so a fall has to be the compiler learning
something rather than the bar being lowered.

**What the compiler still cannot synthesize, said plainly.** A press that closes its own window ought to be checkable
with `ElementGone`, and the assertion kind exists and asks the live screen at run time (proved in `VerdictTests`), but the
compiler does not add it: the recorder records no window closing, so a press followed by a different window coming
forward is indistinguishable from a press followed by the person switching windows. Synthesizing it from that would be a
check that fails on a correct run, which is worse than no check. Recording the window going away is the prerequisite, and
until then those skills stay unverified - which is the truth about them.

**The card line has been read, on a Windows machine, for both verdicts at once.** The installer run draws two cards on
one shelf - one for a run whose press nothing checked, one for a run whose check passed - and reads each card's word, the
class that colours it and the foot that counts what the skill holds. What it read:

- "a press nobody checked": pill `Ran, nothing checked`, class `pill unverified`, foot `0 steps · 0 assertions`.
- "a press with a check": pill `Verified`, class `pill verified`, foot `0 steps · 1 assertion`.

The two differ in word and in class, and the card that cannot say it worked says it holds no checks. Until this run the
card line was asserted and not seen: the mapping lives in the Windows-only project and the test suite runs on Linux, which
is exactly the gap that let the tray class go unread for as long as it did. The check compares class tokens, not
substrings, because "unverified" contains "verified" and a check that greps for one would pass on the other.

**A wait that looked a few times cannot say the window never appeared.** The back-off buys its saving by looking less
often, and what pays for it is a window that comes and goes between two looks. The wait then found nothing and said the
window never appeared - which it cannot know. Two sentences were wrong in that way and both are fixed: a wait that found
nothing now says how the looking was done ("was not on screen at any of the looks within 15000 ms, and slow-tool is
running (116 checks, the longest taking 5 ms, up to 250 ms apart)"), and a wait whose program is gone now says the program
is not running now rather than that its window never appeared, because a program that opened its window and closed again
is not running either.

A leg proves it: a stub shows its window for 150 ms, the skill waits five seconds first, and the wait then looks every
250 ms. The run fails if the app claims the window never appeared instead of saying how often it looked.

**What the poll change is worth, said as it measured.** The 15-second wait asks 209 times instead of 545, the window that
is already there is still noticed at the same moment (65 ms against 66 ms), and the CPU cost did not move - 453 ms on
both sides of the comparison, so the earlier reading of a CPU saving did not reproduce and is withdrawn. The claim that
survives is the ask count: 62 per cent fewer looks is 62 per cent fewer chances to disturb what is being watched or to be
throttled, and detection is unchanged and now measurable.

**The interval widens on evidence, not on the clock.** Looking often is only worth what it catches, so the wait stays at
25 ms while the program the skill launched is running and has not drawn its window - evidence that one is on its way -
and widens only when nothing is coming, or after five seconds of fast looking has bought nothing. That costs more checks
than the first version on the case that was measured, and it is the right trade: the saving came from widening on the
second a window was most likely to appear. Any interval still has a gap, so the end of this road is the window event
rather than a better interval; the order and the cost of that are written in NOTES.

**What the polled wait catches, measured.** A stub that shows its window and closes itself was built with three lifetimes -
50, 100 and 150 ms - and each run waited five seconds first, so the looking was in its slow phase. All three were MISSED,
and the record said so honestly each time: "blink-tool-50 is not running now, so its window is not on the screen ... It may
have opened and closed before this wait began (97 checks, the longest taking 5 ms, up to 250 ms apart)".

**Which phase those misses belong to.** All three are post-back-off, because the sweep waits five seconds before it starts
looking - the honest worst case, and not the same as "Dastur misses 50 ms windows". The first second polls every 25 ms and
would very likely catch one. So the fact is: a short window early in a run is caught, a short window after the back-off is
not, and the boundary is the back-off rather than the poll being uniformly too slow.

**How much that matters.** What blinks five seconds into a run is a splash, a transient tooltip, a passing notification.
What persists is a save dialog, a permission prompt, a UAC prompt, an error box - and the second kind is what this tool is
for, and it does not blink. So this is a real gap with a small practical surface: worth fixing on its merits next to the
recording offer and the panel trace, not ahead of them.

Read the numbers as what they are: an upper bound on the polled wait, not a property of the app. Dastur polls - 25 ms
through the first second, 25 ms while the launched program is running and has not drawn its window (up to five seconds),
then 100 ms, then 250 ms, with no event-based wait anywhere. The stub's own shown-to-timer overhead is inside every number,
the runner is shared, and the load of the earlier legs is not controlled. The answer is not a faster interval; it is the
event wait, and NOTES carries its order and its cost.

## The offer at the end of a recording

A taught skill replays unverified because nothing in it can tell whether the press did anything, and the card says so
honestly - but a label nobody can resolve is wallpaper. So at the moment a recording is kept, the window offers one
check, in the person's words, with two answers.

It is built and proved on the runner (`b47444a`, installer and strings both green). The sentence a person meets, read off
the page in that run:

    the text will be in Title when the run finishes      [Add the check] [Not now]

And when the screen the recording left already contradicts the check, the same sentence starts with "right now that is
not true: " - that prefix is the whole reason the offer is worth answering, and `scripts/check-offer-reach.py` fails if it
appears anywhere but on the wouldFail side of the one sentence that has it.

**What it fires on, and why it is not a patch over a weak compiler.** `SkillCompiler.DeriveAssertions` adds the window the
run ended in, and the text of the last typed step only, while that step's control is still the one on screen. An earlier
field may legitimately be gone by the end of a run - a dialog that closed, a panel that hid - so a check derived for it
would fail on a later run through no fault of the skill. That is over-assertion, and it is the kind that teaches a person
to ignore a red card. So the compiler stays conservative, and the offer asks: it fires on a recording that types into more
than one control, or types and then works in another window, or launches a program the compiler only covers with a window.
A single field in a single window has nothing left to offer and the app says nothing - which is the case the first proof
was written on, and why that proof was wrong rather than the app.

**A candidate is only what the run's own steps make true**: the text a step typed, and the program a launch started. A
press suggests nothing. The first version of this offered `ElementGone` for a press, so a recording that worked was told
"right now that is not true: Save note will be gone when the run finishes". An offer that invents a fault is worse than no
offer, because the fault is the reason the offer is worth answering.

**Three legs, all read off the page in one run:**

- *Add the check.* The skill runs before the offer is answered, so its verdict stands alone: `unverified`. The check is
  accepted, and the same skill replays `unverified` still - a check about the title field cannot cover the press it ends
  with. Break the accepted check on disk and the same run turns `failed`. The card reads "Ran, 2 checks passed, not
  everything checked" above "3 steps · 2 assertions": the word follows the skill, so it never says "nothing checked"
  beside a count of checks.
- *Not now.* Pressing it writes the decline into the skill (`declineOnFile 1`), and while the declined check still holds
  there is nothing on offer - `offersWhileHolding 0`. Change the field that check reads and the offer comes back with
  "would have failed" behind it. A declined check has no stored value to edit, so the break is made where the condition
  lives, on the screen, and the screen is put back as the run left it.
- *An answer nobody knows.* It writes no decision (`declinesAfterNonsense` equal to `declinesBeforeNonsense`), the window
  says "I could not record that answer: unknown answer: nonsense", and the question is still on screen to answer.

**Three rules came out of the three ways an answer was lost**, and each is now structural rather than remembered:

1. An answer the app does not know must never become one it does. The answers are an enum, parsed at one boundary, and
   the change itself is a switch in Core that throws for a member nobody wrote an arm for; a test walks the enum, so a
   fourth answer without an arm fails the suite rather than becoming a silence.
2. A state the app cannot represent is shown, not resolved into silence. Said out loud is not enough either: the request
   stays open, so a complaint never consumes the question.
3. The offer has one caller in the program and two named drawers on the page, and no timer reaches either. A nag is an
   absence no run can see, so it is asserted where it lives.

**What it does not do.** It does not cover the press. A taught skill that ends in a press stays unverified even after a
check is accepted, because the check is about the field and the press is still silent. The offer narrows what the app
cannot vouch for; it never makes the app claim more than it knows.

**Two harness faults it cost, both fixed:** the delete leg now retries a momentary lock on the library (the running
window saves the index while the CLI deletes, and the first run that reached it said "Access to the path is denied"), and
the Arabic panel leg now waits for the WebView2 runtime to end before starting its window instead of sleeping two seconds
and hoping - the second time that produced "pageLoaded false, stateMs 2" and was reported as a run that never finished.

## The panel says what happened, including when nothing ran

A refused run leaves no record in the history, so the panel kept showing the run before it - a skill that looks like it
worked when the last thing asked of it never started. The refusal used to live in one line at the top of the window, which
the next redraw replaces by design. It is now kept per skill, cleared the moment that skill runs, and said in the panel
above the verdict:

    Not run at 21:31:55: another run of it was going

Both languages; the Arabic is `لم تُشغَّل في ... : كانت نسخة أخرى منها تعمل` and is in the batch Bilal reviews. The time is
direction-isolated inside the Arabic line, because a bare timestamp in a right-to-left sentence is where a line breaks.

And an unverified run now says what it could not establish. The panel printed a reason only for a failure, so a run that
could not say it worked showed its verdict and nothing else - a window that looks like it has nothing more to say, when the
record holds the one fact a person can act on: which step nothing here checks. Read off the page in the run:

    every step ran, and nothing here checks what Title did, so this run does not claim it worked

So the three states read as three different things in the same place: failed says which check failed and why; refused says
the app was busy and nothing was touched; unverified says the steps ran and names the one nothing covers.

Both are proved on the page rather than in the table (`62e1087`, installer and strings green). The refused leg asks for a
run of its own four-second skill twice in a row, waits for the line to be drawn, reads it, and then puts the panel back on
the skill the run was about - the panel is shared state between legs, exactly like the library and the foreground window.

## When the model is the reason, the window says so

The Ask view used to have one sentence for every way a model can fail: "a step of the run went wrong, so it stopped there".
That sentence is about a step of a run, and in most of these cases there was no step - nothing was tried. A person reading
it goes looking at their task; the thing to look at is the model.

Now the window says which of four things happened, each with its own code and its own sentence in both languages:

- **ask-model-silent** - the model did not answer at all. "the model did not answer, so nothing was tried. Check that it is
  running, and that the address and the name in the two fields under the box are right."
- **ask-model-nocontrol** - it answered, and named a control that is not on this screen (or none at all). "the model asked
  for a control that is not on this screen, so nothing was done with that answer. The screen may have changed since the
  model was asked."
- **ask-model-ambiguous** - it named a control that more than one thing on this screen could be.
- **ask-model-unreadable** - it answered with something that cannot be read as an action at all.

Read off the page in the run that proved the second one:

    It was not kept: the model asked for a control that is not on this screen, so nothing was done with that answer.
    The screen may have changed since the model was asked.

**What it does not say, and will not.** The app knows what it looked for and what it saw. It does not know why the answer
does not match. A control that exists and is the wrong one is a failure the app cannot see - the answer was usable, the
screen accepted it, and the work that followed was the wrong work. That case has no code here, and the window does not
pretend to diagnose it: "the model was wrong" would be a guess wearing a diagnosis's clothes, and "the screen may have
changed" is the truth.

The failures are carried as a typed exception with its code, not classified by the words of a message: the first version
read the exception's text and put every case in one bucket the moment the wording changed. Three tests walk the three
codes, and two legs on the runner ask a model that does not answer and a stub that answers with a press on nothing, and read
the window's own words.

## Every step says what it used, and never says a secret

Under each step of a run the panel now says the control the step actually resolved - its kind, name, automation id, the
program and where it is on screen - and the value it used. One line per step, no score and no verdict: a person reading
it can see that a step went to the wrong field, which is the thing a run's own verdict cannot tell them. The same line
appears under a step of an ask.

The value is the dangerous half. A step that types into a field that takes a secret says how much it typed and nothing
else, and the value is not kept at all: the run's record holds the count and no value. The classification this needs did
not exist, so it was built first. `SecretValues.LooksSecret` reads the control's own name and automation id for
password, passcode, pin, token, secret, api key and the like, and a field that masks what is typed into it counts through
the platform's own answer, which the resolver carries on the element it found. Two signals and neither is a guess: it
deliberately does not look at the value and decide that it looks random.

**The count is itself a little information, and it stays on purpose.** The length is what lets a person see "it typed 20
characters into a field that takes 8", which is the diagnosis the line exists for. The value is the secret and the count
is the evidence.

Read off the page in the run that proved it:

    1 type into "Passcode" in Dastur.TestTarget ... found "Passcode" Edit in Dastur.TestTarget 256,407 240×23
      used "typed (hidden, 20 characters)" 83 ms

The proof drives it the way a person drives it: a skill types a known value into the test app's real passcode field, and
the check looks for that value in three places - the run's record, the page's own text, and the app's own report - and
requires the masked line to be there, so removing the masking fails the build instead of passing quietly.

**Two dead ends worth keeping.** The first version of this proof asked a model to type the secret. A model-driven answer
only says anything about the window in front when the model answers, and that is this app's own window, not the test
app's: the stub would have found no passcode field, the step would have been lost, and the leg would have passed by
measuring the wrong window. The second version did not open the window at all - its wait for the report slept in a loop
before `Application.Run`, so the message loop never started, nothing ran, nothing was written, and the job failed with
"the app never wrote its report" and no other clue. That wait is a timer now, the check writes the stage it reached
instead of hanging, and `check-no-blocking-wait.py` refuses that shape in `Program.cs` before the window starts.

## When the answer picked a control that was on the screen, and it was the wrong one

A run that ends without finishing now says which of two things happened, and both are built from facts the app has.

If every step that had a control resolved to one that was really on the screen, and the check the person's own words gave
did not pass, the window says both and names no cause: the check's own words for why it did not pass, and then that the
app cannot see which control the answer should have chosen, so it cannot tell whether the answer picked the wrong one or
the screen did something else. The code is `ask-ran-not-met`. If the ask named nothing the app can check there is no
second fact, so it says that instead - `ask-ran-unchecked`: every step ran, the words did not say how to tell it worked,
and the app cannot say whether these steps were what the person wanted. A message that admits it does not know is worth
more than one that guesses between two causes.

**What the separation rests on.** Two facts and nothing else: the control each step resolved, which the record already
holds per step from UI Automation (and now holds for the app's own rescue step too, which is where it typed), and the
check's own words about why it did not hold. **Where it is a judgement.** The cause. The app cannot see intent, so it
does not say the answer was wrong; a control that exists and is the wrong one looks exactly like a control that was
right and a screen that did something else. That sentence is the boundary, and it is deliberate.

The sentence quotes the check's words, and it cannot quote nothing: if those words are ever missing the window says the
app wrote no reason rather than printing a colon with nothing after it. The stop line also had to learn to call a
sentence built from the record rather than print it - it read the table's entry as text, so a function arrived in the
window as its own JavaScript.

**The case is proved in the tests, and the window is parked.** The decision is held by three deterministic tests in
`AskTests`: `ask-ran-not-met`, `ask-ran-unchecked`, and the case where the answer named a control that is not there at
all, which keeps its own code and is not swallowed by the new one. The runner leg that drove it through a real window is
parked after six red runs, every one of them the fixture and not the app, and the workflow carries all six with what the
screen actually did. The last run is the useful one: the step line worked on a real screen - "went to Help (MenuItem) in
notepad, used zzz" - and the run then ended lost because the next screen read offered no control, which is the app being
right again. Anyone who wants the window proved by hand can do it in a minute: ask, with a stub that answers with a
control that is on the screen and is the wrong one, and read the line under the step.

## The window behind Dastur was the installer's wizard

The ask works on the window the person was looking at before they opened Dastur. When Dastur is in front, that is the
window behind it - and on a machine where the app has just been installed, the window behind it is the installer's own
wizard, still open, titled in the language it was installed in. The ask adopted it and asked a model about a setup page.
It cost two pieces of work in one evening: the model-driven version of the secret proof found no passcode field on a
setup page, and the wrong-control leg could not find a control it could take, three runs running.

**This is a behaviour change, not a proof fix.** A window belonging to this program, by its own process id, or to the
installer, by the name its executable carries, is no longer a candidate for the window to work on - a program cannot
work on itself and its installer is itself one step removed. Nothing is matched by window title: a person's own window
titled with a word is still theirs, and a silent refusal is the same fault as a silent wrong choice. And when nothing is
left, the ask stops and says which window it needs rather than picking one: "There was no other window to work on: the
one in front was Dastur itself. Open the window you want me to work on, then ask again."

The measurement, from the runner rather than from argument: `workingSeen` was the installer's wizard on every run before
the change and has been the window behind Dastur on every run since.

## A push that changes nothing relevant starts no installer run at all

The installer job has a `paths:` filter - installer/**, src/**, samples/** - and a trigger-level filter means a push that
touches none of them starts no run, publishes no evidence, and is indistinguishable from a broken workflow. A docs-only
STATUS commit on main has no installer evidence for exactly this reason.

The decision, taken with main: keep the filter, because a full Windows build for a comment is waste, and make the skip
visible. That means the filter moves inside the workflow - every push starts a small job that reads what changed between
the push's before and after commits, the heavy job runs only when installer inputs changed, and a third small job
publishes "skipped: no installer inputs changed" to the evidence branch otherwise. And a release is built from a commit
whose installer job actually ran, which follows from the filter: a release follows a source change. That rule belongs in
the workflow's own comment so nobody later removes the filter to make main always green.

**The first run of the visible skip proved the point against itself.** GitHub refused the workflow file - "Invalid
workflow file ... (Line: 89, Col: 5): 'name' is already defined" - because an edit to the installer job's header left its
`name:` in place and added a second one. A rejected workflow is a red run with no jobs in it, no evidence, and nothing on
the evidence branch: from the branch it is indistinguishable from a push that never happened, which is the absence this
whole piece is about, one level up. `check-workflows.py` now refuses a mapping that defines a key twice and names both
lines; it was seen failing on the commit GitHub rejected and passing on the fix. PyYAML keeps the last value silently,
which is why a loader here said the file was fine.

**The skip path itself found two faults, and both were the same fault.** A docs-only push published `skipped` on the
evidence branch with the heavy jobs skipped - and the line said `why:` and then nothing, because the evidence job could
not read the deciding job's reason: a job can only read the outputs of a job it needs, and it did not need it. An empty
value in the one sentence written to remove an absence. The read-back also refused the root conclusion `skipped @ <sha>
(ref)` because its pattern knew only passed, failed and unknown, so a visible skip would have been a red run - the
absence again, in different clothes. The evidence job needs `changed` now, and the pattern and the publisher's note take
"skipped" as a result rather than a failure.

**What the deciding job costs.** Its first version cloned the whole history to diff a push against its parent: 3m 6s of
runner time on a push that changed one line of prose, paid on every docs commit to avoid a Windows build. That is a bad
trade, so it asks GitHub's compare endpoint instead - one API call, seconds, no workspace - and a comparison that cannot
be made builds the installer rather than skipping it, because the safe answer to "did anything change" when the question
cannot be answered is yes.

## The front door is checked, not described

The workflow says a release is built from a commit whose installer job actually ran, and until now nothing checked it.
The root of the evidence branch is what a stranger's download link points at, and it can be wrong in two ways that are
invisible from the download: it can name a commit whose run skipped - a real commit, a real word, no build behind it -
or name a commit whose run failed, with an older build left beside it.

`scripts/check-front-door.sh` reads the root's `INSTALLER.txt`, takes the commit it names, and requires that commit's own
record to say it passed and to hold the file the root names, byte for byte.

**And the first version invented a fault.** It also required the root's `conclusion.txt` to name the same commit, and that
file says how the *newest* run ended - which may be a docs-only push that built nothing and left the last real build at
the root, saying "skipped @ <newer commit>". Both sentences are true and about different things, so the check failed on
the first docs-only push to main after it landed, and main went red on a check that was wrong rather than on a fault. The
conclusion is still read and printed, because a reader wants both facts; it is no longer a condition. It runs in the publishing job on main and on a tag, which is where the root moves; on a
`checks/**` run it says there is no front door of its own to read rather than pretending to check one.

**Seen failing, three ways, against doctored copies of the branch.** A root naming the commit whose run skipped: "that
commit's installer run skipped - nothing it builds had changed, so no build of it was ever made and this file came from
somewhere else". A root naming a commit with no record: "the branch holds no runs/<sha>/run.json for it, so nothing says
that commit was ever built". A root naming a hash that is not the bytes beside it: both hashes, side by side. Against the
real root it passes and says which commit built the bytes it hands over.

## The promise, in one run, with a picture of every stage

Everything above proves one part of Dastur at a time. Nothing proved the parts are one thing: a task done by hand, kept
as a file, run with no model, surviving the application changing underneath it, and leaving the work where a person can
find it. `src/Dastur.Demo` does that in one run on a Windows runner and writes a report and a photograph of each stage.
It is one command - `dotnet run --project src/Dastur.Demo` - and it needs no key, no network and no model on the machine.

Measured on the runner at **497f04a**, in the `installer` job, step "The whole loop, once, with a picture of every
stage":

```
ok   1 teach: recorded 4 step(s) from real input
ok   2 compile: 4 steps and 3 check(s) written to demo-skill.json
ok   3 replay: verified in 417 ms with 0 model call(s)
ok   4 break: the updated application is on screen, Button "Save note" #save ... is not, and there is one control called "Store note"
ok   5 heal: healed and verified in 5747 ms: it lost Button "Save note" #save ... and found Button "Store note" #store ...
ok   6 outcome: the file the application wrote holds the words that were typed: "hello from the demo"
```

The three checks the compiler derived for the recording are `WindowPresent("Dastur Target")`,
`TextPresent("hello from the demo" on Edit "Body" ...)` and `FileExists("...\demo-target-output.txt")`. The skill is
3478 bytes on disk, and the two replays run that file rather than the object the recording produced.

**Stage 3's zero is credible because stage 5 in the same run makes the same counter move.** The same counter, counted
below every caller in `ModelPost.Send`, recorded 0 for the replay with the healer attached and 1 for the healed run;
the stand-in endpoint that answered the healer counted 1 as well. A zero on its own has two causes - nothing was
missing, or the counter could not have moved if it wanted to - and stage 5 is what tells them apart.

**Stage 4's assertion is the engine finding no control it would take as the one the recording named** ("nothing matched
Button "Save note" #save ..."), not the presence of the renamed one. Finding "Store note" is what makes that "none"
mean the application changed rather than the application is not there; a check that only asserted the renamed control
existed would pass on a screen where both buttons were present.

Stage 6 is the one that makes the rest mean anything: it reads the file the application wrote, at a path the demo set
for it, and compares it with a constant in the demo's own source. Nothing in that check comes from the skill's record,
so a skill that saved nothing and said it had would pass stages 3 and 5 and fail this one.

The healer in stage 5 is a stand-in endpoint the demo starts on `127.0.0.1`: a real request, over the network, through
the same sender, counted - but not thinking. A real model given the same candidate list may choose differently, which is
why its answer is a proposal the policy judges rather than an instruction. `docs/DEMO.md` says so, and says what it
would take to point the same run at a real model.

**The pictures were looked at, and they found two things the report could not.** In the updated build the status line
had moved to the bottom of the form and was cut off by the window's edge, so the picture of the healed run showed the
note typed and the button pressed and no "Saved to ..." anywhere: the run had done the job, and the photograph of it did
not show the application saying so. And stage 2's picture was byte for byte stage 1's, because compiling changes nothing
on the screen. Both are fixed - the status line sits at the bottom left with its words unchanged, and stage 2 photographs
the compiled skill in Notepad - and both were found by opening the files, not by reading the JSON.

## The panel that never drew a finished run: a check, and no cause yet

At 76cdbc1 the Arabic panel-after-run leg saw its run finish verified at 00:48:25 and then sat at
`captureStage "waiting for the run's record"` until its 240-second budget expired. The same leg passed at 65c67c9 with
the same application code, so it is intermittent - and an intermittent fault that only a CI leg can see is one nobody
can work on.

**Two candidate causes were ruled out by reading, not by argument.** A record under another id cannot happen on this
path: the run loads the skill by the id in the message, throws if it is absent, and names the history file from that
same id. A missing record after a finished run cannot happen either: the recorder writes unless the app has given up on
the run, and `LastRunEvent` is set from the result, so "finished as verified" proves the append ran.

What is left is a third thing: the wait the panel sits in is bounded at 120 seconds inside a 240-second budget, so a
stage still saying "waiting for the run's record" when the timer fires means a bounded loop never came back - the
continuation never reached the window's thread, or the await was abandoned while its stage string stayed put.

**Three markers, written where they happen rather than worked out afterwards.** The give-up report now carries the id
the wait was for with the times it began and ended, a flag set the instant the wait returns, a flag set when it came
back by running out of time, and the ids the history actually held or the reason it could not be read. A returned
wait and a wait that never returned are different lines; before this they were the same sentence.

**The leg is a test now.** `PanelAfterRunTests` starts the real window the way the leg starts it, writes one skill of
its own into a library of its own, and holds the claim rather than a mechanism: a run that finishes must end with the
panel showing the record, not with the capture giving up and not with a wait that never came back. When it fails it
prints the app's own report, markers included.

**It has passed twice on this code and it has not caught the fault.** At 1f69499 and at 762cd72 it finished in 38
seconds with `pageLoaded` true, `captureStage "the decision line is drawn"`, `panelRunStatus "verified"`, and the run
itself "finished as verified". So the fault has not been seen since the markers went in. That is not the same as the
fault being gone: the evidence that it happens at all is still the Arabic leg on 76cdbc1, and the next occurrence will
name its cause instead of leaving three candidates.

## The wrong control, on a window this repository owns

A model that picks a control which is on the screen and is the wrong one is the case the product's safety rests on: the
run must not report the person's task as done, must not name a cause it cannot know, and must not leave the wrong thing
changed. A leg in the installer workflow was written to prove it and went red six times, every one of them the fixture
guessing at a screen it did not own - a setup wizard instead of Notepad, a terminal instead of an editor, a control list
parsed with a pattern a real screen does not match. Six runs, no evidence about the app.

**The seventh attempt is not a seventh leg.** It is `WrongControlTests`, on the test target: the goal names the body
field, the answer types the person's words into the passcode field - a control that exists, is reachable, and is the
wrong one - and never gets better, which is what a model that has picked wrong and is sure about it looks like. The
passcode field masks what it holds, so the words are not on the screen afterwards either.

**The first run of it found a fault.** The app did not call the run done - that half of the claim held - and then it
said, reading the field back:

```
the words are not in "Passcode" in Dastur.TestTarget after typing them, so I stopped rather than
carry on: the field holds "Access denied"
```

`Access denied` is the platform refusing to return the content of a field that masks what it holds. Quoting the refusal
as the field's content is a fact about the read presented as a fact about the field, in the one place a person is
reading what their secret field holds. Fixed: the app now says the words went in and that it cannot confirm they are
there, and stops rather than carrying on as though it had. The ending is otherwise unchanged.

The rule is held twice: by the window test, and by an engine test whose fake resolver can say a field is unreadable and
is a password field, so the sentence is checked for what it may and may not quote. 495 tests pass.

Measured at efa1e2a on the runner: the run types into the wrong field, is not Done, says it cannot confirm, leaves the
body field empty and writes no file. The three engine tests that hold the decision - `ask-ran-not-met`,
`ask-ran-unchecked`, and a control that is not there keeping `ask-model-nocontrol` - still pass, so the leg stays parked
and the claim is held where it can be seen.

**Next: the model-quality question.** Two small models keeping a one-step answer in 7 and 13.5 seconds is the easy case;
the case a person notices is a longer instruction, or one where the model has to choose between two similar controls.

## The live model leg: two fields, so a wrong answer is visible as which field got which words

The live leg asked a real model to `put the words "hello" into the note`, on a Notepad, and read the note back for the
word `hello`. One field, one set of words: the only wrong answers that case can produce are "the words are there" and
"the words are not there", and the second one is the same sentence whatever the model actually did. It cannot see a run
that put the right words in the wrong place, because there is no other place.

The leg works on this repository's own test window now - a Title field and a Body field - and the goal names both:
`put "hello" in the Title field and "from the demo" in the Body field`. The app reads both fields back out of the
window and compares them (`FieldReadbackCheck`, in the engine, with its own tests), and the report carries a verdict per
field: `right`, `swapped`, `both-in-one-field`, `wrong-words`, or `no-such-field`. The failure names the fields and the
words:

```
the two sets of words are in each other's field: Title holds "from the demo", Body holds "hello"
  - asked for Title = "hello", Body = "from the demo"
both sets of words went into Title and Body was left empty: Title holds "hello from the demo", Body holds ""
  - asked for Title = "hello", Body = "from the demo"
```

and the line that says what happened is printed on a green run too, so the right case is visible rather than assumed:

```
Title asked for "hello", holds "hello" (right) | Body asked for "from the demo", holds "from the demo" (right)
```

The one-field case is not asked of a live model any more. It is a stub test
(`A_one_step_answer_that_types_the_words_and_presses_save_is_done_and_the_file_holds_them`), because a live model costs
a model load and a run to say the same thing every time, and because one field cannot discriminate: what the live leg is
for is the answer a one-field case cannot grade.

What this proves is about the app: a real model answered, the app carried out what it said, and both fields hold the
words they were asked for. What the model chose is printed rather than required - a small model filling the right fields
by a route nobody would have written is a fact about the model, and that fact is why the leg exists. What it does require
is that a run the app calls finished left both fields right.

**The first run of it was red, and both faults were worth having.**

The check's own fault: `Body=from the demo` reached the app as `Body=from`. `Start-Process` joins its arguments with
spaces and quotes none of them, so a value with a space in it arrives as two arguments and the leg graded the window
against half the words it had asked for. The run said

```
Title asked for "hello", holds "hello" (right) | Body asked for "from", holds "from the demo" (right)
```

and that second `(right)` was the check congratulating the app for words it never asked for. Fixed: the fields come from
a file now, one `Name=words` per line, so nothing about the value depends on how a shell joins arguments.

The leg's other fault was about what it is allowed to be red about. `qwen2.5-1.5b` typed into Body, then Title, then
Title again, then Body - four steps, three of them kept - and both fields ended right by the last write rather than by
any plan; `qwen2.5-3b` typed `hello` into Title, then clicked Body three times, and stopped as `not-kept` with Body
empty. The leg failed the job on that second model. That was the leg being wrong: a model that does not finish is a fact
about the model, and this leg's claim is about the app. It now fails only when the app says the run finished and the
fields are wrong - the app claiming something untrue - and prints the fields line either way, saying which it is.

What the first run did establish is the app's half: with a real model on the machine, the app carried out a two-field
answer, read both fields back out of the window, and graded each one separately.

**Measured, at 6384773, on the installer runner.** The two lines the leg exists to print, from the run's own record:

```
the two fields, read back from the window: Title asked for "hello", holds "hello" (right)
  | Body asked for "from the demo", holds "from the demo" (right)
qwen2.5-1.5b-instruct-q4_k_m put each set of words in the field it was asked for, and both were read back from the window
```

`qwen2.5-1.5b` worked the two fields out and filled them - 2 steps, both fields right, 28 seconds - and the app kept it.
`qwen2.5-3b` typed `hello` into Title, then clicked Body three times without anything changing, and the app stopped it as
`not-kept`; the leg printed what the fields held and said it was a fact about the model, not about the app, which is what
that run is for:

```
Title asked for "hello", holds "hello" (right) | Body asked for "from the demo", holds "" (wrong-words)
```

So the discrimination is on the record in both directions: a run that put each set of words in the field it was asked
for, and a run that did not, each named by field. The installer job took 27 minutes with both models on it - 1.5b
answering in 28 s and 3b in 113 s, after the model download the cache now keeps - and no timeout was raised for it.

## "Nothing visible changed" now says which control and what it holds

The two-field leg's second model did something worth keeping: it typed `hello` into Title, then clicked Body three
times, and never typed the second set of words. The app stopped it as `ask-stuck` - the repetition guard doing its job -
but the model had been told, after each click, only this:

```
the screen now shows: nothing visible changed
```

which is true and useless. A model given that has nothing to act on, so it does the thing that produced it. The app can
see which control the last step was aimed at and what that control holds now, so that is what it says instead:

```
the screen now shows: nothing visible changed - the step before was aimed at "Body", and it still holds nothing
```

The fact is still the screen's: the field's own name and its own content, read by the observer. Nothing is decided for
the person - the app does not type the words into a field it picked from two, which is what the one-field rescue does and
what two fields must not do. It says what it sees, and the model decides.

Held by four engine tests: the empty field, the field with words in it, a control that is no longer on the screen (said
to be gone rather than reported as empty), and a step that was not aimed at a control at all (nothing added, rather than
an invented field).

**Measured, at 47b6a2b.** The 3b did the same thing again: typed `hello` into Title, clicked Body, and stopped as
`not-kept` with Body empty - so the sentence naming the field and saying it still holds nothing did not change what this
model did. That is a fact about the model, not about the sentence, and the leg prints it as one:

```
qwen2.5-3b-instruct-q4_k_m's run ended 'not-kept' and did not leave both fields right, which is a fact about the model
  and not about the app: Title asked for "hello", holds "hello" (right) | Body asked for "from the demo", holds ""
qwen2.5-1.5b-instruct-q4_k_m put each set of words in the field it was asked for ... (28 s)
```

What the change is worth, then, is not established by this run: a 1.5b that already fills both fields did not need it,
and a 3b that repeats a click did not use it. The sentence stays because it is true and it is the screen's own fact, and
because the alternative - telling a model only that nothing changed - is a dead end by construction. What would make it
worth more is a model that repeats a no-op and then changes course when told what the no-op was aimed at; this run did
not produce one, and the record says so rather than implying the sentence fixed anything.

**The first run of this change was red, in a leg that comes before it.** The Arabic panel leg gave up after 240 seconds
waiting for the run's record, and the record it left says the run itself had finished and verified 30 ms after the wait
began:

```
"gaveUpOn":"the run and the panel under it","captureStage":"waiting for the run's record",
"panelWaitSkillId":"panel-check","panelWaitBegan":"16:49:53.970","panelWaitEnded":"",
"panelWaitReturned":false,"panelWaitExpired":false,"lastRunEvent":"finished as verified at 16:49:54",
"foreground":"Untitled - Notepad"
```

The two runs before it reached `captureStage: the decision line is drawn` on the same leg, and nothing in this change
touches that path - the sentence this change adds is read only by an Ask run, and that leg runs a skill. So the same tree
is being run again to tell a flake from a fault before anything is changed for it. What would make it a fault is a second
run stopping in the same place with the same markers: a wait that begins before the record is written and never sees it
is a defect in the wait, not in the leg.

## The wait for a run's record now says which of its three endings it was

The Arabic panel leg's 240-second give-up reported this about its wait:

```
panelWaitBegan 16:49:53.970, panelWaitEnded "", panelWaitReturned false, panelWaitExpired false
lastRunEvent: finished as verified at 16:49:54
```

Three flags, all false, and a run that had finished 30 ms after the wait began. That report cannot tell the three ways a
wait can end apart, so the next reader has to guess - and the guess the report invites is a race, which is not what the
code does: the wait is not a wake, it is a read of the history file every 200 ms for up to 120 seconds
(`RunRecordWait`). A poll cannot lose a completion; it can only stop running.

So the wait is now one thing with three named endings, in the engine, with its own tests:

- **found**: the record is there, with how many looks it took and how long.
- **expired**: the time ran out, with the look count and "no record yet" as what the last look saw.
- **could not read**: the read itself threw. That is not an expiry and is not folded into one, because "the app cannot
  see" and "the run never wrote" look identical from outside and mean opposite things.

It reads before it sleeps, on the first look as on every later one, so a record written between the wait starting and its
first sleep is found by the first read. The test that holds that is written to pass only if the order is right: the first
read returns nothing, the record exists before the first sleep, and the second look has to find it.

The report now carries `panelWaitPolls`, `panelWaitError` and one sentence, `panelWaitSaid`, and the panel leg's failure
message prints all three. That makes the next red diagnostic rather than another guess:

- `0 look(s)` in a give-up means the wait never ran at all - the continuation was lost, and the fault is above the wait.
- a look count with `could not read` means the app could not see the history, and the fault is the reader.
- a look count with `the time ran out` means the run genuinely did not write within two minutes, and the fault is the run.

**Not yet measured.** The run that would show which of the three this was is the one at the commit this landed from. A
green re-run of the same tree does not close it: the panel leg passed twice before this red on the same code path, so a
green now would say the case did not hit, not that it cannot.

**How many chances it has had since, counted rather than remembered.** From 47b6a2b to f0a5ac8 there were **17** runs of
`build.yml` (GitHub's own `total_count` for that workflow from that timestamp). The panel test passed in **13** of them:
the 12 whose record job was green - a green record job runs the whole Windows set - plus `c60b026`, whose record job was
red on `FocusAfterClickTests` while this test passed in the same log at 38 s. The last green of it is `f0a5ac8`, record
job, 2027-01-02T11:08:47Z, 39 s. The surviving records agree: all nine on `ci-evidence` carry the line as passed, 37-40 s.

**Three of those runs are named as unreadable rather than counted as green.** `1e2eec0`, `959cee3` and `52cb5f9` - the
terminal-watch work - each had a red record job and no surviving log: the evidence branch keeps the newest five plus the
records this document cites, and GitHub's job-log endpoint answers 403 without a token. Which test failed in those three
is not in any evidence I can read, so it is not guessed at here.

What this does not establish is that the diagnostic works. Thirteen chances without a recurrence says the case did not
hit; it does not say the report would name the ending when it does. That is the next thing done with it, and it is not
closed by another green.

## Does a click on a field put the keyboard there? A test with no model in it

The two-field leg's 3b typed into Title, then clicked Body and never typed into it, and that was being read as a model
repeating a click. It is equally consistent with the click landing and Body not taking the focus, or taking it and losing
it before a keystroke - and those would be the app's faults, with the model blamed for something it cannot do.

`FocusAfterClickTests` asks it directly, on the runner, with no model: it starts the test target, clicks Body through the
same resolver a run uses, reads which element Windows says has the keyboard, sends one keystroke, and reads the field
back. A failure names the element that really had the keyboard and its process id, so the next reader is not left to
guess between "the app cannot focus" and "something else took it".

Its second test is the control: the same thing on Title, which proves a keystroke sent this way lands in this harness at
all. Without it, a failure in the first test would be as likely to be the harness as the app.

**Measured at c60b026, and it was the app.** The first run of these two tests was red on the Body one and green on the
Title control, and the failure named exactly what had the keyboard:

```
after clicking Body the keyboard is in 'Title' (Edit) of process 8440
the target is process 8440
the click on Body left the keyboard in 'Title' ... so a keystroke after that click would not have gone into Body
```

Same window, same process, wrong field: the click on Body did nothing to the keyboard at all. The control test passed -
click Title, the keyboard is in Title, one keystroke, Title holds `yo` - so the harness could see a click and a keystroke
land, and the only thing that failed was the click on the second field. The cause is in `UiaResolver.Invoke`: it used the
UI Automation Invoke pattern, or the legacy default action, for everything. A button answers that; a text field does not,
and the call returns without moving the caret. So a model that clicked Body and stopped was reading a screen where
nothing had happened, and the app had told it the step "went to Body".

Fixed: a click on a field - `Edit`, `Document`, `ComboBox` - is now a real mouse click at its middle, and then the app
reads the keyboard back and only says the click worked if the keyboard is on that field. A click that leaves the keyboard
somewhere else says so, naming where it went, instead of reporting a step that did nothing.

That also settles the model question: the 3b clicked Body, the keyboard stayed in Title, and the app recorded a step that
had gone to Body. The model was blamed for the app's silence.

Confirmed at eda8f77, on the same two tests and the same runner:

```
after clicking Body the keyboard is in 'Body' (Edit) of process 6904
after one keystroke, Body holds 'hi'
```

and the rest of the Windows suite still passes - 35 of 35, with the logic job and the replay job green - so nothing else
depended on a click on a field doing nothing.

## The 3b repeats the click even when the click works

The click fix changed what the app does, so the two-field leg was run again on it (installer green at eda8f77). The 3b
did the same thing:

```
what qwen2.5-3b chose: 1 type "hello" into "Title" ... 2 click "Body" ... (and clicked it again)
the two fields, read back: Title holds "hello" (right) | Body holds "" (wrong-words)
```

So the question the focus tests opened is answered, and the answer is the model. A click on Body now puts the keyboard
in Body - the focus test proves that on the same runner - and the model was told, after each click, that the step was
aimed at Body and that Body still holds nothing. It clicked again anyway. What was the app's fault was reporting a step
that went to a field the keyboard never reached; that is fixed. What remains is a 1.5b that fills both fields in 28
seconds and a 3b that does not, on the same screen, with the same sentence available to both.

The 1.5b's line, from the same run:

```
Title asked for "hello", holds "hello" (right) | Body asked for "from the demo", holds "from the demo" (right)
```

## A goal that quotes two sets of words now says so before the first step

Everything the app has said to a model about a two-field screen so far has been said after the fact: the control list
shows what each field holds, and after a no-op step the app says which control was aimed at and what it holds now. Both
are true and both arrive late. The goal itself already holds the answer to "how many things am I being asked to do" - a
goal that quotes two sets of words is a goal about two things - so the instruction says it before the first step:

```
The person's words come in 2 parts: "hello", "from the demo".
There are 2 fields on this screen. Each part belongs in a field of its own, and a field that still holds
nothing is one that has not been filled yet - the run is not finished while a part of the person's words is
nowhere on the screen.
```

It counts what the goal quoted and what the screen has, and stops there: which part belongs in which field is the model's
judgement and the person's task, and the app does not decide it. Three engine tests hold the line and its two silences -
one part on a two-field screen says nothing, and two parts on a one-field screen says nothing either, because there is
nowhere to put them.

**Measured at 3ee9310, and it did not change the answer either.** Same leg, same two models, same two fields, and the
sentence present before the first step:

```
qwen2.5-1.5b: both fields right, 2 steps, 30 s
qwen2.5-3b:   1 type "hello" into "Title", 2 click "Body", and clicked it again - not-kept, 121 s
              the two fields, read back: Title holds "hello" (right) | Body holds "" (wrong-words)
```

So the 3b has now been given the same fact twice, in two places, and has done the same thing both times: told before it
started that the goal holds two parts and that an empty field is an unfilled one, and told after each click which field
the click was aimed at and that it still held nothing. That is two independent measurements of the same conclusion, and
the conclusion is the model. The sentence stays - it is true, it is the goal's own count, and a model that can use it
should have it - but it is not credited with a result it did not produce.

What this does establish about the app: the instruction is built from the goal and the screen and is delivered before
the first step, which is what three engine tests and this run together show.

## The watch, turned on from a terminal

STATUS has said since the watch landed that the command line's own way in - `dastur observe --on` - was reachable and
unproven: every run of the watch went through the window's switch. That is the gap a person meets if they turn it on the
way the command's own message tells them to, so it is now proved the same way the window's switch is: by running it.

`ObserveCliTests` starts the real executable in a process, waits for it to say it is watching, does the same short task
three times in the test window with real clicks, requires a suggestion to appear on disk naming the task and seen three
times, and then stops it with the hotkey the command named and requires the process to end.

Two things had to be true for that to be honest rather than a demo. The pause that ends one task was 90 seconds, which is
right for a person and impossible for a check, so the command takes `--gap-ms` for the same reason the window has a
setting: the number that decides where one task ends is not a special case for a check. And the suggestion is read from
the file the command wrote, not from what it printed, because a line saying a suggestion was made is the app's word for
it.

**Measured at b5441cb, and the test found a fault on the way.** The command line now says this on the runner, verbatim
from the test's own output:

```
the command line said: watching. It will offer a skill the third time you do the same task. Ctrl+Alt+Q stops it.
round 1 of the task done
round 2 of the task done
round 3 of the task done
the suggestion: Save note - you did this 3 times, and only value4, value5, value6 changed (seen 3)
```

The fault it found was not in the test. The command had been watching, had seen the task three times, and printed its
offer - but only at the moment it was stopped, because the segmenter ends a task only when the next event arrives. The
window has an idle timer for exactly this, from the piece that made "a task ends when the person stops" true, and the
command line never got one. So a person who turned the watch on from a terminal, did their task three times and stopped
was offered nothing, which is the case the feature exists for.

Fixed: `SessionSegmenter.Idle()` ends the task when the gap has passed with no new event, on the recorder's own clock,
and the command line asks it every turn of its loop the way the window's timer does. Three engine tests hold the rule.
The Windows suite is 36 of 36 and the engine 517, both green at b5441cb.

## A window that moved: the ledger said two different things, so a window was moved

Two documents in this repository disagreed about the same fact. The limits above say geometry "does not yet store a
per-control anchor relative to its window, so a moved window falls to the description rule". `docs/ALGORITHM.md` says the
anchor is recorded and used, that rule 1 acts on it at 0.97 when the window moved and the control did not, and that the
Windows run showing it "is in flight, so treat it as built and not yet measured".

The code is not ambiguous: `SkillCompiler` stores `AnchorX`/`AnchorY` as the control's position inside its window, and
the geometry rule acts on them. What has never happened is the measurement on a real window - the engine's own test uses
a fake screen, and the app's `--selfwindowmoved` mode is not driven by any leg.

So `MovedWindowTests` moves a window: it records where the test target's Save button is and where its window is, builds
the skill the compiler would have built there - the button's recorded position plus its anchor - moves the window by
-120,-90, and runs it through the same engine a person's skill goes through. It requires the decision to be `geometry` at
`window-moved`, the sentence to say the window moved, the anchor to be the one recorded, and the file to exist
afterwards, because a click that lands somewhere else writes nothing.

**Measured at eb2945d, and the limits above were wrong.** The run, verbatim from the test's own output:

```
the window is at 232,200 and the button at 256,443, which is 24,243 inside it
after the move the window is at 112,110
step 0: invoke Button "Save note" #save in Dastur.TestTarget -> ok in 79 ms (invoked)
the decision: rule geometry at 0.97, kind window-moved: Button "Save note" #save in Dastur.TestTarget is 24,243
  inside its window, which is now at 112,110 on 1024x768 at 1x: the window moved, the control did not
```

So the anchor is stored, the geometry rule acts on it at 0.97, and a window that moved 120 left and 90 up is still worked
on by a skill recorded before the move. **Retracted**, in the words it was written: "geometry compares the recorded screen
size and DPI but does not yet store a per-control anchor relative to its window, so a moved window falls to the
description rule". It stores it, it uses it, and the description rule is not what a moved window falls to. `ALGORITHM.md`
was right, and its "in flight, so treat it as built and not yet measured" is now a measurement - the numbers above are in
it. The Windows suite is 37 of 37.

## A green that could not have been red

Main was green at 1fd3d2f and one engine test inside it had failed. The record says so plainly, in the logic job's own
log:

```
Total tests: 517
     Passed: 516
     Failed: 1
  Failed Dastur.Core.Tests.ModelTrafficTests.A_run_that_asks_nothing_records_zero [65 ms]
   Assert.Equal() Failure: Values differ
Expected: 0
Actual:   1
```

The job reported success because every step in it pipes its output into the evidence file:

```
run: dotnet test ... 2>&1 | tee -a "$RUNNER_TEMP/logic.txt"
```

and a pipeline's exit status is the last command's, which is `tee`. `tee` succeeds whether the tests do or not, so a
failing engine test could not fail the job. The Windows jobs in the same workflow get this right - they capture
`$LASTEXITCODE` and exit with it - and the Linux job, which is the one that runs on every push, did not.

Fixed: the logic job runs its steps under `bash --noprofile --norc -eo pipefail`, so the pipeline's status is the test
runner's. The same green now has to mean 517 of 517.

The failing test was itself worth having. `ModelTraffic.Sent` is one counter for the whole process and a run's model calls
are the difference across it, so a request from a *different* test landing inside the run's window makes a run that asked
nothing report one call. xUnit runs test classes in parallel by default. `ModelTrafficTests` and `AskModelTests` - the
tests that read the counter and the tests that move it - share a collection now, so they run one after the other.

**Measured at 28d2fa6, and the gate closed.** A test that fails on purpose was pushed, and the logic job went red naming
it - job `engine logic (linux)`, step `Engine tests`:

```
[xUnit.net 00:00:00.32]     Dastur.Core.Tests.DeliberateFailureTests.This_test_fails_on_purpose_to_prove_the_logic_job_can_fail [FAIL]
  Failed Dastur.Core.Tests.DeliberateFailureTests.This_test_fails_on_purpose_to_prove_the_logic_job_can_fail [1 ms]
```

and the job's record says `"logic": "failure"` beside `"record": "success"` and `"replayElsewhere": "success"`, so it was
the gate and not the runner. The record outlives the machine that produced it, on the evidence branch:

https://github.com/Bilalmesk/dastur/blob/ci-evidence/runs/28d2fa6fd991b06eef7f2c4126206f7e58455c66/artifacts_logic-evidence_logic.txt

The commit that carried the failing test is not in main's history - it existed only on the branch this landed from, which
is deleted - and the record above is what remains of it, cited here by path so the retention rule keeps it.

**The sweep, as a count rather than a reassurance.** `scripts/check-step-status.py` walks every workflow and now runs in
`scripts/land.sh`. On the tree it landed with: 5 workflow(s), 29 job(s), 74 step(s); 24 command(s) piped into something
that formats them; 23 of those look at the status of the command rather than of the pipe; 0 bash steps left whose status
is the formatter's. It reports 5 `continue-on-error` and 6 `|| true` occurrences rather than failing on them - the four
`continue-on-error` on artifact downloads and the six `|| true` on evidence plumbing are deliberate, and a check that
failed on those would be switched off within a week. One of the five is not like the others and is named here rather than
fixed quietly: `model.yml`'s whole-loop step has `continue-on-error: true`, so a real model failing that step cannot fail
its job either. That is the same shape as the fault this piece fixed, and it is the next thing to look at.

## The model job, split: the names it must run are blocking, and the model's score is published

The last section ended by naming `model.yml`'s whole-loop step as the one place the sweep found where a step's failure
is swallowed on purpose. It is deliberate, and it was also the whole job: every step that could fail on a bad model day
was allowed to, so the job could not fail at all, and a model day that went badly and a job that tested nothing looked the
same from outside.

The split is the deterministic half from the model's half.

- **What must run is blocking.** `scripts/model-floor.txt` holds four names, each with the reason it is in the list, and a
  comment saying what may not be done to it: the floor is not lowered to make a red go away. `scripts/check-model-names.py`
  reads the loop's own log, fails naming any test in the list that did not run, and prints how many ran and how many
  passed. A step, `The tests this job exists to run did run`, runs it and exits its code - so a filter that stopped
  matching, a class renamed, or a build that skipped them reds the job, and a model misbehaving cannot.
- **What the model did is published, not judged.** The loop step keeps `continue-on-error`, so a bad model day cannot red
  main. The evidence file carries `loopLegs`, `loopRan` and `loopPassed`, and when nothing passed it adds one line saying
  so and how many runs in a row have passed none - read from the kept records newest first, because a number that goes to
  zero for a week is a job that has stopped testing anything.

The floor is on names that ran, not on names that passed: a count of four is satisfied by any four tests, and the day a
filter stopped matching one of them, a count would not say which.

**Measured at `b3a644a`:** the job passed, `realModel: success`, and the names step passed with all four names in the log.
The same record showed the first version of the composer publishing **0 ran, 0 passed** while the three legs' logs beside
it each said 4 ran and 3 passed - it globbed `artifacts/*model-loop.txt`, and every leg of the matrix downloads into its
own folder, so the glob matched no file and both numbers fell back to zero. A wrong number is worse than no number: it
reads as a model that did nothing rather than as a reader that found nothing.

**Measured at `901a82c`:** `loopLegs: 3`, `loopRan: 12`, `loopPassed: 8`.

https://github.com/Bilalmesk/dastur/blob/ci-model-evidence/runs/901a82c9871a0bbce882f3d1d62529f8050f7404/summary.json

Two more faults were in the same block and are written down rather than fixed quietly: the streak of runs that passed
nothing was counted in the order git lists paths, which is sha order and not the order the runs happened, so it would have
counted an arbitrary five; and the object was built by hand and carried `realModel` twice, which a reader resolves
silently by taking the last one. It is built with `jq` now, so it cannot have a duplicate key.

**What this does not establish.** The names check has been seen passing on a run and failing on a fixture log that omits
two names - it names both, with their reasons - but no run has yet had a name go missing from the log. Until one does,
the floor is a rule with one ending proved.

## The panel's report now names which of the three endings its wait hit, and each one has been made to happen

The section above described an instrument: three named endings, a look count, the error when the read threw, and one
sentence saying which it was. What it described was not in the report. The window computed all of it and the report wrote
five markers, on the give-up path only, so a green run said nothing at all about its wait and a red one still needed a
reader to combine two booleans to name the ending. That claim was mine and it was wrong until this piece.

One method on the window now produces those fields and both reports use it - the give-up report and the ordinary one -
and a capture that never waited carries none of them rather than fields that read as zero. The test prints the id it
waited for, the look count and the sentence, and asserts the sentence is there and says `found` on a green run: a panel
that draws but cannot say how its wait ended is the report that cost a day of guessing.

Then each ending was made to happen on purpose, one run each, on a branch of its own that is deleted now - these records
are what remains of it, cited by path so the retention rule keeps them.

**found.** A green run of the wiring itself, `f2fe642`:

```
the wait for the record: returned=true expired=false began='11:27:23.521' ended='11:27:24.951'
the wait was for the id 'panel-check', took 8 look(s), and says: 'found the record after 8 look(s) and 1422 ms: verified'
```

https://github.com/Bilalmesk/dastur/blob/ci-evidence/runs/f2fe64253d19254efe5bd73040435c90f247c8db/artifacts_record-evidence_timings.txt

**The time ran out.** `97ab44a` made the wait look for an id nothing writes. The record job went red:

```
the wait for the record: returned=false expired=true began='11:35:39.261' ended='11:37:39.271'
the wait was for the id 'panel-check-nothing-writes-this', took 594 look(s), and says: 'no record after 594 look(s) and 120016 ms, and the time ran out'
```

https://github.com/Bilalmesk/dastur/blob/ci-evidence/runs/97ab44af6019d4e9fac80bd0bf165cb8b6676b56/artifacts_record-evidence_timings.txt

**Could not read.** `97af2e4` made the read itself throw:

```
the wait for the record: returned=false expired=false began='11:43:57.540' ended='11:43:57.548'
the wait was for the id 'panel-check', took 1 look(s), and says: 'could not read the record: IOException: the history could not be read (deliberate, checks branch)'
```

https://github.com/Bilalmesk/dastur/blob/ci-evidence/runs/97af2e4585db40bcbd936ce07f408c35fcc4daa1/artifacts_record-evidence_timings.txt

**Found, and the window still gave up.** This is the shape the original red had - the run finished and the panel never
drew it - and `fa77350` reproduced it by finding the record and then stopping. The give-up report, at the end of its 240
seconds:

```
the window gave up instead of drawing the finished run: the window did not finish a run and draw it within 240 seconds.
It stopped at 'the run's record is written (verified)', the run itself last said 'finished as verified at 11:53:27',
the wait for the record returned true and expired false (began '11:53:26.660', ended '11:53:28.083'), it was for the id
'panel-check' and took 8 look(s), the wait says 'found the record after 8 look(s) and 1422 ms: verified',
the history held 'panel-check'
```

https://github.com/Bilalmesk/dastur/blob/ci-evidence/runs/fa77350364d51b5be0fa2f5ce51680ed07e265fa/artifacts_record-evidence_timings.txt

That last one is the case that produced the whole piece: on 76cdbc1 the wait reported `returned false` and `expired false`
beside a run that had finished 30 ms after the wait began. The same report now says the record was found after 8 looks and
1422 ms, which points at the panel drawing rather than at the wait.

What a reader does with it, unchanged from the section above and now visible in a report rather than in the code: `0
look(s)` means the wait never ran and the fault is above it; a look count with `could not read` means the app could not
see the history; a look count with `the time ran out` means the run never wrote; and `found` with a give-up after it means
neither - the fault is the drawing.

## The model floor has now been seen failing, and its account outlives the runner

The section above ended with a limitation: the names floor had been seen passing on a run and failing only on a fixture
log written here, which proves one ending of it. Two deliberate failures, one run each, on a branch of its own that is
deleted now - so these records are what remains of it - close that.

**A name no test can produce.** `8142923` put a fifth name in the floor that no test has. All three legs went red at the
step `The tests this job exists to run did run`, and the account in the record is:

```
check-model-names: ran     Dastur.Windows.Tests.LiveModelTests.A_real_model_heals_a_step_whose_button_is_gone
check-model-names: ran     Dastur.Windows.Tests.LiveModelTests.A_real_model_finds_a_button_whose_words_are_in_another_language
check-model-names: ran     Dastur.Windows.Tests.LiveModelTests.A_real_model_works_it_out_once_and_the_shelf_replays_it_with_no_model
check-model-names: ran     Dastur.Windows.Tests.LiveModelTests.A_written_answer_is_a_slot_a_model_fills_and_the_spine_needs_nothing
check-model-names: MISSING Dastur.Windows.Tests.LiveModelTests.A_test_that_does_not_exist_so_the_floor_must_fire
check-model-names: the log says 4 test(s) ran, 2 passed, 2 failed
check-model-names: Dastur.Windows.Tests.LiveModelTests.A_test_that_does_not_exist_so_the_floor_must_fire did not run, and it is in the floor because: TEMPORARY, on a checks branch: no test has this name, so the gate has to fail and name it
```

https://github.com/Bilalmesk/dastur/blob/ci-model-evidence/runs/8142923b627ee6e420bc49d2047a9bbc78dd908d/artifacts_model-evidence-0_model-names.txt

**A real name whose test stopped running.** That first attempt also exposed the same fault one layer down. Its red
(`369477e`) existed only in the job log, and that endpoint answers 403 without a token: a red nobody can read afterwards
is the same shape as a green that cannot be red. So the gate now writes what it found to `model-names.txt`, which is
uploaded with the rest of the evidence. `369477e` is named here as unreadable for that reason, and the two runs below are
readable because of what it taught.

`9cc015e` then left the floor exactly as main has it and excluded one of the four tests in the loop step's own filter - the
name real, the test absent, which is the failure this gate exists for:

```
check-model-names: MISSING Dastur.Windows.Tests.LiveModelTests.A_real_model_heals_a_step_whose_button_is_gone
check-model-names: ran     Dastur.Windows.Tests.LiveModelTests.A_real_model_finds_a_button_whose_words_are_in_another_language
check-model-names: ran     Dastur.Windows.Tests.LiveModelTests.A_real_model_works_it_out_once_and_the_shelf_replays_it_with_no_model
check-model-names: ran     Dastur.Windows.Tests.LiveModelTests.A_written_answer_is_a_slot_a_model_fills_and_the_spine_needs_nothing
check-model-names: the log says 3 test(s) ran, 2 passed, 1 failed
check-model-names: Dastur.Windows.Tests.LiveModelTests.A_real_model_heals_a_step_whose_button_is_gone did not run, and it is in the floor because: the healer is asked of a real model, and what it picks has to land on the real control
```

https://github.com/Bilalmesk/dastur/blob/ci-model-evidence/runs/9cc015ea15a6ae7c3c11593d35e88a0bfcf99179/artifacts_model-evidence-0_model-names.txt

It named that one and only that one, and the record's own numbers follow the exclusion rather than the floor: `loopLegs 3,
loopRan 9, loopPassed 6`. A count would have said nine and looked healthy; the names said which one had gone.

What this still does not establish: nothing here says anything about a test that runs and fails. That is the model's half,
it is published rather than judged, and a bad model day is allowed to be one.

## The publisher keeps every record that did not pass, and refuses to guess which is which

Three reds from yesterday are named in this document as unreadable: `1e2eec0`, `959cee3` and `52cb5f9`. They were not
lost by an accident. The publisher kept the newest five records plus the commits this document names, and those three
were neither - so the only thing that could be said about them afterwards was that nothing could be said.

The rule was wrong in the shape of its symmetry. A green's numbers are superseded by the next green, so keeping five of
them is generous; a red's account cannot be reproduced at all, because the commit may be gone, the branch it ran on
usually is, and the runner's state certainly is. So:

- **every record that did not pass is kept, with no count on it.** Fifty small text files are nothing beside the value of
  one of them a month later, and a bound on failures would be a bound on the thing that is actually needed.
- **only greens are pruned**, and only when nothing in this document names their commit. The citation rule stays as it
  is: a record this document names must survive, or the document and the evidence stop agreeing. The document names 199
  commits today, which is a fact about how much it cites and not a fault in the rule - if a branch ever gets large enough
  to matter, the lever is this document citing fewer specific runs.
- **a record that does not say how its run ended stops the publish.** It is not read as a green, nothing is pruned at all,
  and the publisher names the record it could not classify. A record nobody can classify could be either, and quietly
  dropping it is exactly how the three above went.

The decision is also written into the record the publish produces, as `kept.txt`, so what survived a prune is readable
afterwards instead of living in a job log. Measured on `e344fe1`, the run that proved the publisher still publishes:

```
kept runs: ... of 15 with 199 cited commit(s) in the document, 5 record(s) that did not pass kept, none pruned
```

**What was checked, and what was not.** The check against the real records was run with one input neutralised - the
citation list emptied - because a live publish today prunes almost nothing and a prune that removes nothing proves
nothing. On the real `ci-ask-evidence` record set as it stands (11 records, 8 of which did not pass), the new rule pruned
`97ab44a` and `f2fe642`, both passes, and kept all eight that did not pass: `20bad96`, `97af2e4`, `f0a5ac8`, `b5441cb`,
`3ee9310`, `eda8f77`, `47b6a2b`, `efa1e2a`. On `ci-strings-evidence`, which is all passes, it pruned 14 of 18. That is not
a demonstration that pruning works end to end on a live publish, and it should not be read as one; the README on the
evidence branches says so too.

The refusal is the part proved end to end: a record with no conclusion in that same set makes the publisher exit non-zero,
name the directory, and prune nothing.

What this does not fix: the three records already pruned are gone, and nothing here brings them back. It is a rule for the
next red, which is the only kind a rule can help.

## A run whose window is not open says so at the door, before it types anything

The sentence this program is built on is that it can name the condition about to break the run instead of discovering it
afterwards. The plainest case was the last one to be handled: a skill taught while Notepad was open, replayed on a machine
where it is not. The run started, reached its first acting step, waited out that step's timeout, and failed with a
sentence about a control - when the window was the condition, and the skill had said which window on every step.

Every trigger in the program - the window's Run button, a global key, Windows' own scheduler - comes through
`SkillRunner.Run`, and the command line through the same door in `LibraryCommands`. Both now ask `Preflight.Stop` before
the engine is called. It looks at the first step that acts, and at the window that step names:

```
this skill needs the window "Untitled - Notepad" and nothing in it appears to open that window, so it was not run
```

The run is not started, no step outcome exists, and the record says where it stopped: `the window this skill needs`.

**It refuses only when it is certain enough to be worth listening to.** The engine knows exactly one way a skill starts a
program: a launch step. Everything else that starts one - a chord that opens a shell, a click on an icon, a document that
opens its own program - it cannot see. So the sentence says *appears to open* unless the skill holds nothing of that kind
at all, in which case it says *opens*. A preflight that is wrong about a skill that would have worked is worse than no
preflight, because it teaches people to ignore it; the weaker word is the price of being trustworthy.

It also only ever stops a run earlier than it would have failed on its own. A window that is open may still hold none of
the controls the skill wants, and that is the run's business.

**What proves it.** Seven engine tests, on any OS, including the case that matters most: the same skill, the same steps,
the window present, and the door says nothing at all. And one on the Windows runner, through `SkillRunner` and a real
UI Automation resolver, with a window title no machine has - it asserts the run never started, that no step outcome
exists, and that the sentence names the window:

```
A_skill_whose_window_is_not_open_stops_at_the_door_and_names_the_window
```

The first run of that test was red, and the fault was the check's: it expected the cautious wording and the app said the
certain one, because the skill it builds holds one typing step and nothing that could open a window another way. The app
was right about its own fixture and the test was wrong, which is the direction that is easy to get backwards. On the run
that proved it:

```
the door said: failed in 0 ms - this skill needs the window "a window no machine has - preflight check" and nothing in it
opens that window, so it was not run
steps that ran: 0; failed at: 'the window this skill needs'
```

**What it does not do.** It does not check the second window a skill acts on, or the control it wants inside the first:
only the first acting step's window, because that is the first thing that can fail for this reason and checking further
would mean predicting a run instead of starting one.
