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

## A check waits for a condition, never samples a moment

Four checks failed in one day, and every one of them was the same thing from a different side: a fixed delay, a read,
then an assertion on the read. A fixed delay followed by a read is a race with a comment on it.

The only form that does not race is: wait for a condition, bounded, then assert on the condition. So a check in the app
goes through `WaitFor(name, bound, condition, neverHappened)`, which polls until the condition holds, records how long
it took, and throws the sentence naming what never became true. No bare delay followed by a read, anywhere.

Three rules come with it:

- **The failure message names the condition that never became true**, never a downstream number. If a check's message
  is a count, a length or a step total, the check does not know what it was waiting for. All four of today's failures
  printed a number.
- **A bound is a number with a reason.** 700 ms was a guess. Take the bound from the slowest legitimate run, record the
  observed time on every success, and treat a run that used half its bound as a warning: it is the run that fails on a
  slower machine.
- **A numeric failure message in a check is a finding**, in review, before the run happens.

This matters more here than anywhere: Dastur's claim is that a replay is deterministic and verified. A harness that
fails on sampling moments is that promise failing in its own house, and it teaches everyone to distrust red, which is
the one habit that makes a verification tool useless.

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
