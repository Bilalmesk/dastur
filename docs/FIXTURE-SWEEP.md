# The fixture sweep

A record of looking, so the next look is a diff against it rather than a fresh judgement. "We looked in December and
found one family" is evidence; "the suite is in shape" is a claim.

## What prompted it

Two tests held a fault in place in one night:

- the save leg read the sentence for a fixed reason code, so splitting one sentence into four made the leg compare
  against the wrong case;
- `ReasonOwnershipTests` added a fake process called `a-window-that-never-comes` so the engine's "is this process
  running" check would answer yes. The check was asking about a *window title* as though it were a program name - the
  bug - and the fixture was shaped to make that answer come out right.

A test that exists to make a branch take will resist the fix that removes the branch. That is worse than failing to
catch a bug: it is a test arguing for the bug.

## The mechanical form

Grep, then one question per hit. The question: **could a person have this on their machine, or does it describe a line
of our code?**

```
# names shaped like the code's own vocabulary
grep -rhoE '"[a-z][a-z0-9]*(-[a-z0-9]+){2,}"' tests/Dastur.Core.Tests/*.cs | sort | uniq -c | sort -rn
# names built from the thing under test
grep -rhoE '"(no-such-[a-z-]+|not-a-[a-z-]+|a-[a-z]+-that-[a-z-]+|some-[a-z-]+|the-[a-z-]+-for-[a-z-]+)"' tests/Dastur.Core.Tests/*.cs | sort | uniq -c | sort -rn
# setups whose only purpose is to make a branch take
grep -rn "Processes.Add(\|Files.Add(" tests/Dastur.Core.Tests/*.cs
```

## What it found, 2026-12-29

| Category | Hits | Verdict |
|---|---|---|
| Hyphenated names that read like identifiers | 18 distinct | One family was the code's vocabulary in the world's slot: `a-window-that-never-comes` used as a window title, three uses, now `Untitled - Notepad`. `save-a-note`, `save-a-note-1`, `invoice-2026-12` are skill ids and file names a person could have. |
| Names built from the thing under test | 23 uses | `no-such-button` (15) is an automation id that no longer matches while the control is still called "Save everything" - a real situation, realistically shaped, and it stays. `the-model-for-this-run`, `some-vision-model` are model names, which are arbitrary strings. `not-a-control-step` is an internal state, correctly named. |
| Setups that only make a branch take | 4 | Two were the fake processes holding the running check in place, and they went with the fix. The other two add "Notepad" and a real file path. |
| Fixtures named after a failure code | 9 | Assertions on a result (`Assert.Equal("window-not-present", ...)`) rather than fixtures. Correct use. |

One family rewritten, two deleted with the fix they were holding, and the rest are what a person could have on their
machine.

## What the next sweep should do

Run the three greps, diff the output against this table, and look only at what is new. A hit that is new and reads like
the code is either rewritten against a realistic shape or deleted - and a deleted test that only proved a branch is a
net gain, not a loss of coverage.
