# Notes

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

Two questions to ask of any new check before it lands:

1. What exactly is being identified here, and can two different situations produce this same reading?
2. If the feature were broken in the way this check exists to catch, what would the check print? If the answer is the
   same as when the feature works, the check is decoration.
