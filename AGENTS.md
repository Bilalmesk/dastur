# Working on Dastur

For anyone - person or agent - changing this repository. `docs/STATUS.md` is the honest ledger of what has actually been
run and what has not. `docs/NOTES.md` is why the code looks the way it does. Read both before you change anything; this
file is only the rule that keeps the other two true.

## Nothing is proved until it has been seen to fail

**A check must be shown to fail before it is trusted.** Construct the broken state, require the failure, restore, require
clean. A check that has only ever been seen green is not evidence, it is a formality - and it fails silently, because a
check that confirms instead of detects looks exactly like one that works.

This is the rule the whole repository turns on, and it was written after five checks in one day were trusted without it.
Each cost a Windows run to discover:

- a 700 ms delay that then asserted on a moment, instead of waiting for a condition;
- a warning keyed to half of a 15-second bound, which could never fire;
- a wait for a window title on a window that has no title;
- a wait for a window handle on a window that has no handle;
- a `Contains` for `"reason":"shown"` on a page whose answer comes back JSON-escaped, so the text in hand had
  backslashes in it and the condition could never hold.

The same discipline catches the instrument, not only the assertion. The window's own layout audit was green in English
and blind in Arabic, because `scrollWidth` does not report overflow that leaves a box on the other side. It was found
only because the audit was required to report a fault that had been put there on purpose.

Where the broken state can be made in the page, the check makes it itself, inside one script: the page redraws from the
app's state between two round trips, so a false state made in one call is gone before the next one reads it.

## A check must say which failure it is, not only that it failed

One indistinguishable "no" for several different causes costs a run to diagnose, and it costs it at the moment you least
want to spend one. Two examples from the same afternoon, both in checks that were otherwise correct:

- a gate asked the page for a height and parsed the number, so a height of `523.5` read as no height at all: a window
  that never laid out and a window that laid out at a fractional size gave the same "no". It answers `laid-out` or
  `not-yet` now.
- a capture named the view it was photographing only after waiting for it to appear, so a capture that threw reported
  `''` - and the failure said "the picture was taken of '' instead of 'activity'", which is true and useless. It names
  the view first now, and the loop prints the capture's own error before it complains.

The practical form: give each cause its own word, and make the failure carry the reading it failed on. If a check can
only say "no", it will be debugged by whoever wrote it, from memory, on a machine that is not the runner.

## Say how much it looked at

A check that reports clean without a count is a formality, and the count is what turns "clean" into evidence. The layout
audit below spent an afternoon reporting a clean window because it looked for three element ids on a screen that has
none of them: the shelf has no container of its own, so the audit measured nothing and "nothing" is exactly what a clean
window reports. Nothing about it looked wrong - it had a probe, the probe fired, and the reading was still empty.

The fix is a number in the reading: how many boxes it measured, how many views were on screen, where the probe went. The
workflow then requires a minimum - twenty boxes in each language, two inside the injected fault - so a clean reading with
three boxes fails loudly instead of passing quietly.

Requiring a minimum is the part most people skip. It is also the part that catches the case where the check is right,
the probe is right, and the thing they are both looking at does not exist.

## How these rules came to exist

In one day, six checks were written or changed here and five of them were wrong, in five different ways: a right-to-left
box whose overflow `scrollWidth` cannot see, a page audited before it was laid out, a gate that parsed a number and so
read a fractional height as no height, a capture that named its view after waiting for it, and an audit that measured
nothing because the ids it looked for were not in the page. Not one of those six runs found a fault in the app.

That is the honest headline, and it is the reason this file is short and the rules are absolute: the measuring of a
window was wrong five times before the window was ever wrong once. Expect the same ratio, and spend the effort on the
instrument.

## Blame the nearest box that owns the content

A measure that walks up a tree must stop at anything that scrolls or clips, because words inside something that scrolls
answer to it and nothing above them can be blamed for where they sit. Without that, the panel's body - which scrolls, as
it should - made the whole app read as 175 px too small on the one screen where the panel is busiest, and the audit's
first finding was about the audit.

The tempting fix is to split the axes: measure horizontally only, so the vertical complaint goes away. That silences the
symptom and keeps the blindness, because the next real vertical fault then has nowhere to appear. Fix the ownership, not
the axis.

## A signal must not mean two things

The evidence branch used to move only when a run had something to publish, so "the branch has not changed" meant both
"the run is still going" and "the run finished and failed". Main was red for five commits because of it: the red run
announced nothing, and the absence of news was read as the absence of a problem.

A run that finishes now always moves its branch and always says how it ended - `conclusion.txt` at the root, which names
the commit and branch the word is about (`passed @ bb976b4 (main)`) because the root is whichever run published last,
`conclusion` in `runs/<commit>/run.json`, and the word in the commit message. Read the conclusion; do not infer the state from whether
something moved. Before a commit goes out, ask the branch what the last run concluded.

## Other rules that came from being wrong

- **A wait that returns at its bound has failed**, whatever state it then reads. `20038 ms of a 20000 ms bound` is a
  condition that cannot hold wearing a number. Every wait in the proof goes through one helper that throws at the bound
  with its own sentence.
- **A condition asks for a plain token, never for a quoted fragment.** `ExecuteScriptAsync` returns the script's result
  JSON-escaped.
- **A failure message names the condition, not a number.** If it says "after 3 steps" or "expected 1", the check does not
  know what it was waiting for.
- **An assertion keys on something that identifies the thing** - an id, a count, a hash - never on words, which repeat.
- **A screenshot is evidence about layout, not about text.** Read the full window for shape, a native-resolution crop for
  words, and measure a label against its box rather than squinting at it.
- **Push only through `scripts/land.sh`**, which builds and tests before it pushes. A red commit on `main` is fixed by a
  new commit on top, never by a rewrite, and said out loud in the next report.
- **Never claim a Windows feature works without a run that shows it.** Every number in `docs/STATUS.md` came from a green
  run whose evidence is on a `ci-*` branch.
