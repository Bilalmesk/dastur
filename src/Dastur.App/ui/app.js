// The window talks to the engine over postMessage. Everything drawn here comes from the library on disk:
// this page decides nothing about a skill, it only shows what is there.
const strings = {
  en: {
    dir: "ltr",
    brand: "Dastur",
    // when: shown as the placeholder of the search box, whenever the skills view is open and the box is empty
    find: "Find a skill",
    // when: the name of the skills view in the rail, on every screen
    skills: "Skills",
    // The rule: the language decides. Arabic mode says اسأل and دستور; English mode says Ask and Dastur. Sentences are
    // built from these two names rather than typed with the other language's spelling, so a new sentence cannot land in
    // the wrong form.
    // when: the name of the ask view in the rail, on every screen
    ask: "Ask",
    // when: the name of the activity view in the rail, on every screen
    activity: "Activity",
    // when: the header button that opens the library folder, shown whenever a library is open
    openLibrary: "Open the folder",
    // when: a run that finished with every check true: the status word on a card and in a verdict line
    verified: "Verified",
    // when: a run whose step was found a different way than it was recorded, and still finished verified
    healed: "Verified, healed",
    // when: a run the person stopped: the status word on a card and in a verdict line
    paused: "Paused for you",
    // when: a run that stopped before it finished: the status word on a card and in a verdict line
    failed: "Failed",
    // when: a run that did every step, in a skill that holds no check that could have failed - it cannot say the work
    // happened, so it does not say it worked: the status word on a card and in a verdict line
    unverified: "Ran, nothing checked",
    // when: a run that finished with its checks true but with a step nothing covered: the counts are on the same card, so
    // this word must not say "nothing checked" beside them
    unverifiedSome: (n) => (Number(n) === 1
      ? "Ran, 1 check passed, not everything checked"
      : `Ran, ${n} checks passed, not everything checked`),
    // when: a skill that has not run yet: its status word
    never: "Not run yet",
    // when: the one check offered at the end of a recording, saying what it would ask from now on, and whether that is
    // already true of the screen the recording left behind
    offerSaid: (kind, control, wouldFail) => {
      const what = kind === "TextPresent"
        ? `the text will be in ${control} when the run finishes`
        : kind === "ElementGone"
          ? `${control} will be gone when the run finishes`
          : `${control} will be running when the run finishes`;
      return wouldFail ? `right now that is not true: ${what}` : what;
    },
    // when: the button on that offer that adds the check
    offerAdd: "Add the check",
    // when: the button on that offer that keeps the skill as it is
    offerLater: "Not now",
    // when: the panel of a skill whose last attempt to run was refused, above the verdict of the run before it
    notRunAt: (at) => `Not run at ${at}: another run of it was going`,
    // when: after the check was added, saying what will be checked from now on in the person's words
    offerAdded: (said) => `from now on, ${said}`,
    // when: the answer to the offer could not be acted on, shown where the offer was
    offerNotUnderstood: (said) => `I could not record that answer: ${said}`,
    // "1 steps" is the kind of thing that makes a careful person trust the rest of the window less.
    // when: a count of the steps a skill has, on its card and in the run line
    steps: (n) => (n === 1 ? "1 step" : `${n} steps`),
    // when: a count of the checks a run makes, on the card and in the run line
    assertions: (n) => (n === 1 ? "1 assertion" : `${n} assertions`),
    // when: the status of a run and how long it took, on the card and in the history line
    verdict: (status, ms, checks) => {
      if (status === "never") return "Not run yet";
      // The word, not the raw status: a run with checks that passed cannot be described as having checked nothing.
      const word = status === "unverified" && checks > 0 ? strings.en.unverifiedSome(checks) : strings.en[status];
      return `${word} in ${ms} ms`;
    },
    // when: the heading over the steps of the run the card is showing, shown when a card is open
    stepsTitle: "Steps",
    // when: the heading over the checks a run made, shown when a card is open
    assertionsTitle: "Assertions",
    // when: the heading over the last runs of this skill, shown when a card is open
    historyTitle: "Last runs",
    // when: the heading over the decisions a run made, shown when a card is open
    whyTitle: "Why it went there",
    // when: the heading over what the run learned on this screen, shown when the run learned something
    learnedTitle: "Learned on this screen",
    // when: shown under the decisions heading when the skill has never run, so nothing has been decided
    noDecisions: "No run yet, so nothing has been decided.",
    // The compiler writes this sentence into the skill when a recorded control has nothing Windows can find it by. The
    // panel looks a note up in this table by the note itself, so the sentence a person reads is the table's.
    // when: shown on a step whose control has no automation id, name or class: it can only be replayed where it was recorded
    "no-identity":
      "This control tells Windows nothing about itself, so it cannot be found by name: it can only be replayed where it was recorded.",
    // The same fact as the compiler used to write it into the skill, for a skill recorded before the token existed.
    // when: the same sentence for a skill recorded before the token existed, looked up by the old compiler text
    "target has no automation id, name or class; replay needs coordinates for this step":
      "This control tells Windows nothing about itself, so it cannot be found by name: it can only be replayed where it was recorded.",
    // when: shown when a lesson was stopped before anything happened, so there are no steps to keep
    "nothing-recorded": "Nothing was recorded. Do the task once in the window you are working in, then stop the lesson.",
    // when: shown on a run the app ended because a step never came back
    ceiling: "The run was ended because it stopped responding: a step never came back. The steps below show where it was.",
    // when: the reason a run gives when the window is right and the control it wanted is not on it yet
    "control-not-visible": (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms, and nothing on the screen looked like it`,
    // when: the same reason when something on the screen came close to the control but not close enough
    "control-not-matched": (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms. The closest thing on the screen was ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}, and it only reached ${num(a.nearestScore)} of the ${num(a.neededScore)} it needs`,
    // when: shown after a save Windows refused for permission, with the folder it refused
    "save-denied": "That could not be saved: Windows refused permission to write in {folder}.",
    // when: shown after a save that failed because another program has the file open
    "save-inuse": "That could not be saved: another program has that file open.",
    // when: shown after a save that failed because the disk is full
    "save-full": "That could not be saved: the disk is full.",
    // when: shown after a save that failed and Windows named no reason the app can pass on
    "save-failed": "That could not be saved, and Windows gave no reason. The skill's folder is {folder}.",
    // when: the word used for the target window when the run did not record which window it was
    theWindow: "the window",
    // when: the word used for a control the run recorded nothing about
    thatControl: "that control",
    // when: the word used for what a control held when the run read it and it was empty
    nothingThere: "nothing",
    // when: the comma and space between the names in a list the app prints
    listSeparator: ", ",
    // The kinds of control the window can name. Windows calls a control by a type - Document, Edit, Button - and that
    // word is ours, not the target's: the target gave us its names, and nothing else. A type with no word here is said
    // as a generic control rather than in English, and the sweep fails when the program can send a type this lacks.
    // when: the names of the kinds of control, for a reason that names what it found
    controlType: {
      document: "document", edit: "field", button: "button", window: "window", pane: "pane", menu: "menu",
      "menu-item": "menu item", list: "list", "list-item": "list item", text: "text", "check-box": "check box",
      "combo-box": "list box", hyperlink: "link", tab: "tab", "tab-item": "tab", tree: "tree", "tree-item": "item",
      slider: "slider", image: "image", group: "group", table: "table", "data-item": "row", "tool-bar": "toolbar",
      "scroll-bar": "scroll bar", "split-button": "button", "title-bar": "title bar", header: "header",
      "header-item": "header", "progress-bar": "progress bar", custom: "control",
    },
    // when: the word used for a control whose kind the run did not record
    controlTypeOther: "control",
    // when: the reason a run gives when the window it wanted never opened
    // Two shapes of the same fact. When the app knows which program should have drawn the window and that program is
    // running, the sentence says so - the program is open and has not drawn its window, so waiting longer or checking
    // whether it has hung is what a person can do. When the skill never launched anything, the app knows only that the
    // window is not there, and says only that.
    "window-not-present": (a) => a.program
      ? `${theirs(a.window || t().theWindow)} was not on screen at any of the ${num(a.count)} looks over ${num(a.waitMs)} ms, up to ${num(a.gapMs)} ms apart, and ${theirs(a.program)} is running. It may still be starting: wait a little longer, or check whether it has hung`
      : `${theirs(a.window || t().theWindow)} was not on screen at any of the ${num(a.count)} looks over ${num(a.waitMs)} ms, up to ${num(a.gapMs)} ms apart. Check that the program is open, and that the skill names the window you use`,
    // when: the reason a run gives when the program it needed is not running
    "program-not-running": (a) => `${theirs(a.program || a.window)} is not running now, so its window is not on the screen. Open it, or check that the skill names the program you use - it may have opened and closed before this wait began`,
    // when: the reason a check gives when the control held something other than the skill says
    "assertion-value": (a) => `the skill checked what ${at(a)} holds, and it is not what the skill says it should be: it holds ${theirs(a.saw || t().nothingThere)}, and the skill expected ${theirs(a.wanted)}`,
    // when: the reason a check gives when the control it wanted is not on the screen
    "assertion-present": (a) => `the skill looked for ${at(a)} and it is not on the screen`,
    // when: the reason a check gives when the text it looked for is not in the control
    "assertion-text": (a) => `in ${at(a)} the skill looked for ${theirs(a.wanted)} and did not find it; what is there is ${theirs(a.saw || t().nothingThere)}`,
    // when: the reason a check gives when the window it looked for is not open
    "assertion-window": (a) => `the skill looked for a window named ${theirs(a.wanted)}, and it is not open; the windows on the screen are ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`,
    // when: the reason a check gives when the program it looked for is not running
    "assertion-process": (a) => `the skill checked whether ${theirs(a.wanted)} is running, and it is not`,
    // when: the reason a check gives when the file it looked for is not there
    "assertion-file": (a) => `the skill checked whether ${theirs(a.wanted)} is there, and it is not`,
    // when: shown instead of the window when Dastur was started with a folder that is not there
    goneTitle: "There is no folder at this address, so Dastur did not open a library.",
    // when: shown under that title: nothing was created there and nothing was taken away
    goneSub: "Nothing was created there and nothing was taken away. If your skills are in another folder, open Dastur without one to use the library in your own profile, or start it with the folder your skills are in.",
    // when: shown under the decisions heading when the skill has run and every step did what it says
    noDecisionsNeeded: "Nothing had to be decided: every step did what the skill says.",
    // when: the reason a run gives when every step ran and nothing in the skill could have caught one that did nothing
    "no-check": (a) => `every step ran, and nothing here checks what ${theirs(a.control || t().thatControl)} did, so this run does not claim it worked`,
    // when: the reason a check gives when the control it expected to be gone is still on the screen
    "assertion-gone": (a) => `the skill expected ${at(a)} to be gone, and it is still on the screen`,
    // when: shown on the shelf when there is no skill yet
    none: "Nothing on the shelf yet.",
    // The shelf's sentence is about the shelf. It was being used under a skill's Checks heading as well, so a skill with
    // nothing checked for said "Nothing on the shelf yet." in a list about the skill.
    // when: shown under the checks heading when the skill has no checks
    noChecks: "No checks on this skill yet.",
    // when: (inferred) shown in place of the ask hint when no model is set up, so the window offers teaching instead
    teachHint: "Show me a task once and it becomes a skill you can run, hotkey or schedule.",
    // when: (inferred) the button that starts a lesson, shown on the shelf
    teach: "Teach a skill",
    // when: (inferred) the same button once at least one skill exists
    teachAnother: "Teach another skill",
    // when: (inferred) shown while a lesson is recording, with the key that stops it
    teaching: "Recording. Do the task in the other window, then press {key} to stop.",
    // when: (inferred) the word on the button that ends a lesson, and the key the recording sentence names
    stop: "Stop",
    // when: (inferred) the field label shown when a lesson was stopped and the skill needs a name
    nameLabel: "Name this skill",
    // when: (inferred) shown beside a name another skill already has
    taken: "taken",
    // when: (inferred) shown on the shelf when the search matches no skill
    noMatch: "No skill matches that.",
    // when: (inferred) the heading of the activity view
    activityTitle: "What has run",
    // when: (inferred) the line under that heading, saying what the list is
    activityHint: "Every run, newest first, with how long it took and how it ended.",
    // when: (inferred) shown in the activity view when nothing has run yet
    noRuns: "Nothing has run yet.",
    // when: (inferred) the heading of the ask view
    askTitle: "What do you want done?",
    // when: (inferred) the line under that heading when a model is set up
    askHint: "Say it in your own words. I will work it out on the screen once and keep what worked as a skill you can run again.",
    // when: (inferred) the heading over the model settings
    modelTitle: "Model",
    // when: (inferred) the button that saves the model address and name
    modelSave: "Save",
    // when: (inferred) shown after the model settings were saved
    modelSaved: "Saved",
    // when: (inferred) shown after the model settings were cleared
    modelSavedEmpty: "Cleared",
    // when: (inferred) the button that asks the model address whether it answers
    modelTest: "Test",
    // when: (inferred) shown while that test is waiting for an answer
    modelTesting: "Asking...",
    // when: (inferred) shown when the address answered as a model, with how long it took
    modelTestOk: (name, ms) => `${theirs(name)} answered in ${ms} ms, so this address works.`,
    // when: (inferred) shown when the test got no answer at all from the address
    modelNoAnswer: "Nothing answered at that address, so check that the model is running and that the address is right.",
    // when: (inferred) shown when the test was pressed while the name field was empty
    modelNoName: "Give the model a name first: the address alone does not say which model to ask.",
    // when: (inferred) shown when the address answered with an HTTP status instead of a model's reply
    modelHttp: (status) => `The address answered ${status}, so it is there but it would not answer as a model.`,
    // when: (inferred) shown when the address answered with something that does not read as a model's reply
    modelNotAModel: "The address answered, but with nothing that reads as a model's reply.",
    // when: (inferred) shown under the model fields, saying where a model comes from
    modelWhere: "Where one comes from: Ollama or LM Studio, on this PC. Start it, then copy the address and the model name it shows.",
    // when: (inferred) the model's name, shown in the ask view once it is set
    modelSet: (name) => `Ask will use ${name}`,
    // when: (inferred) shown in the ask view when no model is set
    modelUnset: "No model yet",
    // when: (inferred) shown under the model fields when they are empty
    modelHint: "Skills run without a model. Ask needs one: a server that speaks the OpenAI chat shape, on this PC or one you point it at.",
    // when: (inferred) the placeholder of the ask box when it is empty
    askPlaceholder: "Put the words hello into the note and save it",
    // when: shown when Do it is pressed with an empty box
    askEmpty: "Write what you want me to do. If you put the exact words you want typed in quotes, I can check they came out right.",
    // when: (inferred) shown in the ask view when Do it is pressed and no model is set up
    "ask-no-model": "No model is set up yet, so there is nothing to ask. Put an address and a name in the two fields under the box, or teach this one by hand instead.",
    // when: shown after a run lost track of the screen and stopped rather than guess
    "ask-lost": "the run no longer knew where it was on the screen, so it stopped rather than guess.",
    // when: the person asked for something while Dastur itself was the only window in front, so there was nothing to
    // work on and the app says which window it needs instead of picking one
    "ask-nowindow": "There was no other window to work on: the one in front was Dastur itself. Open the window you want me to work on, then ask again.",
    // when: the person asked for something while Dastur itself was the only window in front
    "ask-nowindow": "لم تكن هناك نافذة أخرى لأعمل عليها: التي كانت في المقدمة هي دستور نفسه. افتح النافذة التي تريد أن أعمل عليها ثم اسألني مرة أخرى.",
    // when: the model asked for a control that is not on the screen, so nothing was done with it
    "ask-model-nocontrol": "the model asked for a control that is not on this screen, so nothing was done with that answer. The screen may have changed since the model was asked.",
    // when: the model asked for a control that could be two of them, so the app stopped rather than guess
    "ask-model-ambiguous": "the model asked for a control that more than one thing on this screen could be, so nothing was done with that answer rather than guessing which one.",
    // when: the model answered, and what it said could not be read as an action at all
    "ask-model-unreadable": "the model answered, but not with something I can do, so nothing was tried.",
    // when: under a step of an ask, the control that step actually resolved on the screen
    stepWentTo: (control, kind, program) => `went to ${control}${kind ? " (" + kind + ")" : ""}${program ? " in " + program : ""}`,
    // when: under a step of an ask, the value that step used - already masked by the app when it was a secret
    stepUsed: (said) => `used ${said}`,
    // when: a value was typed into a field that takes a secret, said by how much was typed and never by what
    usedHidden: (n) => (n === 1 ? "typed (hidden, 1 character)" : `typed (hidden, ${n} characters)`),
    // when: every step of an ask ran and went to a control the answer named, and the check the person's own words gave
    // did not pass. The steps happened and the result is not there; the app cannot see which control the answer should
    // have chosen, so it says both facts and names no cause
    // The check's own words are the fact this sentence rests on, and a sentence that says "did not pass: " with nothing
    // after the colon is worse than one that admits it has nothing to quote. The app only ends a run this way when it
    // has the check's words; this is what a person reads if that ever stops being true.
    "ask-ran-not-met": (a) => `every step ran, and every one went to a control the answer named on this screen. The check your words gave did not pass: ${theirs(a.why || "the app wrote no reason")}. The app cannot see which control the answer should have chosen, so it cannot tell you whether the answer picked the wrong one or the screen did something else.`,
    // when: every step ran and the ask named nothing the app can check, so there is no second fact and the app cannot
    // say whether the steps were the right ones
    "ask-ran-unchecked": "every step ran, and every one went to a control the answer named on this screen. Your words did not say how to tell it worked, so there is nothing here the app can check, and it cannot tell you whether these steps did what you wanted.",
    // when: shown after a run used all its steps without finishing
    "ask-gaveup": "the run used up its steps before it finished what you asked for.",
    // when: shown after a run repeated itself with nothing changing
    "ask-stuck": "the run did the same thing again and again without anything changing, so it stopped.",
    // when: shown after a step of a run went wrong
    "ask-failed": "a step of the run went wrong, so it stopped there.",
    // when: the model was asked and did not answer at all, so nothing was tried - not a step that went wrong
    "ask-model-silent": "the model did not answer, so nothing was tried. Check that it is running, and that the address and the name in the two fields under the box are right.",
    // when: shown after a run was stopped before it finished
    "ask-stopped": "the run was stopped before it finished.",
    // when: shown when a run stops at a press that changes something and no control name was recorded
    "ask-needsapproval": "it stopped at a step that changes something, and it is waiting for you to say yes.",
    // The other reason to stop and ask: the control says nothing about itself, so the app cannot tell what pressing it
    // does. An icon-only Delete is exactly this, and pressing it to find out is not a thing to do to someone's files.
    // when: (inferred) shown when a run stops at a control that says nothing about itself, so the app cannot tell what pressing it does
    "ask-unknowncontrol": "Nothing is written on this button, so I can't tell what pressing it does. Press it?",
    // The third reason to stop and ask: a button or menu command whose effect the app cannot predict. "Tidy up" and
    // "Sync" are honest descriptions, so no list of dangerous words can catch them; the person is watching, so ask.
    // when: (inferred) shown when a run stops at a press whose effect the app cannot predict and no name was recorded
    "ask-unpredictedeffect": "I can't tell what pressing this will do. Press it?",
    // The same stop, with the control named. A question is only cheap if the person can tell what it is about: "a
    // control whose effect it cannot predict" is the mechanism, and the name is the thing they can decide about.
    // when: the same question with the control's own name in it, which is the case whenever the control has one
    askUnpredictedeffectNamed: (name) => `I can't tell what pressing ${q(theirs(name))} will do. Press it?`,
    // The third question the app asks before doing something: the words say it changes something. Same shape as the
    // other two - name the control, say what I know, ask one question - because it is the same kind of stop.
    // when: the question asked when a run stops at a press that changes something, naming the control
    askNeedsapprovalNamed: (name) => `Pressing ${q(theirs(name))} changes something. Do it?`,
    // when: shown after a run that did not finish, so there was nothing to keep
    "promotion-unfinished": "the run did not finish.",
    // when: shown after a run that finished but kept no record of what it did
    "promotion-nothing-replayed": "it finished but kept no record of what it did.",
    // when: shown after a run whose result the app could not check
    "promotion-cannot-check": "what the run did could not be checked.",
    // when: (inferred) the button that starts an ask
    askGo: "Do it",
    // when: (inferred) shown on that button while the run is being stopped
    stopping: "Stopping...",
    // when: (inferred) shown in the ask view while the model works it out on the screen
    asking: "Working it out on the screen…",
    // when: (inferred) shown after an ask worked and the skill was kept, with its name
    keptAs: (name) => `Kept as ${q(theirs(name))}`,
    // when: the verdict in front of every failure in the ask view
    notKept: "It was not kept",
    // when: (inferred) the value a field falls back to when the app has nothing to put in it
    empty: "",
    // when: (inferred) the words on a step that changes something, in the decision line
    changes: "changes something",
    // when: (inferred) shown when a repair found the control, with what it found
    foundIt: (what) => `found ${what}`,
    // when: (inferred) the button that lets a person point at the control a step should use
    pickFor: "Point at the control",
    // The way through for a control Windows cannot describe: replay it where it was recorded. It re-runs the whole
    // skill, because a run cannot be resumed halfway, and it is offered on the step that stopped rather than as a
    // setting, because that is where a person finds out they need it.
    // when: (inferred) the button that runs the step where it was recorded even though the screen changed
    runByPosition: "Run it by position",
    // when: (inferred) shown under those two buttons, saying what each one does
    failedStepHelp: "\"Pick for it\" teaches the skill the control you point at. \"Run it by position\" clicks where the skill recorded it even if the screen has changed, so it may touch something else.",
    // when: (inferred) shown while the window waits for the person to click the control
    picking: "Click the control this step should use.",
    // when: (inferred) shown after the person clicked, with the control they picked
    pickedWhat: (what) => `You picked ${what}.`,
    // when: (inferred) the button that accepts the picked control
    pickedUse: "Use this",
    // when: (inferred) the button that leaves the step as it was
    pickedLeave: "Leave it",
    // when: (inferred) shown after the step was changed to the picked control
    retargeted: (what) => `Changed: ${what}`,
    // when: (inferred) shown in a step's line when the run used the picked control
    usedIt: (what) => `used “${what}”`,
    // when: (inferred) shown beside a step the healer found again
    repaired: "repaired by the healer",
    // when: (inferred) the button that runs a skill by hand
    run: "Run",
    // when: (inferred) the button that stops a run that is going
    stopRun: "Stop",
    // when: (inferred) the menu item that renames a skill
    rename: "Rename",
    // when: (inferred) the menu item that deletes a skill
    delete: "Delete",
    // when: (inferred) the question shown before a skill is deleted, naming the hotkey and schedule that go with it
    deleteAsk: (name) => `Delete "${name}"? Its hotkey and its schedule go with it.`,
    // when: (inferred) the button that deletes it
    deleteGo: "Delete it",
    // when: (inferred) the button that keeps it
    cancel: "Keep it",
    // when: (inferred) the words for how a run started, in the activity list
    triggers: { manual: "by hand", app: "from the window", hotkey: "from a key", schedule: "on a schedule" },
    // when: (inferred) the label over the hotkey a skill runs on
    keyLabel: "Key",
    // when: (inferred) the label over the number of runs a skill has had
    runsLabel: "Runs",
    // when: (inferred) the button that sets a hotkey
    setKey: "Set a key",
    // when: (inferred) the prompt while the window waits for the keys to be pressed
    pressKeys: "Press the keys",
    // when: (inferred) the button that takes the hotkey away
    removeKey: "Remove",
    // when: (inferred) shown where a schedule would be when a skill runs only by hand
    neverOnItsOwn: "Only when you run it",
    // when: (inferred) how a schedule reads when it runs once a day, with the time
    schedDaily: (at) => `every day at ${num(at)}`,
    // when: (inferred) how a schedule reads when it runs every so many minutes
    schedEvery: (n) => `every ${num(n)} minutes`,
    // when: (inferred) how a schedule reads when it runs on named days, with the time
    schedWeekly: (days, at) => `every ${days} at ${num(at)}`,
    // when: (inferred) two day names joined in a schedule line
    schedDaysTwo: (a, b) => `${a} and ${b}`,
    // when: (inferred) the last name in a list of days, after the separator
    schedAnd: (name) => ` and ${name}`,
    // when: (inferred) the day names used in a schedule line
    dayNames: { monday: "Monday", tuesday: "Tuesday", wednesday: "Wednesday", thursday: "Thursday", friday: "Friday", saturday: "Saturday", sunday: "Sunday" },
    // when: (inferred) the number of skills, shown beside the shelf heading
    skillCount: (n) => `${num(n)} ${n === 1 ? "skill" : "skills"}`,
    // when: (inferred) how long until the next scheduled run, when it is due now
    nextNow: "any moment now",
    // when: (inferred) how long until the next scheduled run, in minutes
    nextInMinutes: (n) => (n === 1 ? "in a minute" : `in ${num(n)} minutes`),
    // when: (inferred) how long until the next scheduled run, in hours
    nextInHours: (n) => (n === 1 ? "in an hour" : `in ${num(n)} hours`),
    // when: (inferred) how long until the next scheduled run, in days
    nextInDays: (n) => (n === 1 ? "in a day" : `in ${num(n)} days`),
    // when: (inferred) the choice for a schedule that runs once a day
    dailyAt: "Every day",
    // when: (inferred) the choice for a schedule that runs every so many minutes
    everyMinutes: "Every so often",
    // when: (inferred) the choice for a schedule that runs on certain days
    onDays: "On certain days",
    // when: (inferred) the short day names used in a narrow schedule line
    dayShort: (d) => ({ mon: "Mon", tue: "Tue", wed: "Wed", thu: "Thu", fri: "Fri", sat: "Sat", sun: "Sun" })[d] || d,
    // when: (inferred) the unit beside the number of minutes a schedule waits
    minutes: "minutes",
    // when: (inferred) the button that saves a schedule or a name
    save: "Save",
    // when: (inferred) shown under the ask box while the goal has no quoted words, so the app could not check its own work
    askNeedsWords: "Name the words in quotes, and say how you would know it worked.",
    // when: (inferred) shown under that line, saying what the app does with the quoted words
    askNeedsWordsWhy: "Then the app types those words itself and checks the result, and what worked is kept as a skill you can run again.",
    // when: (inferred) shown after a hotkey was set, with the keys
    keySet: (c) => `Runs on ${c}`,
    // when: (inferred) shown after a hotkey was removed
    keyCleared: "No key for it now",
    // when: (inferred) shown after a schedule was set, with the time
    whenSet: (w) => `Set to run ${w}`,
    // when: (inferred) shown after a schedule was removed
    whenCleared: "No longer runs on its own",
    // when: (inferred) shown when the keys pressed were not a combination the app can use
    needsModifier: "Add Ctrl, Alt or Shift",
    // when: (inferred) shown on a skill's card while its run is going
    running: "Running...",
    // when: (inferred) shown while a run waits for a control to appear, naming the window it waits in
    waitingFor: (w) => `the window ${w} is on screen, waiting for the control to appear`,
    // when: (inferred) shown on the card after a run finished, with the status and how long it took
    ran: (status, ms) => `ran: ${status} in ${ms} ms`,
    // when: (inferred) shown on a card for a skill that has not run yet
    notRun: "Not run yet",
    // when: (inferred) shown on a card for a skill that has not run yet, saying what it will do
    firstRun: (steps, checks) => `When you run it, it will do ${steps === 1 ? "1 step" : steps + " steps"} and then check ${checks === 1 ? "1 check" : checks + " checks"}.`,
    // when: (inferred) how long ago a run was, in the history line
    justNow: "just now",
    // when: (inferred) how long ago a run was, in the history line, in minutes
    minutesAgo: (n) => `${n} minutes ago`,
    // when: (inferred) how long ago a run was, when it was earlier today
    today: "today",
    // when: (inferred) how long ago a run was, when it was yesterday
    yesterday: "yesterday",
    // Watching for a task a person repeats. The switch says what it is for, because "watch what I do" with no reason
    // beside it is a switch nobody turns on.
    // when: (inferred) shown beside the watch button when watching is off
    watchOff: "Dastur can notice a task you repeat and offer to keep it as a skill. It watches only if you ask, and only on this PC.",
    // when: (inferred) shown beside it when watching is on
    watchOn: "Watching. It keeps a suggestion on this PC and nothing else, and it never runs anything by itself.",
    // when: (inferred) the button that starts watching for a repeated task
    watchStart: "Watch for repeats",
    // when: (inferred) the button that stops watching
    watchStop: "Stop watching",
    // when: (inferred) the heading of the suggestion shown when a task was repeated
    offerTitle: "Keep this as a skill?",
    // when: (inferred) the line under it, saying how many times it was done and how many steps it would be
    offerWhy: (times, steps) => `You did this ${times} times. As a skill it is ${steps === 1 ? "1 step" : steps + " steps"}, and it can check itself.`,
    // when: (inferred) shown when the suggestion would update a skill that already exists
    offerRefine: "This updates a skill you already have.",
    // when: (inferred) the button that keeps the suggestion as a skill
    offerKeep: "Keep it",
    // when: (inferred) the button that dismisses it
    offerNot: "Not now",
    // when: (inferred) shown after the suggestion was kept, with the name
    offerKept: (name) => `Kept "${name}". It is on the shelf.`,
    // when: (inferred) shown after the suggestion was dismissed
    offerDismissed: "Not kept. It will not ask about this one again.",
    // when: (inferred) shown beside the pictures button when pictures are off
    evidenceOff: "Dastur can keep a picture of every step, so a run can be looked at afterwards.",
    // when: (inferred) shown beside it when a picture is being kept of every step
    evidenceOn: "Keeping a picture of every step. Each run takes a little longer.",
    // when: (inferred) the button that starts keeping a picture of every step
    evidenceStart: "Keep pictures",
    // when: (inferred) the button that stops keeping them
    evidenceStop: "Stop keeping pictures",
    // when: (inferred) the label on a step's picture
    stepPicture: "Picture",
    // when: (inferred) shown where a step's picture would be when there is none
    stepNoPicture: "There is no picture for this step.",
    // The version is put in by renderUpdate, isolated so a number does not jump sides in an Arabic line.
    // when: (inferred) shown in the window when a newer Dastur exists, with its version
    updateSays: (v) => `A newer Dastur is out: ${v}`,
    // when: (inferred) the button that opens the download
    updateGet: "Download",
    // Steps and assertions, said in the language the window is in. The engine's own sentences are English and stay
    // that way in the log and the command line; a card a person reads is not a log.
    // when: (inferred) the word used for a control inside a step's sentence when the run recorded nothing about it
    it: "it",
    // when: (inferred) the words that put a step inside a named program
    inProgram: (p) => ` in ${p}`,
    // The found line's numbers, with the words between them: the literals stay left-to-right, the sentence does not.
    // when: (inferred) the words that show where a control is, with its position and size
    foundAt: (at, size) => `<span class="ltr num">${esc(at)} ${esc(size)}</span>`,
    // A step that looked for its control and found nothing. It replaces the found line rather than following it.
    // when: (inferred) shown as the found thing when nothing on the screen matched the control
    noControlMatched: "no control matched",
    // The five rule names in the decision line under a run. The ids are the engine's, and they are the same words.
    // The rules that can decide a step, in the window's language. A rule the table does not know is said as a rule
    // rather than printed as its id: a raw token on screen is the fault this whole line of work is about.
    // when: (inferred) the word for the way a step was decided, in the decision line
    ruleName: (id) => ({ geometry: "geometry", description: "description", window: "window", shape: "shape", model: "model" })[id] || t().ruleOther,
    // when: (inferred) the word used when the way a step was decided has no name
    ruleOther: "a rule",
    // when: (inferred) how a step that opens a program reads, in the card and in the run log
    stepOpen: (p) => `open ${p}`,
    // when: (inferred) how a step that presses a control reads, in the card and in the run log
    stepPress: (c, w) => `press ${c}${w}`,
    // when: (inferred) how a step that puts the cursor in a control reads
    stepFocus: (c, w) => `put the cursor in ${c}${w}`,
    // when: (inferred) how a step that types into a control reads
    stepType: (c, w) => `type into ${c}${w}`,
    // when: (inferred) how a step that clicks a control reads
    stepClick: (c, w) => `click ${c}${w}`,
    // when: (inferred) how a step that presses keys reads
    stepKeys: (k) => `press ${k}`,
    // when: (inferred) how a step that waits for a window reads
    stepWaitWindow: (p) => `wait for ${p} to open`,
    // when: (inferred) how a step that waits for a control to appear reads
    stepWaitElement: (c) => `wait for ${c} to appear`,
    // when: (inferred) how a step that waits for a control to go away reads
    stepWaitGone: (c) => `wait for ${c} to go away`,
    // when: (inferred) how a step that waits a fixed moment reads
    stepWaitMoment: "wait a moment",
    // when: (inferred) how a check that a window is on screen reads
    assertWindow: (v) => `the window ${v} is on screen`,
    // when: (inferred) how a check that a value is in a control reads
    assertText: (v, c) => `${v} is in ${c}`,
    // when: (inferred) how a check that a control is on screen reads
    assertElement: (c) => `${c} is on screen`,
    // when: (inferred) how a check that a control reads a value reads
    assertValue: (c, v) => `${c} reads ${v}`,
    // when: (inferred) how a check that a file exists reads
    assertFile: (v) => `the file ${v} exists`,
    // when: (inferred) how a check that a program is running reads
    assertProcess: (p) => `${p} is running`,
    // when: (inferred) how a check that a control has gone away reads
    assertGone: (c) => `${c} is gone`,
    // Why a step went where it went. The policy's own sentences are English and stay in the log; these are the same
    // facts said in the window's language.
    // when: (inferred) the line under a step when the control was exactly where the skill put it
    whyWhereRecorded: (c, w, s) => `${c} is at ${w} on ${s}, exactly where the skill put it`,
    // when: (inferred) the line under a step when the control was found inside its window although the window moved
    whyWindowMoved: (c, w, s) => `${c} is ${w} inside its window, on ${s}: the window moved, the control did not`,
    // when: (inferred) the line under a step when the control was found on the screen although the window moved
    whyScreenMoved: (c, s) => `${c} is on ${s} where the skill recorded it, though the window moved`,
    // when: (inferred) the line under a step when the control was found by its automation id
    whyById: (c) => `${c} was found by its automation id, so it is the same control even on a screen that is not the recorded one`,
    // when: (inferred) the line under a step when the control was found by name and type
    whyByName: (c, s) => `${c} was found by name and type on ${s}`,
    // when: (inferred) the line under a step when the window is right and the control has not appeared yet
    whyWindowRight: (w) => `the window ${w} is on screen, so the window is right and the control is not visible yet`,
    // when: (inferred) the line under a step when this screen had been worked out before
    whyLearnedBefore: (why, when, who) => `this screen has been worked out before: ${why} (learned ${when} from ${who})`,
    // when: (inferred) the line under a step when the window has no words for why it was chosen
    whyUnknown: "this step was decided, and the window has no words for why: the log has it",
  },
  ar: {
    dir: "rtl",
    brand: "دستور",
    find: "ابحث عن مهارة",
    skills: "المهارات",
    ask: "اسأل",
    activity: "السجل",
    openLibrary: "افتح المجلد",
    verified: "تم التحقق",
    healed: "تم التحقق بعد إصلاح",
    paused: "متوقفة بانتظارك",
    failed: "فشل",
    unverified: "تم التشغيل، بلا تحقق",
    // when: a run that finished with its checks true but with a step nothing covered
    unverifiedSome: (n) => `تم التشغيل، ونجح ${theirs(n)} تحقّق، ولم يُتحقَّق من كل شيء`,
    never: "لم تُشغَّل بعد",
    offerSaid: (kind, control, wouldFail) => {
      const what = kind === "TextPresent"
        ? `سيكون النص في ${control} عند انتهاء التشغيل`
        : kind === "ElementGone"
          ? `سيكون ${control} قد اختفى عند انتهاء التشغيل`
          : `سيكون ${control} قيد التشغيل عند انتهاء التشغيل`;
      return wouldFail ? `هذا غير صحيح الآن: ${what}` : what;
    },
    offerAdd: "أضف التحقّق",
    offerLater: "ليس الآن",
    // when: the panel of a skill whose last attempt to run was refused, above the verdict of the run before it
    notRunAt: (at) => `لم تُشغَّل في ${theirs(at)}: كانت نسخة أخرى منها تعمل`,
    offerAdded: (said) => `من الآن فصاعداً، ${theirs(said)}`,
    // when: the answer to the offer could not be acted on, shown where the offer was
    offerNotUnderstood: (said) => `لم أستطع تسجيل ذلك الجواب: ${theirs(said)}`,
    // Arabic counts in bands: one, two, three-to-ten, then the singular again. The file already did this for
    // "minutes ago"; the counts that matter most were the ones that did not.
    steps: (n) => (n === 1 ? "خطوة واحدة" : n === 2 ? "خطوتان" : n <= 10 ? `${n} خطوات` : `${n} خطوة`),
    assertions: (n) => (n === 1 ? "تحقّق واحد" : n === 2 ? "تحقّقان" : n <= 10 ? `${n} تحقّقات` : `${n} تحقّقاً`),
    verdict: (status, ms, checks) => {
      if (status === "never") return "لم تُشغَّل بعد";
      const word = status === "unverified" && checks > 0 ? strings.ar.unverifiedSome(num(checks)) : strings.ar[status];
      return `${word} في ${num(ms)} مللي ثانية`;
    },
    stepsTitle: "الخطوات",
    assertionsTitle: "التحقّقات",
    historyTitle: "آخر التشغيلات",
    whyTitle: "لماذا اختار ذلك",
    learnedTitle: "ما عُرف على هذه الشاشة",
    noDecisions: "لا تشغيل بعد، فلم يُقرَّر شيء.",
    "no-identity":
      "لا يعطي هذا العنصر ويندوز أي وصف يُهتدى به، فلا يمكن إيجاده بالاسم: لا سبيل إلى تشغيله إلا في موضعه الذي سُجّل فيه.",
    "target has no automation id, name or class; replay needs coordinates for this step":
      "لا يعطي هذا العنصر ويندوز أي وصف يُهتدى به، فلا يمكن إيجاده بالاسم: لا سبيل إلى تشغيله إلا في موضعه الذي سُجّل فيه.",
    "nothing-recorded": "لم يُسجَّل شيء. نفّذ المهمة مرة واحدة في النافذة التي تعمل عليها، ثم أوقف التسجيل.",
    ceiling: "أُنهي التشغيل لأنه توقّف عن الاستجابة: خطوة لم تُكمل عملها. الخطوات أدناه تُبيّن أين توقّف.",
    "control-not-visible": (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية، ولم يكن على الشاشة ما يشبهه.`,
    "control-not-matched": (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية. أقرب ما وُجد ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}، ولم يبلغ من التشابه إلا ${num(a.nearestScore)} من ${num(a.neededScore)} لازمة.`,
    "save-denied": "لم يُحفظ ذلك: رفض ويندوز الإذن بالكتابة في مجلد المهارة.",
    "save-inuse": "لم يُحفظ ذلك: برنامج آخر يفتح ذلك الملف الآن.",
    "save-full": "لم يُحفظ ذلك: القرص ممتلئ.",
    "save-failed": "لم يُحفظ ذلك، ولم يذكر ويندوز سبباً.",
    theWindow: "النافذة المطلوبة",
    thatControl: "ذلك العنصر",
    nothingThere: "لا شيء",
    listSeparator: "، ",
    controlType: {
      document: "مستند", edit: "حقل", button: "زر", window: "نافذة", pane: "لوحة", menu: "قائمة",
      "menu-item": "عنصر قائمة", list: "قائمة", "list-item": "عنصر قائمة", text: "نص", "check-box": "مربّع اختيار",
      "combo-box": "قائمة منسدلة", hyperlink: "رابط", tab: "تبويب", "tab-item": "تبويب", tree: "شجرة", "tree-item": "عنصر",
      slider: "شريط تمرير", image: "صورة", group: "مجموعة", table: "جدول", "data-item": "عنصر بيانات", "tool-bar": "شريط أدوات",
      "scroll-bar": "شريط تمرير", "split-button": "زر", "title-bar": "شريط العنوان", header: "ترويسة",
      "header-item": "ترويسة", "progress-bar": "شريط تقدّم", custom: "عنصر",
    },
    controlTypeOther: "عنصر",
    "window-not-present": (a) => a.program
      ? `لم تكن نافذة ${theirs(a.window || t().theWindow)} على الشاشة في أي من ${num(a.count)} نظرة خلال ${num(a.waitMs)} مللي ثانية، بينها ${num(a.gapMs)} مللي ثانية، و${theirs(a.program)} يعمل. قد يكون ما زال يبدأ: انتظر قليلاً، أو تحقّق من أنه لم يتوقّف`
      : `لم تكن نافذة ${theirs(a.window || t().theWindow)} على الشاشة في أي من ${num(a.count)} نظرة خلال ${num(a.waitMs)} مللي ثانية، بينها ${num(a.gapMs)} مللي ثانية. تأكّد أن البرنامج مفتوح، وأن المهارة تسمّي النافذة التي تستعملها`,
    "program-not-running": (a) => `البرنامج ${theirs(a.program || a.window)} لا يعمل الآن، فنافذته ليست على الشاشة. افتحه، أو تأكّد أن المهارة تسمّي البرنامج الذي تستعمله؛ قد يكون فتحها وأغلقها قبل أن تبدأ هذه الانتظارة`,
    "assertion-value": (a) => `تحقّقت المهارة من ${at(a)}، فوجدت ${theirs(a.saw || t().nothingThere)}، وكانت تتوقّع ${theirs(a.wanted)}`,
    "assertion-present": (a) => `بحثت المهارة عن ${at(a)} فلم تجده على الشاشة`,
    "assertion-text": (a) => `في ${at(a)} بحثت المهارة عن ${theirs(a.wanted)} فلم تجده، والذي فيه ${theirs(a.saw || t().nothingThere)}`,
    "assertion-window": (a) => `بحثت المهارة عن نافذة باسم ${theirs(a.wanted)} فلم تكن مفتوحة، والنوافذ على الشاشة ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`,
    "assertion-process": (a) => `تحقّقت المهارة من أن ${theirs(a.wanted)} يعمل، فوجدته لا يعمل`,
    "assertion-file": (a) => `تحقّقت المهارة من وجود ${theirs(a.wanted)}، فلم تجده`,
    "assertion-gone": (a) => `توقّعت المهارة أن ${at(a)} لم يبقَ على الشاشة، فوجدته ما زال عليها`,
    "no-check": (a) => `كل خطوة نُفّذت، ولا شيء هنا يتحقق مما فعله ${theirs(a.control || t().thatControl)}، فهذه الجولة لا تدّعي أنها نجحت`,
    goneTitle: "لا يوجد مجلد في هذا العنوان، فلم يفتح دستور مكتبة.",
    goneSub: "لم يُنشأ شيء هناك ولم يُحذف شيء. إن كانت مهاراتك في مجلد آخر، فافتح دستور بلا مجلد لتستخدم المكتبة في ملفك الشخصي، أو شغّله على المجلد الذي فيه مهاراتك.",
    noDecisionsNeeded: "لم تكن هناك حاجة إلى قرار: كل خطوة فعلت ما تقوله المهارة.",
    none: "لا توجد مهارات بعد.",
    noChecks: "لا توجد تحقّقات على هذه المهارة بعد.",
    teachHint: "أرِني مهمة مرة واحدة لتصبح مهارة تشغّلها متى شئت.",
    teach: "علّم مهارة",
    teachAnother: "علّم مهارة أخرى",
    teaching: "يُسجَّل الآن. نفّذ المهمة في النافذة الأخرى، ثم اضغط {key} للإيقاف.",
    stop: "إيقاف",
    nameLabel: "اسم المهارة",
    taken: "محجوز",
    noMatch: "لا توجد مهارة بهذا الاسم.",
    activityTitle: "ما الذي شُغّل",
    activityHint: "كل تشغيل، الأحدث أولاً، مع مدّته وكيف انتهى.",
    noRuns: "لم يُشغَّل شيء بعد.",
    askTitle: "ماذا تريد أن يُنجَز؟",
    askHint: "قلها بكلماتك. سأنجزها على الشاشة مرة واحدة وأحفظ ما نجح كمهارة تشغّلها متى شئت.",
    modelTitle: "النموذج",
    modelSave: "حفظ",
    modelSaved: "تم الحفظ",
    modelSavedEmpty: "أُزيل",
    modelTest: "اختبار",
    modelTesting: "جارٍ السؤال...",
    modelTestOk: (name, ms) => `${theirs(name)} أجاب في ${num(ms)} مللي ثانية، فالعنوان يعمل.`,
    modelNoAnswer: "لم يُجب شيء على هذا العنوان، فتأكد أن النموذج يعمل وأن العنوان صحيح.",
    modelNoName: "أعطِ النموذج اسماً أولاً: العنوان وحده لا يقول أي نموذج تسأل عنه.",
    modelHttp: (status) => `أجاب العنوان برمز ${num(status)}، فهو موجود لكنه لا يجيب كما يجيب النموذج.`,
    modelNotAModel: "أجاب العنوان، لكن بما لا يُقرأ كردّ نموذج.",
    modelWhere: "من أين يأتي النموذج: Ollama أو LM Studio على هذا الجهاز. شغّله، ثم انسخ العنوان واسم النموذج الذي يعرضه.",
    modelSet: (name) => `سيستخدم ${theirs(name)}`,
    modelUnset: "لا يوجد نموذج بعد",
    modelHint: "المهارات تعمل بلا نموذج. أما اسأل فيحتاج نموذجاً: خادم يفهم صيغة OpenAI، على هذا الجهاز أو على عنوان تحدده.",
    askPlaceholder: "اكتب كلمة «hello» في الملاحظة ثم احفظها",
    askEmpty: "اكتب ما تريد مني أن أفعله. وإذا وضعت الكلمات التي تريد كتابتها بين علامتي تنصيص، أستطيع أن أتحقّق من أنها ظهرت صحيحة.",
    "ask-no-model": "لا يوجد نموذج بعد، فليس هناك ما يُسأل عنه. ضع عنواناً واسماً في الحقلين تحت الصندوق، أو علّم هذه المهارة بيدك.",
    "ask-lost": "لم يعد يعرف موضعه على الشاشة، فتوقّف بدل أن يخمّن.",
    // when: the model asked for a control that is not on the screen, so nothing was done with it
    // when: the person asked for something while Dastur itself was the only window in front
    "ask-nowindow": "لم تكن هناك نافذة أخرى لأعمل عليها: التي كانت في المقدمة هي دستور نفسه. افتح النافذة التي تريد أن أعمل عليها ثم اسألني مرة أخرى.",
    "ask-model-nocontrol": "طلب النموذج عنصراً ليس على هذه الشاشة، فلم يُعمل شيء بذلك الجواب. ربما تغيّرت الشاشة بعد أن سُئل النموذج.",
    // when: the model asked for a control that could be two of them, so the app stopped rather than guess
    "ask-model-ambiguous": "طلب النموذج عنصراً يمكن أن يكون أكثر من شيء على هذه الشاشة، فلم يُعمل شيء بذلك الجواب بدل أن يخمّن أيّها.",
    // when: the model answered, and what it said could not be read as an action at all
    "ask-model-unreadable": "أجاب النموذج، لكن بما لا أستطيع تنفيذه، فلم يُجرَّب شيء.",
    // when: under a step of an ask, the control that step actually resolved on the screen
    stepWentTo: (control, kind, program) => `ذهب إلى ${theirs(control)}${kind ? " (" + theirs(kind) + ")" : ""}${program ? " في " + theirs(program) : ""}`,
    // when: under a step of an ask, the value that step used - already masked by the app when it was a secret
    stepUsed: (said) => `استعمل ${theirs(said)}`,
    // when: a value was typed into a field that takes a secret, said by how much was typed and never by what
    usedHidden: (n) => (n === 1 ? "كُتب (مخفي، حرف واحد)" : `كُتب (مخفي، ${num(n)} حرفاً)`),
    // when: every step of an ask ran and went to a control the answer named, and the check the person's own words gave
    // did not pass
    // The same in Arabic: the check's words or, when there are none, a sentence that says so rather than a colon with
    // nothing after it.
    "ask-ran-not-met": (a) => `نُفِّذت كل الخطوات، وذهب كل منها إلى عنصر سمّاه الجواب على هذه الشاشة. لكن التحقّق الذي حدّدته كلماتك لم ينجح: ${theirs(a.why || "لم يكتب التطبيق سبباً")}. لا أستطيع أن أرى أيّ عنصر كان ينبغي للجواب أن يختاره، فلا أستطيع أن أقول لك أأخطأ الجواب في الاختيار أم فعلت الشاشة شيئاً آخر.`,
    // when: every step ran and the ask named nothing the app can check
    "ask-ran-unchecked": "نُفِّذت كل الخطوات، وذهب كل منها إلى عنصر سمّاه الجواب على هذه الشاشة. لكن كلماتك لم تقل كيف أعرف أنه نجح، فليس أمامي ما أتحقّق منه، ولا أستطيع أن أقول لك هل فعلت هذه الخطوات ما أردت.",
    "ask-gaveup": "نفدت خطواته قبل أن يُنجز ما طلبته.",
    "ask-stuck": "أعاد الشيء نفسه مراراً دون أن يتغيّر شيء، فتوقّف.",
    "ask-failed": "تعثّر في خطوة منه، فتوقّف عندها.",
    // when: the model was asked and did not answer at all, so nothing was tried - not a step that went wrong
    "ask-model-silent": "لم يُجب النموذج، فلم يُجرَّب شيء. تأكد أنه يعمل، وأن العنوان والاسم في الحقلين تحت الصندوق صحيحان.",
    "ask-stopped": "أُوقف قبل أن ينتهي.",
    "ask-needsapproval": "توقّف عند خطوة تُغيّر شيئاً، وينتظر منك الموافقة.",
    "ask-unknowncontrol": "لا شيء مكتوب على هذا الزر، فلا أستطيع أن أعرف ما يفعله الضغط عليه. أضغطه؟",
    "ask-unpredictedeffect": "لا أستطيع أن أعرف ما سيفعله الضغط على هذا العنصر. أضغطه؟",
    askUnpredictedeffectNamed: (name) => `لا أستطيع أن أعرف ما سيفعله الضغط على ${q(theirs(name))}. أضغطه؟`,
    askNeedsapprovalNamed: (name) => `الضغط على ${q(theirs(name))} يغيّر شيئًا. أفعله؟`,
    "promotion-unfinished": "لم يكتمل التشغيل.",
    "promotion-nothing-replayed": "اكتمل التشغيل لكنه لم يحفظ سجلاً لما فعله.",
    "promotion-cannot-check": "ما فعله لا يستطيع أن يتحقّق من نفسه.",
    askGo: "نفّذ",
    stopping: "جارٍ الإيقاف...",
    asking: "يُنجَز على الشاشة…",
    keptAs: (name) => `حُفظت باسم ${q(theirs(name))}`,
    notKept: "لم تُحفظ",
    empty: "",
    changes: "يغيّر شيئًا",
    foundIt: (what) => `وُجد ${what}`,
    pickFor: "أشِر إلى العنصر",
    runByPosition: "شغّلها بموضعها",
    failedStepHelp: "«اختر له» تجعل المهارة تتعلّم العنصر الذي تشير إليه. «شغّلها بموضعها» تنقر حيث سجّلتها المهارة ولو تغيّرت الشاشة، فقد تصيب غير العنصر.",
    picking: "انقر العنصر الذي يجب أن تستخدمه هذه الخطوة.",
    pickedWhat: (what) => `اخترت ${what}.`,
    pickedUse: "استخدم هذا",
    pickedLeave: "اتركه",
    retargeted: (what) => `تم التغيير: ${what}`,
    usedIt: (what) => `استُخدم «${what}»`,
    repaired: "أصلحها المُصلح",
    run: "شغّل",
    stopRun: "أوقِف",
    rename: "أعِد التسمية",
    delete: "احذف",
    deleteAsk: (name) => `حذف ${q(theirs(name))}؟ سيُحذف معها اختصارها وموعدها.`,
    deleteGo: "احذفها",
    cancel: "أبقِها",
    triggers: { manual: "يدويًا", app: "من النافذة", hotkey: "باختصار", schedule: "بجدولة" },
    keyLabel: "الاختصار",
    runsLabel: "متى تعمل",
    setKey: "اختر اختصارًا",
    pressKeys: "اضغط المفاتيح",
    removeKey: "أزِل",
    neverOnItsOwn: "عند تشغيلها فقط",
    schedDaily: (at) => `كل يوم الساعة ${num(at)}`,
    schedEvery: (n) => `كل ${num(n)} دقيقة`,
    schedWeekly: (days, at) => `أيام ${days} الساعة ${num(at)}`,
    schedDaysTwo: (a, b) => `${a} و${b}`,
    schedAnd: (name) => ` و${name}`,
    dayNames: { monday: "الاثنين", tuesday: "الثلاثاء", wednesday: "الأربعاء", thursday: "الخميس", friday: "الجمعة", saturday: "السبت", sunday: "الأحد" },
    skillCount: (n) => (n === 1 ? "مهارة واحدة" : n === 2 ? "مهارتان" : n <= 10 ? `${num(n)} مهارات` : `${num(n)} مهارة`),
    nextNow: "بعد لحظات",
    nextInMinutes: (n) => (n === 1 ? "بعد دقيقة" : n === 2 ? "بعد دقيقتين" : n <= 10 ? `بعد ${num(n)} دقائق` : `بعد ${num(n)} دقيقة`),
    nextInHours: (n) => (n === 1 ? "بعد ساعة" : n === 2 ? "بعد ساعتين" : n <= 10 ? `بعد ${num(n)} ساعات` : `بعد ${num(n)} ساعة`),
    nextInDays: (n) => (n === 1 ? "بعد يوم" : n === 2 ? "بعد يومين" : n <= 10 ? `بعد ${num(n)} أيام` : `بعد ${num(n)} يوم`),
    dailyAt: "كل يوم",
    everyMinutes: "كل فترة",
    onDays: "في أيام معينة",
    dayShort: (d) => ({ mon: "إث", tue: "ثل", wed: "أر", thu: "خم", fri: "جم", sat: "سب", sun: "أح" })[d] || d,
    minutes: "دقيقة",
    save: "احفظ",
    askNeedsWords: "اكتب الكلمات بين علامتي تنصيص، وقل كيف ستعرف أنها نجحت.",
    askNeedsWordsWhy: "حينها يكتب التطبيق تلك الكلمات بنفسه ويتحقق من النتيجة، ويُحفظ ما نجح كمهارة تشغّلها متى شئت.",
    keySet: (c) => `تعمل بـ ${c}`,
    keyCleared: "لا اختصار لها الآن",
    whenSet: (w) => `أصبحت تعمل ${w}`,
    whenCleared: "لم تعد تعمل وحدها",
    needsModifier: "أضف Ctrl أو Alt أو Shift",
    running: "قيد التشغيل...",
    waitingFor: (w) => `النافذة ${w} على الشاشة، ننتظر العنصر أن يظهر`,
    ran: (status, ms) => `تم التشغيل: ${status} في ${num(ms)} مللي ثانية`,
    notRun: "لم تُشغَّل بعد",
    // The counts are said here in the case the sentence puts them in, not in the case the shelf's badge uses: "ستنفّذ خطوتان" is
    // what a table of nominatives produces, and it reads wrong to anyone who speaks Arabic.
    firstRun: (steps, checks) =>
      `عند تشغيلها ستنفّذ ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? `${num(steps)} خطوات` : `${num(steps)} خطوة`}` +
      // After "من" the noun is genitive, so it is "تحقّق واحد" and not "تحقّقاً واحداً": the case belongs to the sentence, and the
      // sentence is where it has to be right.
      ` ثم تتحقّق من ${checks === 1 ? "تحقّق واحد" : checks === 2 ? "تحقّقين" : checks <= 10 ? `${num(checks)} تحقّقات` : `${num(checks)} تحقّقاً`}.`,
    justNow: "الآن",
    minutesAgo: (n) => (n === 1 ? "منذ دقيقة" : n === 2 ? "منذ دقيقتين" : n <= 10 ? `منذ ${n} دقائق` : `منذ ${n} دقيقة`),
    today: "اليوم",
    yesterday: "أمس",
    // Watching. The window is Arabic, so the words are: the switch and the card both.
    watchOff: "يستطيع دستور أن يلاحظ مهمة تكرّرها فيعرض عليك حفظها كمهارة. لا يراقب إلا إذا طلبت، وعلى هذا الجهاز وحده.",
    watchOn: "يراقب الآن. يحفظ الاقتراح على هذا الجهاز ولا شيء غيره، ولا يشغّل شيئاً من تلقاء نفسه.",
    watchStart: "راقب ما أكرّره",
    watchStop: "أوقِف المراقبة",
    offerTitle: "أتحفظ هذه كمهارة؟",
    offerWhy: (times, steps) => `فعلت هذا ${times === 1 ? "مرة واحدة" : times === 2 ? "مرتين" : `${num(times)} مرات`}. كمهارة تصير ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? num(steps) + " خطوات" : num(steps) + " خطوة"}، وتستطيع أن تتحقّق من نفسها.`,
    offerRefine: "هذا يحدّث مهارة عندك بالفعل.",
    offerKeep: "احفظها",
    offerNot: "ليس الآن",
    offerKept: (name) => `حُفظت «${theirs(name)}». إنها على الرف.`,
    offerDismissed: "لم تُحفظ. ولن يسأل عن هذه مرة أخرى.",
    evidenceOff: "يستطيع دستور أن يحفظ صورة لكل خطوة، فتُنظَر الجولة بعدها.",
    evidenceOn: "يحفظ صورة لكل خطوة. كل جولة تصير أطول قليلاً.",
    evidenceStart: "احفظ الصور",
    evidenceStop: "أوقِف حفظ الصور",
    stepPicture: "الصورة",
    stepNoPicture: "لا صورة لهذه الخطوة.",
    updateSays: (v) => `صدرت نسخة أحدث من دستور: ${v}`,
    updateGet: "تنزيل",
    it: "العنصر",
    inProgram: (p) => ` في ${p}`,
    foundAt: (at, size) => `عند <span class="ltr num">${esc(at)}</span> بحجم <span class="ltr num">${esc(size)}</span>`,
    noControlMatched: "لم يجد عنصرًا مطابقًا",
    ruleName: (id) => ({ geometry: "الموضع", description: "الوصف", window: "النافذة", shape: "الشكل", model: "النموذج" })[id] || t().ruleOther,
    ruleOther: "قاعدة",
    stepOpen: (p) => `افتح ${p}`,
    stepPress: (c, w) => `اضغط ${c}${w}`,
    stepFocus: (c, w) => `ضع المؤشر في ${c}${w}`,
    stepType: (c, w) => `اكتب في ${c}${w}`,
    stepClick: (c, w) => `انقر ${c}${w}`,
    stepKeys: (k) => `اضغط ${k}`,
    stepWaitWindow: (p) => `انتظر حتى يُفتح ${p}`,
    stepWaitElement: (c) => `انتظر حتى يظهر ${c}`,
    stepWaitGone: (c) => `انتظر حتى يختفي ${c}`,
    stepWaitMoment: "انتظر لحظة",
    assertWindow: (v) => `النافذة ${v} على الشاشة`,
    assertText: (v, c) => `${v} موجود في ${c}`,
    assertElement: (c) => `${c} على الشاشة`,
    assertValue: (c, v) => `${c} يعرض ${v}`,
    assertFile: (v) => `الملف ${v} موجود`,
    assertProcess: (p) => `${p} قيد التشغيل`,
    assertGone: (c) => `${c} لم يبقَ على الشاشة`,
    whyWhereRecorded: (c, w, s) => `${c} عند ${w} على ${s}، تماماً حيث وضعتها المهارة`,
    whyWindowMoved: (c, w, s) => `${c} عند ${w} داخل نافذتها، على ${s}: تحرّكت النافذة ولم يتحرّك العنصر`,
    whyScreenMoved: (c, s) => `${c} على ${s} حيث سجّلتها المهارة، وإن كانت النافذة قد تحرّكت`,
    whyById: (c) => `وُجد ${c} بمعرّف الأتمتة، فهو العنصر نفسه وإن لم تكن الشاشة هي المسجَّلة`,
    whyByName: (c, s) => `وُجد ${c} بالاسم والنوع على ${s}`,
    whyWindowRight: (w) => `النافذة ${w} على الشاشة، فالنافذة صحيحة والعنصر لم يظهر بعد`,
    whyLearnedBefore: (why, when, who) => `عُرفت هذه الشاشة من قبل: ${why} (تعلّمها في ${when} من ${who})`,
    whyUnknown: "اتُّخذ قرار في هذه الخطوة، وليست في النافذة كلمات تقول لماذا: التفصيل في السجل",
  },
};

let lang = "en";
// The skill whose delete is being confirmed, if any: the question is asked in the panel, next to the skill itself.
let confirming = null;
// The name of the skill to select as soon as the shelf is redrawn, set when one has just been taught.
let pendingSelect = null;
let state = { skills: [] };
let selected = null;
// Which skill is running right now, so its card says so: a run started from a key or from outside the window sends its
// steps too, and the card is where a person looks for "what is happening".
let runningId = null;
// What the run is waiting for, when it is waiting for something: the window it can see and the control it cannot. Cleared
// as soon as the wait ends, because a sentence that outlives its wait is worse than no sentence.
let waitingFor = null;

// Every string the page asks for is recorded as it is asked for, and every one the table does not have is kept
// separately: a computed lookup like t()[skill.status] falls back to the raw token, so a status or a note the table
// never learned shows up as an English word (or as "undefined") in an Arabic window and nothing anywhere says so. This
// is the audit for that, and it runs on the screens the checks actually draw.
// Re-run marker: the leg that reads the Arabic panel after a run went red once with pageLoaded:false, which is the page
// never drawing rather than a sentence being wrong. Nothing changed here except this note; the same logic runs again so
// the red either repeats (a real fault) or does not (an instance that did not load its page).
const askedKeys = new Set();
const missingKeys = new Set();
// The target application's words inside one of our sentences: a window title, a control's name. They stay exactly as
// they came - translating them would make the sentence wrong rather than Arabic - and they are marked as their own
// direction, because an English run inside an Arabic sentence otherwise drags the punctuation and the words around it.
const theirs = (text) => {
  const words = String(text || "");
  if (!words) return "";
  // Only what is actually left to right is marked as such. An Arabic name in an Arabic sentence needs no marking, and
  // marking it would push it the wrong way.
  return /[A-Za-z]/.test(words) ? `<bdi dir="ltr">${esc(words)}</bdi>` : esc(words);
};
// A number the reader's eye can find, in the page's own shape for numbers: digits, left to right, marked as a number.
const num = (value) => (value === null || value === undefined ? "" : `<span class="num ltr">${esc(String(value))}</span>`);
// What a check looked at, said in the window's language: the table's word for the kind of control, then the target's
// own names and nothing else. The record carries the parts, never this sentence - the word for "document" is ours and
// comes from the table, while "Text Editor" and "notepad" are the target's and stay exactly as they came.
// A list of the target's own names - the windows that were open - marked one at a time rather than as one long stretch.
// Joining them first would put an Arabic title inside a left-to-right run and push it the wrong way.
const theirList = (items) => {
  const list = Array.isArray(items) ? items.filter((x) => x && String(x).length) : [];
  if (!list.length) return "";
  return list.map(theirs).join(t().listSeparator);
};
const at = (a) => {
  const kind = ((t().controlType || {})[a.whereKind]) || t().controlTypeOther || "";
  const name = a.whereName ? ` ${theirs(a.whereName)}` : "";
  // The automation id is the target's too, and a real one is often Latin - "Edit1", "btnSend" - so it is marked the
  // way the name is, and the record's own values include it. A number like 15 needs no marking, and gets none: the
  // marking is only for what actually runs left to right.
  const id = a.whereId ? ` #${theirs(a.whereId)}` : "";
  const program = a.whereProcess ? t().inProgram(theirs(a.whereProcess)) : "";
  return `${kind}${name}${id}${program}`.trim() || t().thatControl;
};

// Why a run ended, in the window's language. A code with parameters wins when the table has one: the page formats the
// numbers and keeps the target's words as they came. A record written before any of this has only the sentence, and a
// code the table never learned is shown as it is rather than swallowed - the sweep is what catches those.
const whyOf = (x) => {
  const entry = x && x.reasonCode ? t()[x.reasonCode] : "";
  if (typeof entry === "function") return entry(x.reasonArgs || {}, x);
  return entry || (x && x.reason) || "";
};

const t = () => new Proxy(strings[lang], {
  get(table, key) {
    if (typeof key === "string") {
      askedKeys.add(key);
      if (!(key in table)) missingKeys.add(key);
    }
    return table[key];
  },
});

// What the window asked for and did not find, and whether the two tables are the same shape. "ok:<asked>" when every
// string the page reached for existed in both languages; "bad:..." naming what is missing, so the failure says which
// string and which direction.
// The instrument proving itself, the way the layout probes do: one string asked for that no table has, and the audit
// has to notice it. A probe that is not caught means the audit would not notice a real one either, and a clean reading
// from it would prove nothing.
function stringsAuditProbe() {
  const before = missingKeys.size;
  const probe = "a-string-no-table-has";
  t()[probe];
  const caught = missingKeys.has(probe);
  if (caught) missingKeys.delete(probe);
  return caught ? "caught" : "missed";
}

// Every sentence the table builds from values, rendered with something in every place a value goes. A template that
// names a field it was not given prints "undefined" or leaves a gap, and a gap in a sentence reads as a broken program
// rather than as a failure explained - which is how "أقرب ما وُجد  بدرجة" reached a screen.
function templateProblems() {
  const table = t();
  const problems = [];
  let looked = 0;
  for (const key of Object.keys(strings[lang])) {
    const value = table[key];
    if (typeof value !== "function") continue;
    // Only the sentences that are built from a record: one argument, and the body reads fields off it. A template that
    // takes words and puts them in a phrase is not a sentence with values in it, and feeding it a made-up word would
    // report a fault that is not there - a status the table does not know, or a space that is meant to be there.
    const source = String(value);
    const params = source.slice(source.indexOf("(") + 1, source.indexOf(")")).split(",").map((x) => x.trim()).filter(Boolean);
    if (params.length !== 1 || !new RegExp("\\b" + params[0] + "\\.").test(source)) continue;
    looked++;
    // Something in every place a value goes, whether the template takes one object or several words: it answers every
    // property and turns into text when it is put in a sentence.
    const arg = new Proxy({}, {
      get: (_, prop) => (prop === Symbol.toPrimitive || prop === "toString" ? () => "X" : "X"),
    });
    let out = "";
    try {
      out = String(value(...Array(Math.max(1, value.length || 1)).fill(arg)));
    } catch (e) {
      problems.push(key + " threw when it was given values");
      continue;
    }
    if (/\bundefined\b|\bNaN\b|\[object Object\]/.test(out)) problems.push(key + " prints a value it does not have");
    else {
      const bare = out.replace(/<[^>]*>/g, "");
      if (/\s{2,}|^\s|\s$/.test(bare)) problems.push(key + " leaves a gap where a value should be");
    }
  }
  return problems;
}

// The instrument proving itself, the way the string audit's probe does: one template with a hole in it is put in the
// table and the audit has to name it. A probe that is not caught means a real one would not be either.
function templateAuditProbe() {
  // A sentence built from a record, with a gap where a value goes: the same shape as the ones the audit reads.
  strings[lang].aTemplateWithAHole = (a) => `one ${a.first}  two`;
  const caught = templateProblems().some((p) => p.startsWith("aTemplateWithAHole"));
  delete strings[lang].aTemplateWithAHole;
  return caught ? "caught" : "missed";
}

function templateAuditToken() {
  const problems = templateProblems();
  const built = Object.keys(strings[lang]).filter((k) => {
    const value = strings[lang][k];
    if (typeof value !== "function") return false;
    const source = String(value);
    const params = source.slice(source.indexOf("(") + 1, source.indexOf(")")).split(",").map((x) => x.trim()).filter(Boolean);
    return params.length === 1 && new RegExp("\\b" + params[0] + "\\.").test(source);
  }).length;
  return problems.length ? `bad:${problems.join(" | ")}` : `ok:${built}`;
}

function stringsAuditToken() {
  const onlyEnglish = Object.keys(strings.en).filter((k) => !(k in strings.ar));
  const onlyArabic = Object.keys(strings.ar).filter((k) => !(k in strings.en));
  const problems = [];
  if (onlyEnglish.length) problems.push("in English only: " + onlyEnglish.join(", "));
  if (onlyArabic.length) problems.push("in Arabic only: " + onlyArabic.join(", "));
  if (missingKeys.size) problems.push("asked for and not in the table: " + [...missingKeys].join(", "));
  return problems.length ? `bad:${problems.join(" | ")}` : `ok:${askedKeys.size}`;
}
// Times are formatted here rather than in the engine, so the words around a number are in the same language as
// the screen and the number keeps its own direction.
function when(iso) {
  if (!iso) return t().notRun;
  const then = new Date(iso);
  const now = new Date();
  const mins = Math.round((now - then) / 60000);
  if (mins < 1) return t().justNow;
  if (mins < 60) return t().minutesAgo(mins);
  const clock = then.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });
  const day = (d) => d.toDateString();
  if (day(then) === day(now)) return `${t().today}، ${clock}`;
  const yesterday = new Date(now);
  yesterday.setDate(now.getDate() - 1);
  if (day(then) === day(yesterday)) return `${t().yesterday}، ${clock}`;
  if (lang === "ar") {
    const days = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];
    return `${days[then.getDay()]}، ${clock}`;
  }
  return `${then.toLocaleDateString("en-GB", { weekday: "short" })}, ${clock}`;
}

// A path in a sentence is isolated and set in its own direction, or a right-to-left line pulls the separators
// out of it and it reads as one word.
const looksLikePath = (s) => /(^[A-Za-z]:[\\/])|(^\\\\[^\\s]+)|(\/[^\s]+\/[^\s]+)/.test(String(s ?? ""));

// Text that may carry a path is escaped first, then the path inside it is isolated.
const text = (s) => {
  const whole = String(s ?? "");
  if (looksLikePath(whole)) return `<span class="ltr">${esc(whole)}</span>`;
  return esc(whole).replace(/([A-Za-z]:\\\\[^\s,;]+|\\\\[^\s,;]+)/g, '<span class="ltr">$1</span>');
};

// The library keeps a chord lower case and "+"-joined; a person reads "Ctrl Alt 9".
const chord = (s) => String(s ?? "").split("+").map((part) =>
  part.length === 1 ? part.toUpperCase() : part.charAt(0).toUpperCase() + part.slice(1)).join(" ");

// The named keys the engine accepts, so a combination is refused here rather than saved and never firing.
const allowedKeys = ["enter", "tab", "esc", "space", "backspace", "delete", "insert", "home", "end",
  "pageup", "pagedown", "up", "down", "left", "right"];

const esc = (s) => String(s ?? "").replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]));

// The bar says which key ends the lesson, because the person reading it is usually in another window by then and the
// Stop button is behind this one. The app sends the key when a lesson starts; without it the bar still reads as a
// sentence rather than a template.
let teachStopKey = "";

// The control a person pointed at for a step that failed, waiting for them to say yes. Kept outside the render so a
// redraw cannot lose it, and cleared as soon as it is used or dropped.
let pickedFor = null;
const teachingText = () => t().teaching.replace("{key}", teachStopKey || t().stop);

function applyLanguage() {
  document.documentElement.lang = lang;
  document.documentElement.dir = t().dir;
  document.getElementById("brand").textContent = t().brand;
  document.getElementById("lang").textContent = lang === "en" ? "العربية" : "English";
  // A textarea takes its example as a placeholder, the same as a text box. It used to fall through to the loop below,
  // where the example was written into it as text: the goal box then opened holding "Put the words hello into the note
  // and save it" as if the person had typed it, and Do it would have run the example as their words.
  document.querySelectorAll("input[data-t],textarea[data-t]").forEach((el) => {
    el.placeholder = t()[el.dataset.t];
  });
  // The rail keeps its words when it has the room and clips them when it does not, so the icon on its own has to be able
  // to say what it is: the label that a narrow window clips is still the label's own text, and it becomes the tooltip.
  document.querySelectorAll(".rail .nav").forEach((el) => {
    const label = el.querySelector("span");
    if (label) el.title = label.textContent;
  });
  document.querySelectorAll("[data-t]").forEach((el) => {
    if (el.tagName === "INPUT" || el.tagName === "TEXTAREA") return;
    const key = el.dataset.t;
    if (key === "teaching") { el.textContent = teachingText(); return; }
    // With no model there is nothing to work out, so the sentence promising that would be a promise the app cannot
    // keep. The one it shows instead is the program's own: show me a task once and it becomes a skill.
    if (key === "askHint" && !modelConfigured) { el.textContent = t().teachHint; return; }
    el.textContent = t()[key] ?? key;
  });
  render();
}

// A skill that has run and needed no decisions is not a skill that has never run: the two sentences are different,
// and the wrong one makes a person think the run was lost.
const hasRun = (skill) => skill.hasRun === true || (skill.hasRun === undefined && skill.status !== "never");

// Machine text - a program, a control's name, a typed value - is put in a left-to-right island: an Arabic sentence
// carrying a Latin program name must not reorder it, and a control named in Arabic must stay Arabic. The quotes are the
// language's own, because a straight quote inside Arabic text reads like a symbol that fell in.
// In an English window nothing can reorder, and the isolation span only adds a hair of space inside the quotes.
const lit = (x) => (lang === "ar" ? `<span class="ltr">${esc(x)}</span>` : esc(x));
const q = (x) => (lang === "ar" ? `«${x}»` : `"${x}"`);


// What a stopped run says. A question the app is asking the person is not a report that something was not kept: nothing
// was attempted, no button was pressed, and "It was not kept:" in front of a question reads as a verdict on work that
// never happened. Those start at "I"; the failures keep the prefix, because for them it is true.
function stopLine(message) {
  // A code whose sentence is built from what the app saw - the check's own words, the count of characters - is a
  // function in the table, and calling it with nothing to put in is how a sentence ends up printing its own source.
  // The arguments travel with the record, the same way the panel's reasons already do.
  const entry = message && message.reasonCode ? t()[message.reasonCode] : "";
  const text = typeof entry === "function"
    ? entry(message.reasonArgs || {}, message)
    : (entry || message.reason || "");
  const asking = message.reasonCode === "ask-unpredictedeffect" ||
                 message.reasonCode === "ask-unknowncontrol" ||
                 message.reasonCode === "ask-needsapproval";
  if (!asking) return `${esc(t().notKept)}: ${esc(text)}`;
  // Every other code in this view means no skill was kept, which is why the prefix is true for them. If a failure ever
  // arrives here that is not about keeping something - a press that failed, a file that would not open - it gets its own
  // sentence rather than this prefix, because the prefix would then be the borrowed clause again.
  if (message.reasonName && message.reasonCode === "ask-unpredictedeffect") return t().askUnpredictedeffectNamed(message.reasonName);
  if (message.reasonName && message.reasonCode === "ask-needsapproval") return t().askNeedsapprovalNamed(message.reasonName);
  return esc(text);
}

// A step as the fields the app sent, in the window's language. The English sentence the engine builds is still there,
// under this one in small type: it is what the run log says and what a bug report should quote.
function stepSaid(s) {
  if (!s || !s.shape) return esc(s ? s.plain || s.text : "");
  const L = t();
  const shape = s.shape;
  const control = shape.control ? q(lit(shape.control)) : L.it;
  const where = shape.program ? L.inProgram(lit(shape.program)) : "";
  switch (shape.kind) {
    case "Launch": return L.stepOpen(lit(shape.program));
    case "Invoke": return L.stepPress(control, where);
    case "Focus": return L.stepFocus(control, where);
    case "SetText": return L.stepType(control, where);
    case "Click": return L.stepClick(control, where);
    case "Keys": return L.stepKeys(lit(shape.keys));
    case "Wait":
      switch (shape.wait) {
        case "window": return L.stepWaitWindow(lit(shape.waitOn));
        case "element": return L.stepWaitElement(q(lit(shape.waitOn)));
        case "gone": return L.stepWaitGone(q(lit(shape.waitOn)));
        default: return L.stepWaitMoment;
      }
    default: return esc(s.plain || s.text);
  }
}

// The same for what a skill promises at the end. "ProcessRunning(\"notepad\")" is a function call, and a person who
// reads Arabic should not be handed one.
function assertionSaid(a, fallback) {
  if (!a) return esc(fallback || "");
  const L = t();
  const value = q(lit(a.value || ""));
  const control = a.control ? q(lit(a.control)) : L.it;
  switch (a.kind) {
    case "WindowPresent": return L.assertWindow(value);
    case "TextPresent": return L.assertText(value, control);
    case "ElementPresent": return L.assertElement(control);
    case "ElementValue": return L.assertValue(control, value);
    case "FileExists": return L.assertFile(value);
    case "ProcessRunning": return L.assertProcess(lit(a.program || a.value || ""));
    case "ElementGone": return L.assertGone(control);
    default: return esc(fallback || "");
  }
}

// The English that used to leak through the panel: the engine glued "in" and "at" into the found line and sent the note
// as a sentence. Both come from the table now. This reads the lines on the screen - not the table - and answers
// "ok:<n>" or "bad:<n>:<first>". A Latin word inside a literal (a control's name, a program, a document) is not a leak,
// so only the glue words are looked for; the step's own line is marked ltr and is left out on purpose.
const PANEL_GLUE = /\b(in|at|found|used|changes|repaired)\b/;
function panelEnglishToken() {
  const lines = [...document.querySelectorAll(".panel .steplist .what small")]
    .filter((el) => !el.classList.contains("ltr"));
  const bad = lines
    .map((el) => (el.textContent || "").replace(/\s+/g, " ").trim())
    .filter((text) => text.length > 0 && PANEL_GLUE.test(text));
  // The decision line under a run says which rule chose the control, and those five names are the window's words now.
  // A Latin word there is the same leak as one in the found line, so it is read the same way - and the line is read
  // whether or not a step found anything, because a run that found nothing still has a decision line.
  // By its own title, like the assertions: the learned entries carry a model's English prose, which is a literal and
  // not a leak, and they sit in a block of their own.
  const wantDecisions = (strings[lang] || {}).whyTitle || "Why it went there";
  const decisionBlock = [...document.querySelectorAll(".panel .assert")]
    .find((d) => ((d.querySelector(".t") || {}).textContent || "").trim() === wantDecisions);
  // Every decision line read, not only the ones that look wrong. Counting only the wrong ones made the second number
  // unable to say "I read one and it was Arabic": a window with no finished run answered "ok:2+0" and a window with an
  // English rule name answered "bad:", so the count could never be one on a screen that was right. The count is what a
  // check can require to be at least one; the wrong ones are named separately, below.
  const decided = decisionBlock
    ? [...decisionBlock.querySelectorAll(".says")]
        .map((el) => (el.textContent || "").replace(/\s+/g, " ").trim())
        .filter((text) => text.length > 0)
    : [];
  const wrongDecisions = decided.filter((text) => /[A-Za-z]{3,}/.test(text));
  const wrong = [...bad, ...wrongDecisions];
  return wrong.length ? `bad:${wrong.length}:${wrong[0]}` : `ok:${lines.length}+${decided.length}`;
}

// Whether the panel's own lines are in the window's language, as one token the app can read: "ok:<steps>+<asserts>",
// "bad:<count>:<the first line that is wrong>", or "none" when there is nothing to read. The strings table being Arabic
// is not the question - a card named "notepad note" with "open notepad" under it is all-Arabic strings and still an
// English card, which is what a fresh Arabic install showed. This asks the lines themselves.
function stepSentencesToken() {
  const arabic = /[\u0600-\u06FF]/;
  const english = /(open |type into|press |wait for |click |put the cursor|is on screen|is running)/i;
  const steps = [...document.querySelectorAll(".panel .steplist .what")]
    .map((e) => ((e.childNodes[0] || {}).textContent || "").trim());
  // The assertions section by its own title, not every list item: the decisions and the learned entries are the
  // policy's own English prose, which is a separate piece of work.
  const want = (strings[lang] || {}).assertionsTitle || "Assertions";
  const block = [...document.querySelectorAll(".panel .assert")]
    .find((d) => ((d.querySelector(".t") || {}).textContent || "").trim() === want);
  const asserts = block ? [...block.querySelectorAll("li")].map((li) => li.textContent.replace("\u2713", "").trim()) : [];
  const lines = [...steps, ...asserts];
  if (!lines.length) return "none";
  const bad = lines.filter((t) => !arabic.test(t) || english.test(t));
  return bad.length ? `bad:${bad.length}:${bad[0]}` : `ok:${steps.length}+${asserts.length}`;
}

// Why a step went where it went, in the window's language, from the fields the policy sent. A run recorded before those
// fields existed has only the English sentence, and that is what it gets: an old run still explains itself.
// What the step found, said in the window's language: the control's name, its type, the program and where it was are
// literals - what the automation tree says, and what a person pastes into a bug report - and every word between them is
// the table's. The engine used to glue this together in English ("... in notepad at 112,155 752x437"), which read as
// English prose inside an Arabic sentence.
function foundSaid(f) {
  if (!f) return "";
  const L = t();
  // A step that looked and found nothing, in the window's own words.
  if (f.missing) return esc(L.noControlMatched);
  const bits = [];
  if (f.name) bits.push(q(lit(f.name)));
  if (f.type) bits.push(lit(f.type));
  if (f.program) bits.push(L.inProgram(lit(f.program)));
  if (f.at) bits.push(L.foundAt(f.at, f.size || ""));
  return bits.join(" ");
}

function whySaid(d) {
  const w = d.why;
  if (!w || !w.kind) return esc(d.reason);
  const L = t();
  // The target's own words, marked the way the rest of the window marks them: as their own direction with bdi, not with a
  // class that forces left-to-right without isolating it. The why sentences were the last place still using the class, and
  // the leg that reads them found it - the words were Latin outside a mark the check could see.
  const control = w.control ? q(theirs(w.control)) : L.it;
  const where = w.where ? theirs(w.where) : "";
  const screen = w.screen ? theirs(w.screen) : "";
  switch (w.kind) {
    case "where-recorded": return L.whyWhereRecorded(control, where, screen);
    case "window-moved": return L.whyWindowMoved(control, where, screen);
    case "screen-moved": return L.whyScreenMoved(control, screen);
    case "by-id": return L.whyById(control);
    case "by-name": return L.whyByName(control, screen);
    // The window's own title is what is on screen, so it is passed through rather than translated.
    case "window-right": return L.whyWindowRight(q(theirs(w.control || "")));
    case "learned-before":
      // What the model said is quoted, not translated, and isolated: it is English prose inside an Arabic sentence.
      return L.whyLearnedBefore(theirs(w.learnedWhy || ""), theirs(w.learnedOn || ""), theirs(w.consultant || ""));
    // A record from before this layer existed has no kind at all, and keeps the engine's sentence: that is honest
    // history, and the window says nothing false about it. A kind this table does not know is a different thing - the
    // program sent something the window cannot say - and it says so rather than printing English at a person.
    default: return L.whyUnknown;
  }
}

function statusPill(skill) {
  // "Ran, nothing checked" is the truth for a skill that holds no check. Beside a count of checks that passed it is a
  // sentence contradicting its own numbers on the same line, and a person reads that as the card being broken - so the
  // word says what is true of this skill, and the line under it names the step nothing covered.
  const word = skill.status === "unverified" && (skill.assertions ?? 0) > 0
    ? t().unverifiedSome(skill.assertions)
    : t()[skill.status];
  return `<div class="pill ${skill.status}">${esc(word)}</div>`;
}

// "Nothing had to be decided: every step did what the skill says" is the truth about a run that ran. A run that stopped
// before its first step - a failure written by the check, a value that could not be written - has no steps to have done
// anything, and saying so there would contradict the failure printed above it. The section is left out instead.
const showWhy = (skill, decisions, learned) =>
  !hasRun(skill) || (skill.stepsRan ?? 0) > 0 || decisions.length > 0 || learned.length > 0;

// The schedule is written by the app as "every day at 09:00" or "every 60 minutes", in English. In an Arabic window a
// sentence that switches language halfway is worse than an untranslated button, so it is said again in Arabic from the
// same two shapes the app writes.
function scheduleText(skill) {
  if (!skill.schedule) return t().neverOnItsOwn;
  const at = /every day at (\d{2}:\d{2})/.exec(skill.schedule);
  const every = /every (\d+) minutes/.exec(skill.schedule);
  // Named "weekly" rather than "days": the table's own sentence has a parameter called days, and a local with the same
  // name makes a call site look like it is passing the sentence's own value straight through.
  const weekly = /every (.+?) at (\d{2}:\d{2})/.exec(skill.schedule);
  // Said from the table, in the window's language, with the count and the clock time marked as their own direction.
  // These three sentences used to be built here in Arabic, by hand, which is how a sentence with a count inside it came
  // to live outside the table, where nobody could read it in the list and no rule could see it.
  if (at) return t().schedDaily(at[1]);
  if (every) return t().schedEvery(every[1]);
  if (weekly) {
    // The days come out of the app in English ("Monday and Thursday"), so they are said again from the day tokens rather
    // than from that sentence: a window that switches language halfway through is worse than a button left in English.
    const names = weekly[1].toLowerCase().split(/,\s*| and /).map((d) => (t().dayNames || {})[d] || d);
    const said = names.length === 1 ? names[0]
      : names.length === 2 ? t().schedDaysTwo(names[0], names[1])
        : names.slice(0, -1).join(t().listSeparator || ", ") + t().schedAnd(names[names.length - 1]);
    return t().schedWeekly(esc(said), weekly[2]);
  }
  return skill.schedule;
}

// When the next run is, said in the window's own words from the instant Windows reports. It used to be a sentence built
// by the app in English and in this machine's date format - "next 12/28/2026 09:15:00" - which sat inside an Arabic line
// as English and a date nobody reads.
function whenNext(iso) {
  if (!iso) return "";
  const then = new Date(iso);
  if (isNaN(then)) return "";
  const mins = Math.round((then - Date.now()) / 60000);
  if (mins <= 0) return t().nextNow;
  if (mins < 60) return t().nextInMinutes(mins);
  const hours = Math.round(mins / 60);
  if (hours < 24) return t().nextInHours(hours);
  return t().nextInDays(Math.round(hours / 24));
}

function card(skill, index) {
  // A run that stopped has no time to show; printing 0 ms would read as "instant" instead of "did not finish".
  // A skill that has never run says so once, in the badge: repeating it under the name spends a line on nothing.
  const meta = skill.status === "never"
    ? ""
    : skill.ms > 0
      ? `${esc(when(skill.lastRunAt))} · <span class="num ltr">${skill.ms} ms</span>`
      : esc(when(skill.lastRunAt));
  const why = skill.status === "failed" && whyOf(skill) ? `<div class="why">${whyOf(skill)}</div>` : "";
  // Reachable without a mouse: the shelf is the whole app for someone who does not use one.
  return `<div class="card ${index === selected ? "sel" : ""}" data-i="${index}" data-run="${esc(skill.lastRunId || "")}" tabindex="0" role="button">
    <div class="top">
      <div><h3>${esc(skill.name)}</h3>${meta ? `<div class="meta">${meta}</div>` : ""}${why}</div>
      ${skill.id === runningId ? `<div class="pill running">${esc(t().running)}</div>` : statusPill(skill)}
    </div>
    <div class="foot">
      <span>${esc(t().steps(skill.steps))} · ${esc(t().assertions(skill.assertions))}</span>
      ${skill.hotkey ? `<span class="key ${skill.hotkeyProblem ? "taken" : ""}" title="${esc(skill.hotkeyProblem || "")}">${esc(chord(skill.hotkey))}${skill.hotkeyProblem ? " · " + esc(t().taken) : ""}</span>` : ""}
      ${skill.schedule ? `<span class="sched">${scheduleText(skill)}${skill.scheduleNextAt ? " · " + whenNext(skill.scheduleNextAt) : ""}</span>` : ""}
    </div>
  </div>`;
}

// The one check worth offering at the end of a recording: a sentence in the window's words, and two answers. It appears
// once, where the result of the recording already is, and never on a schedule - the app only sends it when a run has
// shown the check would have failed, or when the check has not been declined.
// The offer on screen, so a complaint about an answer can put the same question back rather than taking it away.
let openOffer = null;

function showCheckOffer(id, offer) {
  const box = document.getElementById("checkOffer");
  if (!box) return;
  if (!id || !offer) {
    box.hidden = true;
    box.innerHTML = "";
    openOffer = null;
    return;
  }
  openOffer = { id, offer };
  // What this offer is about, on the element: the page answers with the name it was given, and anything reading the page
  // can answer the same way instead of working out a name of its own.
  box.dataset.describes = offer.describes || "";
  box.hidden = false;
  box.innerHTML = `<span>${esc(t().offerSaid(offer.kind, lit(offer.control || offer.value || ""), offer.wouldFail))}</span>` +
    `<button id="offerAdd">${esc(t().offerAdd)}</button><button id="offerLater">${esc(t().offerLater)}</button>`;
  const send = (answer) => () => {
    box.hidden = true;
    if (window.chrome?.webview) {
      window.chrome.webview.postMessage({ type: "check-answer", id, describes: offer.describes, answer });
    }
  };
  document.getElementById("offerAdd").onclick = send("add");
  document.getElementById("offerLater").onclick = send("not-now");
}

function panel(skill) {
  const title = document.getElementById("panelTitle");
  const verdict = document.getElementById("panelVerdict");
  const body = document.getElementById("panelBody");

  if (!skill) {
    document.getElementById("rename").hidden = true;
    document.getElementById("remove").hidden = true;
    title.textContent = "";
    verdict.innerHTML = "";
    body.innerHTML = `<div class="empty">${esc(t().empty)}</div>`;
    return;
  }

  // The controls belong to the skill on screen, so they are drawn with it and hidden when nothing is selected.
  document.getElementById("rename").hidden = false;
  document.getElementById("remove").hidden = false;
  title.textContent = skill.name;
  // What happened, then why, on two lines rather than two columns: side by side the reason was a narrow strip beside a
  // count that broke in half ("Failed in 5 ms · 2 / assertions"), and the dot sat between the two lines belonging to
  // neither of them.
  // A run that was refused leaves no record, so the verdict below is the run before it. Said first, and said as a
  // fact about this skill, or the panel reads as a skill that worked when the last thing asked of it never started.
  const refused = skill.refusedAt
    ? `<div class="why refused">${t().notRunAt(esc(skill.refusedAt))}</div>`
    : "";
  verdict.innerHTML = refused + `<div class="line"><span class="dot ${skill.status}"></span><span>${
    skill.status === "never" ? esc(t().notRun) : `${t().verdict(skill.status, skill.ms, skill.assertions)} · ${t().assertions(skill.assertions)}`
  }</span></div>${(skill.status === "failed" || skill.status === "unverified") && whyOf(skill)
    // An unverified run has a reason too, and it is the one a person can act on: which step nothing here checks. The
    // panel used to print it only for a failure, so a run that could not say it worked showed a verdict and no account
    // of what it could not establish - which reads as a window that has nothing more to say.
    ? `<div class="why">${whyOf(skill)}</div>`
    : ""}${
    // A skill that has never run has no verdict, no decisions and no reason, and three empty sections read as a run that
    // said nothing. What it does have is what it will do, which is the thing a person wants to know before pressing Run.
    skill.status === "never"
      ? `<div class="fresh">${t().firstRun(skill.steps, skill.assertions)}</div>`
      : ""}`;

  // A step that stopped the run is marked, and the step that stopped it says what it was called with: the control it
  // resolved and the value it used. The step's own description above says what was asked for; this is what answered,
  // and a person cannot fix a step they cannot see the two sides of.
  const steps = skill.stepDetail.map((s) => {
    const failed = skill.failedStep === s.index;
    return `<div class="step${failed ? " failed" : ""}">
      <div class="n ${failed ? "bad" : s.state}">${s.index}</div>
      <div class="what">${stepSaid(s)}<small class="ltr">${esc(s.text)}</small>${
        s.note ? `<small class="note">${esc(t()[s.note] || s.note)}</small>` : ""
      }${s.found ? `<small class="found">${t().foundIt(foundSaid(s.found))}</small>` : ""}${
        s.usedSecret ? `<small class="found hidden">${esc(t().usedIt(t().usedHidden(s.usedChars)))}</small>`
          : s.used ? `<small class="found">${esc(t().usedIt(s.used))}</small>` : ""
      }${s.picture ? `<button class="btn quiet shot" data-step="${s.index - 1}">${esc(t().stepPicture)}</button>` : ""}${
        s.ms > 0 ? `<small class="num ltr">${s.ms} ms</small>` : ""}${
        failed ? `<button class="btn quiet pick" data-step="${s.index - 1}">${esc(t().pickFor)}</button>` +
                 `<button class="btn quiet position" data-step="${s.index - 1}">${esc(t().runByPosition)}</button>` +
                 // Two buttons that do different things to the person's desktop, and until now neither said what it would
                 // do or what it would cost. The sentence is under both, because it is about choosing between them.
                 `<small class="helped">${esc(t().failedStepHelp)}</small>` : ""
      }</div>
    </div>`;
  }).join("");

  const shapes = skill.assertionShapes || [];
  const assertions = skill.assertionText
    .map((a, i) => `<li><span class="tick">✓</span>${shapes[i] ? assertionSaid(shapes[i], a) : text(a)}</li>`)
    .join("");

  // A green tick beside "Failed" is the window saying two things at once. The mark follows the run.
  const mark = (status) => status === "failed" ? `<span class="tick failed">✕</span>`
    : status === "paused" ? `<span class="tick paused">–</span>`
    : `<span class="tick ${status === "healed" ? "heal" : ""}">✓</span>`;
  const history = skill.history.map((h) => `<li>${mark(h.status)}${esc(when(h.atIso))} · ${esc(t()[h.status])}${h.ms > 0 ? ` · <span class="num ltr">${h.ms} ms</span>` : ""}</li>`).join("");

  // The head of the line is what happened to the step; the sentence under it says why. Laid out as one block so the
  // tick stays beside the head instead of floating between two wrapped lines.
  const decisions = (skill.decisions || []).map((d) => `<li class="decision">
      <span class="tick">•</span>
      <div class="d">
        <span class="says"><span class="num ltr">${d.step}</span> · ${esc(t().ruleName(d.rule))} · <span class="num ltr">${Math.round(d.confidence * 100)}%</span>${d.learned ? " · " + esc(t().learnedTitle.toLowerCase()) : ""}</span>
        <small>${whySaid(d)}</small>
      </div></li>`).join("");

  const learned = (skill.learned || []).map((l) => `<li class="decision">
      <span class="tick heal">✦</span>
      <div class="d">
        <span class="says"><span class="num ltr">${l.step}</span> · ${esc(l.why)}</span>
        <small>${esc(l.consultant)} · <span class="num ltr">${Math.round(l.confidence * 100)}%</span></small>
      </div></li>`).join("");

  const keyText = skill.hotkey
    ? chord(skill.hotkey) + (skill.hotkeyProblem ? " · " + t().taken : "")
    : t().setKey;
  // The schedule is a sentence with a count and a clock time in it, and those are marked, so this is markup: the chip
  // draws it as markup below. What the app itself wrote ("in 3 hours") is escaped where it is added, because that part
  // is the app's words and not the table's.
  const whenText = skill.schedule
    ? scheduleText(skill) + (skill.scheduleNextAt ? " · " + whenNext(skill.scheduleNextAt) : "")
    : t().neverOnItsOwn;
  const sets = `<div class="sets">
      <div class="set"><span class="lab">${esc(t().keyLabel)}</span>
        <button class="chip ${skill.hotkeyProblem ? "taken" : ""}" id="setKey" title="${esc(skill.hotkeyProblem || "")}">${esc(keyText)}</button>
        ${skill.hotkey ? `<button class="btn quiet" id="clearKey">${esc(t().removeKey)}</button>` : ""}
      </div>
      <div class="set"><span class="lab">${esc(t().runsLabel)}</span>
        <button class="chip" id="setWhen">${whenText}</button>
      </div>
    </div>
    <div class="whenform" id="whenForm" hidden></div>`;

  const confirm = confirming === skill.id ? `<div class="confirm">
      <span>${t().deleteAsk(skill.name)}</span>
      <button class="btn danger" id="deleteGo">${esc(t().deleteGo)}</button>
      <button class="btn quiet" id="deleteKeep">${esc(t().cancel)}</button>
    </div>` : "";

  body.innerHTML = (shotSrc
      ? `<div class="shotbox"><img src="${shotSrc}" alt="${esc(t().stepPicture)}" /></div>`
      : "") + confirm + sets + `
    <div class="assert" style="margin-top:0;border-top:0;padding-top:0">
      <div class="t">${esc(t().stepsTitle)}</div>
      <div class="steplist" style="margin-top:8px">${steps}</div>
    </div>
    ${showWhy(skill, decisions, learned) ? `<div class="assert">
      <div class="t">${esc(t().whyTitle)}</div>
      <ul>${decisions || `<li>${esc(hasRun(skill) ? t().noDecisionsNeeded : t().noDecisions)}</li>`}</ul>
    </div>` : ""}
    ${learned ? `<div class="assert"><div class="t">${esc(t().learnedTitle)}</div><ul>${learned}</ul></div>` : ""}
    <div class="assert" data-part="checks">
      <div class="t">${esc(t().assertionsTitle)}</div>
      <ul>${assertions || `<li>${esc(t().noChecks)}</li>`}</ul>
    </div>
    <div class="assert">
      <div class="t">${esc(t().historyTitle)}</div>
      <ul>${history || `<li>${esc(t().notRun)}</li>`}</ul>
    </div>`;
  // What they pointed at, offered as a change to that one step. It lives here for the same reason the pick button does:
  // the panel's body and the skill are both in scope here. In the shelf's render it was neither - "skill is not defined"
  // on every draw that had an offer to show, which is why a pick that read the right control offered nothing at all.
  // The step is rewritten, not annotated: a skill that collects "use this instead" overrides stops being readable, and
  // what it used before is in that run's history.
  if (pickedFor && pickedFor.id === skill.id && !pickedFor.picking) {
    const block = document.createElement("div");
    block.className = "picked";
    block.innerHTML = `<span>${esc(pickedFor.found ? t().pickedWhat(pickedFor.said) : pickedFor.said)}</span>` +
      (pickedFor.found ? `<button class="btn primary" id="pickedUse">${esc(t().pickedUse)}</button>` : "") +
      `<button class="btn quiet" id="pickedLeave">${esc(t().pickedLeave)}</button>`;
    body.prepend(block);
    const use = document.getElementById("pickedUse");
    if (use) use.addEventListener("click", () => {
      const change = pickedFor;
      pickedFor = null;
      if (window.chrome?.webview) {
        window.chrome.webview.postMessage({ type: "retarget", id: change.id, index: String(change.index), target: change.target });
      }
    });
    document.getElementById("pickedLeave").addEventListener("click", () => { pickedFor = null; render(); });
  }


  // The button on a step that stopped the run: pressing it starts pointing at the control this step should use. It
  // lives here, where the panel's body and the skill are both in scope - in the shelf's render it was neither, and the
  // page threw on every draw, which left the whole panel blank and the shelf looking fine.
  body.querySelectorAll(".shot").forEach((el) => el.addEventListener("click", () => {
    if (window.chrome?.webview) {
      window.chrome.webview.postMessage({ type: "step-picture", id: skill.id, index: String(el.dataset.step) });
    }
  }));

  // The step that stopped, run where it was recorded instead of by name. The whole skill runs again: a run cannot be
  // resumed halfway, and a person who presses this wants the task done, not a lecture about the middle of it.
  body.querySelectorAll(".position").forEach((el) => el.addEventListener("click", () => {
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "run-by-position", id: skill.id });
  }));

  body.querySelectorAll(".pick").forEach((el) => el.addEventListener("click", () => {
    const stepIndex = Number(el.dataset.step);
    pickedFor = { id: skill.id, index: stepIndex, target: "", said: "", found: false, picking: true };
    panel(skill);
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "pick", id: skill.id, index: String(stepIndex) });
  }));


  document.getElementById("rename").onclick = () => startRename(skill);
  document.getElementById("remove").onclick = () => {
    confirming = skill.id;
    render();
  };
  const go = document.getElementById("deleteGo");
  if (go) go.onclick = () => {
    go.disabled = true;
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "delete", id: skill.id });
  };
  const keep = document.getElementById("deleteKeep");
  if (keep) keep.onclick = () => {
    confirming = null;
    render();
  };

  document.getElementById("setKey").onclick = () => captureKey(skill);
  const clear = document.getElementById("clearKey");
  if (clear) clear.onclick = () => {
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "hotkey", id: skill.id, chord: "" });
  };
  document.getElementById("setWhen").onclick = () => scheduleForm(skill);
}

// The next key press is the shortcut: the page listens once, builds the combination the engine understands
// ("ctrl+alt+9"), and sends it. A bare key is refused here, because a global shortcut without a modifier swallows
// that key everywhere on the machine.
function captureKey(skill) {
  const btn = document.getElementById("setKey");
  btn.classList.add("listening");
  btn.textContent = t().pressKeys;

  const stop = () => window.removeEventListener("keydown", onKey, true);
  function onKey(ev) {
    ev.preventDefault();
    ev.stopPropagation();
    if (ev.key === "Escape") { stop(); render(); return; }
    if (["Control", "Alt", "Shift", "Meta", "CapsLock"].includes(ev.key)) return;

    const mods = [];
    if (ev.ctrlKey) mods.push("ctrl");
    if (ev.altKey) mods.push("alt");
    if (ev.shiftKey) mods.push("shift");
    if (ev.metaKey) mods.push("win");
    if (!mods.length) {
      btn.textContent = t().needsModifier;
      return;
    }

    let key = ev.key.toLowerCase();
    if (key === " ") key = "space";
    else if (key === "escape") key = "esc";
    else if (key.length > 1 && !/^f([1-9]|1[0-9]|2[0-4])$/.test(key) && !allowedKeys.includes(key)) {
      btn.textContent = t().needsModifier;
      return;
    }

    stop();
    if (window.chrome?.webview) {
      window.chrome.webview.postMessage({ type: "hotkey", id: skill.id, chord: mods.join("+") + "+" + key });
    }
  }

  window.addEventListener("keydown", onKey, true);
}

// When it runs on its own: nothing, every day at a time, or every so many minutes. The same two shapes the command
// line takes, because a window that speaks a different language than the command line is two products.
function scheduleForm(skill) {
  const box = document.getElementById("whenForm");
  box.hidden = false;
  const current = skill.schedule || "";
  const every = /every (\d+) minutes/.exec(current);
  const at = /every day at (\d{2}:\d{2})/.exec(current);
  const daysAt = /every (.+?) at (\d{2}:\d{2})/.exec(current);
  const chosen = daysAt ? daysAt[1].toLowerCase().split(/,\s*| and /).map((d) => d.slice(0, 3)) : [];
  const dayBoxes = ["mon", "tue", "wed", "thu", "fri", "sat", "sun"]
    .map((d) => `<label class="day"><input type="checkbox" value="${d}"${chosen.includes(d) ? " checked" : ""}>${esc(t().dayShort(d))}</label>`)
    .join("");
  box.innerHTML = `
    <select id="whenKind">
      <option value="off">${esc(t().neverOnItsOwn)}</option>
      <option value="daily">${esc(t().dailyAt)}</option>
      <option value="days">${esc(t().onDays)}</option>
      <option value="every">${esc(t().everyMinutes)}</option>
    </select>
    <span class="days" id="whenDays" hidden>${dayBoxes}</span>
    <input id="whenTime" type="time" value="${(daysAt ? daysAt[2] : null) || (at ? at[1] : "09:00")}">
    <input id="whenEvery" type="number" min="5" max="1440" step="5" value="${every ? every[1] : 60}">
    <span class="lab" id="whenMinutes" hidden>${esc(t().minutes)}</span>
    <button class="btn primary" id="whenSave">${esc(t().save)}</button>
    <button class="btn quiet" id="whenCancel">${esc(t().cancel)}</button>`;

  const kind = document.getElementById("whenKind");
  const time = document.getElementById("whenTime");
  const everyBox = document.getElementById("whenEvery");
  const dayBox = document.getElementById("whenDays");
  kind.value = every ? "every" : daysAt ? "days" : at ? "daily" : "off";
  const sync = () => {
    dayBox.hidden = kind.value !== "days";
    time.hidden = kind.value !== "daily" && kind.value !== "days";
    everyBox.hidden = kind.value !== "every";
    document.getElementById("whenMinutes").hidden = kind.value !== "every";
  };
  kind.onchange = sync;
  sync();

  document.getElementById("whenCancel").onclick = () => { box.hidden = true; box.innerHTML = ""; };
  document.getElementById("whenSave").onclick = () => {
    // A set of days, in the shape the command line takes: "weekly mon,thu 09:00". The days come out of the form in the
    // order a week runs rather than the order they were ticked, so the sentence reads the same however it was built.
    const ticked = Array.from(dayBox.querySelectorAll("input:checked")).map((i) => i.value);
    const order = ["mon", "tue", "wed", "thu", "fri", "sat", "sun"];
    const days = order.filter((d) => ticked.includes(d));
    const when = kind.value === "daily" ? `daily ${time.value || "09:00"}`
      : kind.value === "days" ? (days.length ? `weekly ${days.join(",")} ${time.value || "09:00"}` : "off")
        : kind.value === "every" ? `every ${Math.max(5, Math.min(1440, Number(everyBox.value) || 60))}`
          : "off";
    box.hidden = true;
    box.innerHTML = "";
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "schedule", id: skill.id, when });
  };
}

// Renaming happens on the name itself: the title becomes a box with the old name in it, Enter keeps the new one,
// Escape leaves it alone. Nothing is written until Enter, so a stray keystroke changes nothing.
function startRename(skill) {
  const title = document.getElementById("panelTitle");
  const box = document.createElement("input");
  box.className = "renamebox";
  box.value = skill.name;
  title.replaceChildren(box);
  box.focus();
  box.select();
  let done = false;
  const finish = (keep) => {
    if (done) return;
    done = true;
    const name = box.value.trim();
    if (keep && name && name !== skill.name && window.chrome?.webview) {
      window.chrome.webview.postMessage({ type: "rename", id: skill.id, name });
    }
    render();
  };
  box.addEventListener("keydown", (e) => {
    if (e.key === "Enter") finish(true);
    if (e.key === "Escape") finish(false);
  });
  box.addEventListener("blur", () => finish(true));
}

let view = "skills";

function show(next) {
  view = next;
  const skills = next === "skills";
  document.getElementById("activityview").hidden = next !== "activity";
  if (next === "activity") renderRuns();

  // One thing on screen at a time: the shelf, or the ask. Leaving the shelf's heading and its panel behind while the
  // ask is open is what a half-finished view looks like.
  document.querySelector("main.main").hidden = !skills;
  document.querySelector(".head").hidden = !skills;
  document.getElementById("grid").hidden = !skills;
  document.querySelector(".panel").hidden = !skills;
  document.getElementById("askview").hidden = next !== "ask";
  if (!skills) document.getElementById("teaching").hidden = true;

  // The guidance appears when the view does, not only once someone has typed: a first-time person opening Ask should
  // know what a usable sentence looks like before writing one, rather than after being told their sentence was not it.
  if (next === "ask" && window.chrome?.webview) {
    window.chrome.webview.postMessage({ type: "goal-check", goal: document.getElementById("askGoal").value || "" });
  }

  document.querySelectorAll(".rail .nav").forEach((el) => el.classList.remove("active"));
  document.getElementById(next === "ask" ? "navAsk" : next === "activity" ? "navActivity" : "navSkills")
    .classList.add("active");
  if (!skills) document.getElementById("askGoal").focus();
}

// The model fields show what is saved and say, in the language being read, whether Ask has a model at all. A person
// who installed the .exe cannot set an environment variable, so this is the only place they can name one.
let modelNote = "";
// Whether a model is set up, kept outside the render function that reads the state: the language pass runs before the
// first state message arrives, and reading a name that only exists inside that function stopped the whole page dead -
// the window never drew at all. A flag declared here is false until the state says otherwise, which is also the
// truth for the guidance: with no model, the box asks for the task once.
let modelConfigured = false;

// What the Test button last said, kept here rather than written straight into the line: the line is redrawn from the
// state whenever anything changes, and a result written straight into it was gone by the next redraw - the check caught
// it reading "Saved" after a Test that had failed.
let modelTestNote = { text: "", ok: false };

function renderModel() {
  const url = document.getElementById("modelUrl");
  const name = document.getElementById("modelName");
  const line = document.getElementById("modelState");
  if (!url || !name || !line) return;
  const model = state.model || { url: "", name: "", configured: false };
  modelConfigured = !!model.configured;
  if (document.activeElement !== url) url.value = model.url || "";
  if (document.activeElement !== name) name.value = model.name || "";
  const askSub = document.querySelector('#askview .sub[data-t="askHint"]');
  if (askSub) askSub.textContent = model.configured ? t().askHint : t().teachHint;
  const status = model.configured ? t().modelSet(model.name) : t().modelUnset;
  if (modelTestNote.text) {
    line.className = "mstate" + (modelTestNote.ok ? " ok" : " bad");
    // The sentence carries the model's name, marked so a Latin name stays its own direction inside an Arabic line.
    line.innerHTML = modelTestNote.text;
    // And the answer itself as a code, so a check in either language can say which answer it got without matching
    // English words: the sentence is for the person, the code is for the check.
    line.dataset.code = modelTestNote.code || "";
    return;
  }
  line.dataset.code = "";
  line.className = "mstate" + (model.configured ? " ok" : "");
  // The name in this line is marked, so the line is drawn as markup: a Latin name in an Arabic sentence keeps its own
  // direction only if it is inside a bdi, and textContent would print the bdi as text.
  line.innerHTML = modelNote ? `${esc(modelNote)} · ${status}` : status;

  const about = document.getElementById("libraryNote");
  if (about) {
    const said = state.libraryNote || "";
    if (about.textContent !== said) about.textContent = said;
    about.hidden = !said;
  }
}

function renderRuns() {
  const list = document.getElementById("runs");
  const runs = state.runs || [];
  if (!runs.length) {
    list.innerHTML = `<li class="noruns">${esc(t().noRuns)}</li>`;
    return;
  }

  list.innerHTML = runs.map((r) => {
    // Every run opens: the steps it took, how long each one was, and the sentence that says why it went where it
    // went. What a person does after a failure is look for the step that stopped it, and this is where it is.
    const steps = (r.steps || []).map((s) => `
      <div class="rs${s.ok === false ? " bad" : ""}">
        <span class="n">${s.n}</span>
        <span class="nm">${esc(s.name)}</span>
        <span class="t ltr">${s.ms} ms</span>
        ${s.why ? `<div class="why">${esc(s.why)}</div>` : ""}
      </div>`).join("");
    const openable = steps ? ` tabindex="0" role="button"` : "";
    return `
    <li class="run${steps ? " openable" : ""}"${openable}>
      <span class="dot ${esc(r.status)}"></span>
      <span class="what">
        <b>${esc(r.skillName)}</b>
        <small>${esc(r.at)}${r.trigger && t().triggers[r.trigger] ? " · " + esc(t().triggers[r.trigger]) : ""}</small>
        ${r.status === "failed" && whyOf(r) ? `<div class="why">${whyOf(r)}</div>` : ""}
      </span>
      <span class="verdict2">${esc(r.text)}${r.ms > 0 ? ` · <span class="ltr">${r.ms} ms</span>` : ""}</span>
      ${steps ? `<div class="runsteps" hidden>${steps}</div>` : ""}
    </li>`;
  }).join("");

  // A run with no steps in its record stays shut rather than opening on nothing.
  list.querySelectorAll(".run.openable").forEach((el) => {
    const box = el.querySelector(".runsteps");
    const toggle = () => {
      box.hidden = !box.hidden;
      el.classList.toggle("open", !box.hidden);
    };
    el.addEventListener("click", toggle);
    el.addEventListener("keydown", (e) => {
      if (e.key === "Enter" || e.key === " ") { e.preventDefault(); toggle(); }
    });
  });
}

// The page says when it has drawn, so the app's "the page has drawn" report is the page's own answer instead of a
// guess made the moment the data was handed over. Set on every render, after the shelf is actually in the document.
// The folder a person named is not there. The app calls this as well as sending it in the state, because a view that
// depends on one message arriving is a view that can be empty while the app is sure it said something - which is exactly
// what the first version did on the installed build.
window.dasturMissingLibrary = function (path) {
  const app = document.querySelector(".app");
  if (app) app.hidden = true;
  const gone = document.getElementById("goneview");
  if (!gone) return false;
  gone.hidden = false;
  const line = document.getElementById("goneLine");
  const where = document.getElementById("gonePath");
  const sub = document.getElementById("goneSub");
  // The three sentences are the window's, not the page's: this view is the first thing a person sees when their folder
  // is gone, and it used to be English in every language because the sentences were written here instead of in the
  // table. The address is the one thing on it that is not language.
  if (line) line.textContent = t().goneTitle;
  if (where) where.textContent = path || "";
  if (sub) sub.textContent = t().goneSub;
  document.body.dataset.drawn = "0";
  return true;
};

function render() {
  // The folder a person named is not there. The page says so in its own face and nothing else on it is drawn: there is
  // no shelf to draw, because there is no library.
  if (state.libraryMissing) {
    window.dasturMissingLibrary(state.libraryMissingPath);
    return;
  }
  renderUpdate();
  renderWatch();
  renderEvidence();
  renderOffer();
  renderShelf();
  renderRunning();
  document.body.dataset.drawn = String(state.skills.length);
}

// Which skill is going, in the title bar, so the answer to "what is it doing" does not depend on which view is open.
// The word is the same one the card's pill uses, without the dots a pill can carry: this is a sentence with a name on
// the end of it.
// Whether a newer Dastur exists, as the app heard it. The page shows the version the app compared and the address the
// app will hand to the browser - it decides nothing about updates itself, and it never counts the days since it asked.
function renderUpdate() {
  const bar = document.getElementById("updatebar");
  if (!bar) return;
  const text = document.getElementById("updateText");
  // What this build is, on the element, so the check can read the number the window is comparing against.
  text.dataset.running = state.version || "";
  const update = state.update || null;
  const button = document.getElementById("updateGet");
  if (!update) {
    bar.hidden = true;
    button.dataset.url = "";
    return;
  }
  text.innerHTML = t().updateSays(`<span class="ltr num">${esc(update.version || "")}</span>`);
  button.dataset.url = update.download || "";
  bar.hidden = false;
}

// The watch switch, and the card a repeat turns into. Both are drawn from the app's own state, so a switch that says
// "watching" is a switch the app is actually watching behind.
function renderWatch() {
  const on = !!state.observing;
  document.getElementById("watchText").textContent = on ? t().watchOn : t().watchOff;
  const button = document.getElementById("watchToggle");
  button.textContent = on ? t().watchStop : t().watchStart;
  button.dataset.on = String(on);
}

function renderEvidence() {
  const on = !!state.evidence;
  document.getElementById("evidenceText").textContent = on ? t().evidenceOn : t().evidenceOff;
  const button = document.getElementById("evidenceToggle");
  button.textContent = on ? t().evidenceStop : t().evidenceStart;
  button.dataset.on = String(on);
}

let currentOffer = null;
let shotSrc = "";

function renderOffer() {
  const box = document.getElementById("offer");
  const pending = (state.proposals || [])[0] || null;
  currentOffer = pending;
  box.hidden = !pending;
  if (!pending) return;
  document.getElementById("offerTitle").textContent = t().offerTitle;
  document.getElementById("offerName").textContent = pending.name;
  // Markup, because the sentence carries counts inside a frame: a number pasted into a right-to-left line is what num()
  // is for, and textContent would print the mark instead of making it.
  document.getElementById("offerWhy").innerHTML =
    t().offerWhy(pending.seen, pending.steps) + (pending.refines ? " " + esc(t().offerRefine) : "");
}

function renderRunning() {
  const box = document.getElementById("running");
  const skill = (state.skills || []).find((s) => s.id === runningId);
  if (!skill) {
    box.hidden = true;
    box.innerHTML = "";
    return;
  }
  box.hidden = false;
  box.innerHTML = `<span class="dot running"></span><span>${esc(t().running.replace(/\.+$/, ""))} ${esc(skill.name)}</span>`;
  // The wait is the only time a run can sit still for seconds, and the program knows why it is sitting still.
  if (waitingFor && waitingFor.window) {
    const said = document.createElement("span");
    said.className = "waiting";
    said.innerHTML = ` \u00b7 ${t().waitingFor(theirs(waitingFor.window))}`;
    box.append(said);
  }
  box.title = skill.name;
  box.onclick = () => {
    const at = (state.skills || []).findIndex((s) => s.id === runningId);
    if (at >= 0) { selected = at; show("skills"); render(); }
  };
}

function renderShelf() {
  const grid = document.getElementById("grid");
  const sub = document.getElementById("sub");
  renderModel();

  // The panel is about the chosen skill, so one is chosen: opening the window with a panel about a card that is not
  // marked is the window saying two things at once, and the first thing a person sees is which one it is about.
  if (selected === null && state.skills.length) selected = 0;

  if (!state.skills.length) {
    sub.textContent = "";
    grid.innerHTML = `<div class="empty" style="grid-column:1/-1">
      <p>${esc(t().none)}</p>
      <p class="hint">${esc(t().teachHint)}</p>
      <button class="btn primary" id="teach">${esc(t().teach)}</button>
    </div>`;
    document.getElementById("teach").addEventListener("click", () => {
      if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "teach" });
    });
    panel(null);
    return;
  }

  // What he has, not where it lives: the folder is one press away, behind "Open the folder".
  const n = state.skills.length;
  // Arabic counts in bands, and one and two are said without a numeral: "مهارة واحدة", not "1 مهارة واحدة".
  // The count of skills, said from the table like every other sentence with a number in it: built here it was outside
  // the list a person reads and outside the rule that marks values, and it was the only sentence on the shelf that was.
  sub.innerHTML = t().skillCount(n);
  const needle = (document.getElementById("find").value || "").trim().toLowerCase();
  // What the skill does, not only what it is called: a person looking for the one that saves their note types "save"
  // and expects to find it even when the skill is called something else.
  const says = (skill) => [skill.name, ...(skill.stepDetail || []).map((s) => `${s.plain} ${s.text}`)]
    .join(" ").toLowerCase();
  const shown = state.skills
    .map((skill, i) => ({ skill, i }))
    .filter(({ skill }) => !needle || says(skill).includes(needle));

  // What a person uses should be where they can reach it: the shelf is ordered by when each skill last ran, and a skill that
  // has never run goes after the ones that have. Inside each group the names are sorted in the window's own language, so an
  // Arabic shelf reads in Arabic order rather than in whatever order the folder happened to give.
  const byUse = (a, b) => {
    const ra = a.skill.lastRunAt || "";
    const rb = b.skill.lastRunAt || "";
    if (ra !== rb) {
      if (!ra) return 1;
      if (!rb) return -1;
      return rb.localeCompare(ra);
    }
    return (a.skill.name || "").localeCompare(b.skill.name || "", lang === "ar" ? "ar" : "en");
  };
  shown.sort(byUse);

  if (!shown.length) {
    grid.innerHTML = `<div class="empty" style="grid-column:1/-1">${esc(t().noMatch)}</div>`;
    panel(null);
    return;
  }

  grid.innerHTML = shown.map(({ skill, i }) => card(skill, i)).join("") + `<button class="addtile" id="addSkill">
      <span class="plus">+</span><b>${esc(t().teachAnother)}</b><small>${esc(t().teachHint)}</small>
    </button>`;
  grid.querySelectorAll(".card").forEach((el) => {
    const pick = () => {
      selected = Number(el.dataset.i);
      // A picture belongs to the step it was asked for, so choosing another skill puts it away rather than leaving the
      // last one's screenshot over a panel about something else.
      shotSrc = "";
      render();
      // The card is redrawn by the render above, so the new one takes the focus back: a person tabbing through the
      // shelf should not be thrown back to the top of the window by choosing something.
      const again = document.querySelector(`.card[data-i="${el.dataset.i}"]`);
      if (again) again.focus();
    };
    el.addEventListener("click", pick);
    el.addEventListener("keydown", (ev) => {
      if (ev.key === "Enter" || ev.key === " ") { ev.preventDefault(); pick(); }
    });
  });
  // The invitation is a button, so the keyboard reaches it the same way it reaches a card.
  const add = document.getElementById("addSkill");
  if (add) add.addEventListener("click", () => {
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "teach" });
  });
  panel(state.skills[selected] ?? state.skills[0]);
}

// Only used when this page is opened outside the app, which is how the design is previewed in a browser.
const demo = {
  library: String.raw`C:\Users\you\skills`,
  version: "0.1.0",
  // The line a person sees the day there is something newer. It is in the preview so the preview shows it; the real
  // window draws it only from what the app heard.
  update: { version: "0.2.0", download: "https://github.com/Bilalmesk/dastur/releases", running: "0.1.0" },
  skills: [
    { id: "save-a-note", name: "Save a note", steps: 4, assertions: 2, hotkey: "Ctrl Alt 1", status: "verified",
      statusText: "Verified", lastRunAt: new Date(Date.now() - 4 * 60000).toISOString(), ms: 438,
      decisions: [
        { step: 1, rule: "geometry", confidence: 0.99, reason: "the Save button is at 1146,88, exactly where the skill put it", learned: false,
          why: { kind: "where-recorded", control: "Save", where: "1146,88", screen: "1920x1080" } },
        { step: 4, rule: "shape", confidence: 0.75, reason: "this screen has been worked out before", learned: true,
          why: { kind: "learned-before", learnedWhy: "the only button that saves", learnedOn: "2026-12-19", consultant: "qwen2.5vl:3b" } },
      ],
      learned: [
        { step: 4, why: "the only button that saves", consultant: "qwen2.5vl:3b", confidence: 0.75 },
      ],
      stepDetail: [
        { index: 1, text: "Open Notepad", note: "", state: "ok",
          shape: { kind: "Launch", program: "notepad", control: "", keys: "", wait: "", waitOn: "" } },
        { index: 2, text: "Type into Text editor", note: "", state: "ok",
          shape: { kind: "SetText", program: "notepad", control: "Text Editor", keys: "", wait: "", waitOn: "" } },
        { index: 3, text: "Click Save", note: "", state: "ok",
          shape: { kind: "Invoke", program: "notepad", control: "Save", keys: "", wait: "", waitOn: "" } },
        { index: 4, text: "Press Ctrl+S", note: "", state: "ok",
          shape: { kind: "Keys", program: "notepad", control: "", keys: "ctrl+s", wait: "", waitOn: "" } }],
      assertionText: ["window \"Untitled - Notepad\" is on screen", "\"Text editor\" reads \"hello from Dastur\""],
      assertionShapes: [
        { kind: "WindowPresent", value: "Untitled - Notepad", control: "", program: "" },
        { kind: "TextPresent", value: "hello from Dastur", control: "Text Editor", program: "notepad" }],
      history: [{ atIso: new Date(Date.now() - 50 * 60000).toISOString(), status: "verified", ms: 438 }] },
    { id: "rename-invoices", name: "Rename this month's invoices", steps: 7, assertions: 3, hotkey: "Ctrl Alt 2", status: "healed",
      statusText: "Verified, healed", lastRunAt: new Date(Date.now() - 30 * 3600000).toISOString(), ms: 1100, stepDetail: [
        { index: 1, text: "Open Explorer", note: "", state: "ok" },
        { index: 2, text: "Click Invoices", note: "repaired", state: "heal" },
        { index: 3, text: "Press F2", note: "", state: "ok" }],
      assertionText: ["3 files renamed", "window \"Invoices\" is on screen", "the folder reads 2026-12"],
      history: [{ atIso: new Date(Date.now() - 31 * 3600000).toISOString(), status: "healed", ms: 1100 }] },
    { id: "export-report", name: "Export the weekly report", steps: 6, assertions: 1, hotkey: "Ctrl Alt 3", status: "paused",
      statusText: "Paused for you", lastRunAt: new Date(Date.now() - 26 * 3600000).toISOString(), ms: 0, stepDetail: [
        { index: 1, text: "Open the report", note: "", state: "ok" },
        { index: 2, text: "Click Delete row", note: "changes", state: "ok" }],
      assertionText: ["the report window is on screen"], history: [] },
    { id: "upload-drive", name: "Upload to the shared drive", steps: 9, assertions: 2, hotkey: "Ctrl Alt 4", status: "failed",
      statusText: "Failed at step 5", lastRunAt: new Date(Date.now() - 3 * 86400000).toISOString(), ms: 0, stepDetail: [
        { index: 1, text: "Open the folder", note: "", state: "ok" }],
      assertionText: ["the upload finished"], history: [{ atIso: new Date(Date.now() - 3 * 86400000).toISOString(), status: "failed", ms: 0 }] },
    { id: "archive-downloads", name: "Archive the downloads folder", steps: 5, assertions: 3, hotkey: "Ctrl Alt 5", status: "verified",
      statusText: "Verified", lastRunAt: new Date(Date.now() - 2 * 86400000).toISOString(), ms: 612, stepDetail: [
        { index: 1, text: "Open Downloads", note: "", state: "ok" }],
      assertionText: ["12 files moved"], history: [] },
    { id: "weekly-summary", name: "Send the weekly summary", steps: 8, assertions: 2, hotkey: "Ctrl Alt 6", status: "never",
      statusText: "Not run yet", lastRunAt: "", ms: 0, stepDetail: [
        { index: 1, text: "Open the draft", note: "", state: "ok" }],
      assertionText: ["the mail is in Sent"], history: [] },
  ],
};

function ask() {
  if (window.chrome?.webview) {
    window.chrome.webview.postMessage({ type: "state" });
    // Once, as the window opens: which version exists. It is one plain read of a public file, and the answer is drawn
    // only if it is newer than this build - there is no timer, no retry and nothing that runs while nobody is looking.
    window.chrome.webview.postMessage({ type: "update-check" });
    return;
  }
  state = demo;
  selected = 0;
  render();
}

// As the person types, the app says what it needs from the ask. It is the app that decides - the same reading of the
// sentence it will use during the run - so the window never promises a check the run will not make.
// Enter asks; Shift+Enter is a new line, because a goal with two sentences in it is a goal.
document.getElementById("askGoal").addEventListener("keydown", (ev) => {
  if (ev.key === "Enter" && !ev.shiftKey) {
    ev.preventDefault();
    document.getElementById("askGo").click();
  }
});

let hintTimer = null;
document.getElementById("askGoal").addEventListener("input", (ev) => {
  clearTimeout(hintTimer);
  const goal = ev.target.value;
  hintTimer = setTimeout(() => {
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "goal-check", goal });
  }, 300);
});

window.chrome?.webview?.addEventListener("message", (event) => {
  const message = event.data;
  if (message?.type === "state") {
    state = message.state;
    if (pendingSelect) {
      const at = state.skills.findIndex((x) => x.name === pendingSelect);
      if (at >= 0) selected = at;
      pendingSelect = null;
    }
    if (selected === null && state.skills.length) selected = 0;
    render();
  }
  if (message?.type === "proposal-answered") {
    const note = document.getElementById("watchNote");
    note.hidden = false;
    note.className = "wnote " + (message.ok ? "ok" : "bad");
    note.innerHTML = message.ok
      ? (message.name ? t().offerKept(message.name) : esc(t().offerDismissed))
      : esc(message.reason || "");
  }

  if (message?.type === "teaching") {
    const bar = document.getElementById("teaching");
    bar.hidden = !message.on;
    teachStopKey = message.stopKey || "";
    document.getElementById("teachWhat").textContent = teachingText();
    // A key that was refused is said out loud: a bar that names a key which does nothing is worse than no key.
    if (message.on && message.stopProblem) {
      const line = document.getElementById("lastResult");
      line.className = "lastresult bad";
      line.textContent = message.stopProblem;
    }
    // A recording started from the Ask box carries the sentence the person typed as the name it will be kept under.
    // It is the same field the name is typed in, so shortening a long sentence is one click away.
    if (message.on && message.name) document.getElementById("teachName").value = message.name;
    if (message.on) document.getElementById("teachName").focus();
  }

  if (message?.type === "taught") {
    // A person who has just taught a skill wants to see it, not the one they were looking at before.
    if (message.kept && message.name) pendingSelect = message.name;
    const bar = document.getElementById("teaching");
    bar.hidden = true;
    const line = document.getElementById("lastResult");
    line.className = "lastresult " + (message.kept ? "good" : "bad");
    // A marked name is markup, and a reason the table has no word for is the app's own sentence, escaped here because
    // it is the one part of this line the window did not write.
    line.innerHTML = message.kept
      ? `${t().keptAs(message.name)} · ${esc(t().steps(message.steps))}`
      : stopLine(message);
    line.dataset.reason = message.kept ? "kept" : "not-kept";
    showCheckOffer(message.kept ? message.id : "", message.offer);
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "state" });
  }

  if (message?.type === "check-answer") {
    const box = document.getElementById("checkOffer");
    if (box) {
      // An answer the app could not act on is said out loud AND the question is put back: saying it and consuming the
      // request would be silence with better manners. Hiding the box and saying nothing leaves a person believing they
      // answered, which is the one thing an answer must never do.
      if (message.answer === "failed") {
        const said = esc(t().offerNotUnderstood(message.said || ""));
        if (openOffer) {
          showCheckOffer(openOffer.id, openOffer.offer);
          box.insertAdjacentHTML("afterbegin", `<div class="offernote">${said}</div>`);
        } else {
          box.hidden = false;
          box.innerHTML = said;
        }
      } else {
        box.hidden = message.answer === "declined";
        box.innerHTML = message.answer === "added" ? esc(t().offerAdded(message.said || "")) : "";
        if (message.answer !== "added") openOffer = null;
      }
    }
  }

  if (message?.type === "hotkeySet" || message?.type === "scheduled") {
    const line = document.getElementById("lastResult");
    if (message.ok === false) {
      line.className = "lastresult bad";
      line.textContent = message.reason ?? "";
    } else {
      line.className = "lastresult good";
      line.textContent = message.type === "hotkeySet"
        ? (message.chord ? t().keySet(chord(message.chord)) : t().keyCleared)
        : (message.when ? t().whenSet(scheduleText({ schedule: message.when })) : t().whenCleared);
    }
  }

  if (message?.type === "select") {
    // A notification about a failed skill opens the window on that skill rather than on whatever was selected.
    const at = (state.skills || []).findIndex((x) => x.id === message.id);
    if (at >= 0) {
      selected = at;
      show("skills");
      render();
    }
  }

  if (message?.type === "step-picture") {
    if (message.ok) {
      shotSrc = message.data;
      render();
    } else {
      const line = document.getElementById("lastResult");
      line.className = "lastresult bad";
      line.textContent = message.reason || t().stepNoPicture;
    }
  }

  if (message?.type === "picking") {
    // The window has gone out of the way so the person can see what they are pointing at. The sentence is on screen for
    // when it comes back, in case they clicked and the click was missed.
    const line = document.getElementById("lastResult");
    line.className = "lastresult";
    line.textContent = t().picking;
  }

  if (message?.type === "picked") {
    pickedFor = {
      id: message.id, index: Number(message.index), target: message.target || "",
      said: String(message.said || ""), found: !!message.found, picking: false,
    };
    render();
  }

  if (message?.type === "retargeted") {
    const line = document.getElementById("lastResult");
    line.className = "lastresult " + (message.ok ? "good" : "bad");
    line.textContent = message.ok ? t().retargeted(message.said) : String(message.said || "");
  }

  if (message?.type === "model-tested") {
    const button = document.getElementById("modelTest");
    if (button) button.disabled = false;
    // The two answers a person meets most often are said in the window's own language; anything else is the app's own
    // sentence, which is honest even when it is in English.
    const said = String(message.said || "");
    // The app sends the code when it has one, so the page does not have to recognise its own sentence in English to
    // know which answer it is holding.
    const code = String(message.code || "") || (message.ok ? "ok"
      : said.includes("no model name") ? "no-name"
        : said.includes("nothing answered at that address") ? "no-answer" : "failed");
    modelTestNote = {
      ok: !!message.ok,
      code,
      text: message.ok
        ? t().modelTestOk(document.getElementById("modelName").value || said, message.ms)
        : code === "no-name" ? t().modelNoName
          : code === "no-answer" ? t().modelNoAnswer
            : code === "http" ? t().modelHttp(message.status)
              : code === "not-a-model" ? t().modelNotAModel
                : said,
    };
    renderModel();
  }

  if (message?.type === "model-saved") {
    const line = document.getElementById("modelState");
    if (message.ok === false) {
      line.className = "mstate bad";
      line.textContent = message.reason ?? "";
    } else {
      // The state message that follows this one fills the fields with the address as it will actually be used, and
      // the note stays on the line until the person types again, so the save is not a flash they might miss.
      modelNote = message.configured ? t().modelSaved : t().modelSavedEmpty;
      renderModel();
    }
  }

  if (message?.type === "renamed") {
    if (message.ok === false) {
      const line = document.getElementById("lastResult");
      line.className = "lastresult bad";
      // The token if the window's table has one, the sentence the app sent otherwise: this line used to show the
      // exception's own English words in every language. A token that carries the folder gets it; the Arabic ones do
      // not carry it, because a Latin path dropped into an Arabic sentence reorders the words around it.
      const sentence = message.reasonCode ? t()[message.reasonCode] : "";
      line.textContent = sentence
        ? sentence.replace("{folder}", message.folder || "")
        : (message.reason || "");
      // Which of the four it was, on the line itself. A check that reads the sentence for a fixed code proves the
      // table, not the app: the code the app chose is the fact, and the sentence has to be the one for that code.
      line.dataset.reason = message.reasonCode || "";
    }
  }

  if (message?.type === "deleted") {
    // The card goes with the next state message; the page forgets the confirmation either way, so a failure does
    // not leave a question on screen that has already been answered.
    confirming = null;
    if (message.ok) selected = null;
    else {
      const line = document.getElementById("lastResult");
      line.className = "lastresult bad";
      line.textContent = message.reason ?? "";
    }
  }

  if (message?.type === "goal-hint") {
    const box = document.getElementById("askHint");
    // The app sends the key; the window says it in the language the person is reading.
    const hint = message.hint ? (t()[message.hint] ?? message.hint) : "";
    const why = message.why ? (t()[message.why] ?? message.why) : "";
    box.hidden = !hint;
    box.innerHTML = hint ? `<b>${esc(hint)}</b>${why ? " " + esc(why) : ""}` : "";
  }

  if (message?.type === "view" && ["skills", "ask", "activity"].includes(message.view)) show(message.view);

  if (message?.type === "ask-step") {
    const list = document.getElementById("askSteps");
    list.hidden = false;
    const line = document.createElement("li");
    // A step the app refused stays in the list, dimmed: it happened, and it is not one of the steps that were kept.
    if (message.refused) line.className = "refused";
    // What the step actually resolved and used, under it in small type: the step's own words say what was asked for,
    // and this says what answered. No mark, no score, no verdict - the person is the one who decides whether it went to
    // the wrong place, and a window that scored it would be diagnosing what it cannot see.
    const resolved = message.found
      ? `<small class="found">${t().stepWentTo(lit(message.found), lit(message.foundKind || ""), lit(message.foundWindow || ""))}</small>`
      : "";
    const used = message.used
      ? `<small class="used${message.usedSecret ? " hidden" : ""}">${t().stepUsed(esc(message.used))}</small>`
      : "";
    line.innerHTML = `<span class="n ${message.ok ? "ok" : "bad"}">${message.index}</span>` +
      `<span class="t">${stepSaid({ shape: message.shape, plain: message.plain, text: message.text })}</span>` +
      // A step that was never measured shows no time: "0 ms" reads as instant, and nothing about that step was instant.
      (message.ms > 0 ? `<span class="ms ltr">${message.ms} ms</span>` : "") +
      resolved + used;
    list.append(line);
    list.scrollTop = list.scrollHeight;
  }

  if (message?.type === "asked") {
    document.getElementById("askStop").hidden = true;
  }

  if (message?.type === "asked") {
    const state = document.getElementById("askState");
    // With no model, a named task is not an answer: the recording bar is what the person gets, and a "not kept" line
    // under an empty box would say the box failed when it did the only thing it could.
    if (message.teaching) {
      state.className = "askstate";
      state.textContent = "";
      state.dataset.reason = "teaching";
      document.getElementById("askGo").disabled = false;
      return;
    }
    // A skill that was just kept is the thing the person asked for: the next thing they want is to see it work, and
    // making them go to the shelf and find it is a step for no reason.
    const runIt = document.getElementById("askRun");
    runIt.hidden = !message.kept;
    runIt.dataset.id = message.kept ? (message.id ?? "") : "";
    // Which skill it was, so pressing Run can put the person on that skill's own card and panel rather than on the
    // shelf with something else selected.
    runIt.dataset.name = message.kept ? (message.name ?? "") : "";
    state.className = "askstate " + (message.kept ? "good" : "bad");
    state.innerHTML = message.kept
      ? `${t().keptAs(message.name)} · ${esc(t().steps(message.steps))}`
      : stopLine(message);
    // The answer as a code as well as a sentence: the sentence is what a person reads, the code is what a check can
    // read in any language, so a check never has to know the words of the language the window is in.
    state.dataset.reason = message.kept ? "kept" : "not-kept";
    // And which refusal it was, as a code: a run that finished and was not kept is a different thing from a run that
    // stopped, and the leg that reads this window in Arabic has to be able to tell them apart without reading either.
    state.dataset.why = message.reasonCode || "";
    document.getElementById("askGo").disabled = false;
    // Kept where the check can read it: what the app decided success would look like, and what it saw at each step.
    // Never shown - a person gets the sentence - but a run that says "not kept" has to be diagnosable from the run.
    document.body.dataset.askEvidence = message.evidence ?? "";
    document.body.dataset.askStepEvidence = JSON.stringify(message.stepEvidence ?? message.steps ?? []);
    if (message.kept && window.chrome?.webview) window.chrome.webview.postMessage({ type: "state" });
  }

  if (message?.type === "waiting") {
    if (message.id && message.id !== runningId) { runningId = message.id; }
    waitingFor = { window: message.window || "", index: message.index };
    renderRunning();
  }

  if (message?.type === "step") {
    // The wait is over the moment a step reports: the control appeared, or the run gave up on it.
    waitingFor = null;
    // The card of the skill that is running says so, whichever way the run was started.
    if (message.id && message.id !== runningId) {
      runningId = message.id;
      render();
    }
    // A run that is going can be stopped, and the button says so while it is going: a person watching it go wrong
    // should not have to close the window to get their desktop back.
    document.getElementById("run").hidden = true;
    document.getElementById("stopRun").hidden = false;
    // One line per step, added while the run is going. The list is cleared when a run starts, never when it ends:
    // the last thing a person watched should still be there when they look back at it.
    const live = document.getElementById("live");
    live.hidden = false;
    const line = document.createElement("li");
    line.innerHTML = `<span class="n ${message.ok ? "ok" : "bad"}">${message.index}</span>` +
      `<span class="t">${stepSaid({ shape: message.shape, plain: message.plain, text: message.text })}</span>` +
      `<span class="ms ltr">${message.ms} ms</span>`;
    live.append(line);
    live.scrollTop = live.scrollHeight;
  }

  if (message?.type === "busy") {
    runningId = null;
    renderRunning();
    // It is already running, so nothing was touched. The sentence says that; a status word would not.
    const line = document.getElementById("lastResult");
    line.className = "lastresult bad";
    line.textContent = message.reason ?? "";
    // And the panel has to say it too, in the place a person looks afterwards: this message is a line that the next
    // redraw replaces, so without asking for the state the refusal is gone and the panel shows the run before it.
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "state" });
  }

  if (message?.type === "ran") {
    runningId = null;
    renderRunning();
    document.getElementById("run").hidden = false;
    document.getElementById("stopRun").hidden = true;
    const line = document.getElementById("lastResult");
    line.className = "lastresult " + (message.verified ? "good" : "bad");
    line.innerHTML = message.verified
      ? t().ran(theirs(t()[message.status] ?? message.status), message.ms)
      : `${esc(t()[message.status] ?? message.status)}: ${esc(message.reason ?? "")}`;
    // The history on disk is the record, so the page asks for it again rather than trusting the message.
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "state" });
  }
});

document.getElementById("run").addEventListener("click", () => {
  const skill = state.skills[selected];
  if (!skill) return;
  const line = document.getElementById("lastResult");
  line.className = "lastresult";
  line.textContent = t().running;
  const live = document.getElementById("live");
  live.innerHTML = "";
  live.hidden = true;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "run", id: skill.id });
});

document.getElementById("teachStop").addEventListener("click", () => {
  const name = document.getElementById("teachName").value || "";
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "teach-stop", name });
});

["modelUrl", "modelName"].forEach((id) => {
  document.getElementById(id).addEventListener("input", () => {
    // A Test result is about the address that was typed when it was pressed, so changing either field takes it away
    // rather than leaving a "works" beside a different address.
    modelTestNote = { text: "", ok: false };
    if (!modelNote) return;
    modelNote = "";
    renderModel();
  });
});

// Test asks the address a question without saving anything, so a person finds out whether the pair works before a
// task fails at the end. The result is shown where the fields are, in the sentence the app got back.
document.getElementById("modelTest").addEventListener("click", () => {
  const url = document.getElementById("modelUrl").value;
  const name = document.getElementById("modelName").value;
  const state = document.getElementById("modelState");
  state.className = "mstate";
  state.textContent = t().modelTesting;
  document.getElementById("modelTest").disabled = true;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "model-test", url, name });
});

document.getElementById("modelSave").addEventListener("click", () => {
  modelTestNote = { text: "", ok: false };
  const url = document.getElementById("modelUrl").value;
  const name = document.getElementById("modelName").value;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "model-save", url, name });
});

document.getElementById("find").addEventListener("input", () => {
  if (view !== "skills") show("skills");
  else render();
});

document.getElementById("askRun").addEventListener("click", () => {
  const id = document.getElementById("askRun").dataset.id;
  if (!id || !window.chrome?.webview) return;
  const button = document.getElementById("askRun");
  button.hidden = true;
  window.chrome.webview.postMessage({ type: "run", id });
  // A run is drawn on the shelf: the card says Running and its steps arrive one by one. Leaving the person on the Ask
  // view after pressing Run would show them nothing at all while their task happened - and the panel has to be about
  // the skill that is running, not about whichever one happened to be selected.
  pendingSelect = button.dataset.name || null;
  window.chrome.webview.postMessage({ type: "state" });
  show("skills");
});

document.getElementById("askStop").addEventListener("click", () => {
  // The window says it is stopping rather than pretending to be finished: a person who pressed Stop is owed the
  // difference between "it stopped" and "it worked".
  const stopping = document.getElementById("askState");
  stopping.textContent = t().stopping;
  stopping.dataset.reason = "stopping";
  document.getElementById("askStop").hidden = true;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "stop-ask" });
});

document.getElementById("watchToggle").addEventListener("click", () => {
  const on = document.getElementById("watchToggle").dataset.on !== "true";
  document.getElementById("watchNote").hidden = true;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "observe", on: String(on) });
});

document.getElementById("evidenceToggle").addEventListener("click", () => {
  const on = document.getElementById("evidenceToggle").dataset.on !== "true";
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "evidence", on: String(on) });
});

document.getElementById("offerKeep").addEventListener("click", () => {
  if (!currentOffer) return;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "proposal-accept", id: currentOffer.id });
});

document.getElementById("offerNot").addEventListener("click", () => {
  if (!currentOffer) return;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "proposal-dismiss", id: currentOffer.id });
});

document.getElementById("stopRun").addEventListener("click", () => {
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "stop-run" });
});

document.getElementById("teachTop").addEventListener("click", () => {
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "teach" });
});

document.getElementById("navSkills").addEventListener("click", () => show("skills"));
document.getElementById("navAsk").addEventListener("click", () => show("ask"));
document.getElementById("navActivity").addEventListener("click", () => show("activity"));

document.getElementById("askGo").addEventListener("click", () => {
  const goal = document.getElementById("askGoal").value.trim();
  const state = document.getElementById("askState");
  if (!goal) {
    // An empty box is answered about the empty box. It used to print the example as though it were an error, which
    // reads as "the words in the box were wrong" when there were no words.
    state.className = "askstate bad";
    state.textContent = t().askEmpty;
    state.dataset.reason = "empty";
    document.getElementById("askGoal").focus();
    return;
  }
  document.getElementById("askSteps").innerHTML = "";
  document.getElementById("askSteps").hidden = true;
  document.getElementById("askRun").hidden = true;
  state.className = "askstate";
  state.textContent = t().asking;
  state.dataset.reason = "asking";
  document.getElementById("askGo").disabled = true;
  // A model can take minutes, and a person watching it go wrong should be able to stop it without closing the window.
  document.getElementById("askStop").hidden = false;
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "ask", goal });
});

document.getElementById("lang").addEventListener("click", () => {
  lang = lang === "en" ? "ar" : "en";
  applyLanguage();
  // The app keeps the choice and moves the tray into it: the tray is not the window, and a program that is half in one
  // language is a program a person has to translate for themselves.
  if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "lang", lang });
});

document.getElementById("updateGet").addEventListener("click", () => {
  // The address is the release file's, not one this page made up: a button that opens something else is worse than no
  // button at all.
  const url = document.getElementById("updateGet").dataset.url || "";
  if (url) window.chrome?.webview?.postMessage({ type: "update-open", url });
});

document.getElementById("openLibrary").addEventListener("click", () => {
  window.chrome?.webview?.postMessage({ type: "open-library" });
});

// A language can be forced in the address bar, which is how the Arabic layout is previewed in a browser.
const forced = new URLSearchParams(location.search).get("lang");
if (forced === "ar" || forced === "en") lang = forced;

applyLanguage();
ask();

// The only thing this view does. The app closes the window, which is what the person asked for.
const goneClose = document.getElementById("goneClose");
if (goneClose) {
  goneClose.addEventListener("click", () => {
    if (window.chrome?.webview) window.chrome.webview.postMessage({ type: "close" });
  });
}
