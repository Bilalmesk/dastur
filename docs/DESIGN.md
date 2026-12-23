# The design pass

Before any interface code, two screens: the same screen in English and in Arabic. They are in `design/` as
HTML and as PNGs, and they are the thing to look at rather than a description of the thing to look at.

- `design/mock-en.png` - the skills screen, left to right
- `design/mock-ar.png` - the same screen, Arabic, right to left

Both are drawn from the same markup, so the Arabic one is not a second design; it is the first design mirrored
and translated, which is what it has to be if it is going to hold up when someone switches language.

## What the screen has to say

Dastur's promise is that a person can stop carrying a task. So the screen is not a console and not a dashboard.
It is a shelf of things that are handled, and the one question it answers at a glance is: **did it work, and do I
need to do anything?**

Every card therefore carries four things, in this order of importance:

1. **the verdict**, in a word: verified, verified after a repair, stopped for you, failed, not run yet;
2. **the proof**: the run time and how many assertions held, because a green light with nothing behind it is the
   thing this product exists to replace;
3. **the shape of the work**: one small frame per step, so a person recognises their own task without reading;
4. **how it starts**: the chord, in a key cap.

A card that has never run says so. A card that healed says so on the card, not only inside. A card that stopped
says it stopped for you, because that is the only state where the person is being asked for something.

## The pieces

- **Rail** (216 px): Skills, Ask, Activity, Settings. At the bottom, the observer with its switch and one
  sentence: off, and nothing is watched until you turn it on. That sentence is part of the design, not a
  tooltip.
- **The shelf**: two columns of cards on a warm paper ground. Cards are white, one hairline, one soft shadow.
  The selected card gets a teal ring rather than a colour change, so the verdict colour stays readable.
- **The panel** (392 px): the skill you selected. The verdict line, the steps with their timings and
  screenshots, the healer's decision with **Keep it** and **Revert step 3** right there, then the assertions as
  plain sentences, then the last three runs.

The healer decision is deliberately in the middle of the panel, not in a log: a repair that a person cannot see
and cannot undo is the failure mode of every tool in this category.

## Colour

| Token | Value | Used for |
| --- | --- | --- |
| paper | `#F5F2EC` | the ground |
| surface | `#FFFFFF` | cards, panels |
| ink | `#14171A` | text |
| muted | `#6C7178` | secondary text |
| line | `#E7E2D7` | hairlines |
| accent | `#0E6A5B` | verified, primary action, selection |
| healed | `#A66A1E` | verified after a repair |
| failed | `#A33A32` | failed |
| idle | `#767C83` | not run yet, stopped |

One accent, warm neutrals, and the status colours only where a status is. No gradients, no glass, no purple.

## Type

Latin: `Noto Sans` (falls back to Segoe UI on Windows). Arabic: `Noto Sans Arabic`, then Segoe UI. Timings and
counts are tabular figures so a column of them lines up. Nothing below 11 px, and nothing above 24 px except the
page title.

## Motion

120 to 180 ms, ease-out, and only where it explains something: a card's verdict settling after a run, the step
strip filling in as a replay moves. No bounce, no spring, no spinners that outstay their usefulness. A replay
that takes 438 ms should not be hidden behind a two-second animation.

## Arabic and right to left

- The whole chrome mirrors: rail on the right, panel on the left, cards flow right to left. Nothing is
  "translated in place".
- Layout uses logical properties (`padding-inline`, `border-inline-end`, `inset-inline-start`) so a direction
  change is one attribute, not a second stylesheet.
- Latin fragments inside Arabic sentences are isolated: executable names, chords (`Ctrl Alt 1`), paths and
  timings keep their own direction with `<bdi>` or `unicode-bidi: isolate`. A path that renders backwards is a
  bug a person reads as carelessness.
- Digits: Western digits for timings, chords and step numbers, which is what Moroccan desktop software does and
  what a person comparing `438 ms` against a 2000 ms bar can read fastest. Arabic-Indic digits are a one-line
  setting if that is wrong for him.
- Icons that point (chevrons, arrows) flip. Icons that depict (record, window, check) do not.
- The app name in Arabic is دستور. The mark in the title bar is the Arabic initial د.

## The Arabic strings, for review

Written by me, not by a native speaker of the register this app wants. Every one of these is open to correction
before anything ships, and the layout will be re-rendered with his wording.

| English | Arabic as drawn |
| --- | --- |
| Dastur | دستور |
| Skills | المهارات |
| Ask | اسأل |
| Activity | السجل |
| Settings | الإعدادات |
| Find a skill | ابحث عن مهارة |
| Teach a task | علّم مهمة |
| Ask in words | اسأل بكلماتك |
| Six tasks you taught once. They run the same way every time. | ست مهام علّمتها مرة واحدة، وتعمل بالطريقة نفسها في كل مرة. |
| Verified | تم التحقق |
| Verified, healed | تم التحقق بعد إصلاح |
| Paused for you | متوقفة بانتظارك |
| Failed | فشل |
| Not run yet | لم تُشغَّل بعد |
| 4 steps · 2 assertions | 4 خطوات · تحقّقان |
| Step 3 was healed | أُصلحت الخطوة 3 |
| Keep it | احتفظ به |
| Revert step 3 | أرجِع الخطوة 3 |
| Assertions | التحقّقات |
| Last runs | آخر التشغيلات |
| Observer | المراقب |
| Off. Nothing is watched until you turn it on. | متوقف. لا شيء يُراقب حتى تشغّله. |
| Watch for repeats | راقب ما أكرّره |
| Stop watching | أوقِف المراقبة |
| Dastur can notice a task you repeat and offer to keep it as a skill. It watches only if you ask, and only on this PC. | يستطيع دستور أن يلاحظ مهمة تكرّرها فيعرض عليك حفظها كمهارة. لا يراقب إلا إذا طلبت، وعلى هذا الجهاز وحده. |
| Watching. It keeps a suggestion on this PC and nothing else, and it never runs anything by itself. | يراقب الآن. يحفظ الاقتراح على هذا الجهاز ولا شيء غيره، ولا يشغّل شيئاً من تلقاء نفسه. |
| Keep "Save note" as a skill? | أتحفظ «حفظ ملاحظة» كمهارة؟ |
| You did this 3 times. As a skill it is 4 steps, and it can check itself. | فعلت هذا 3 مرات. كمهارة تصير 4 خطوات، وتستطيع أن تتحقّق من نفسها. |
| This updates a skill you already have. | هذا يحدّث مهارة عندك بالفعل. |
| Not now | ليس الآن |
| Kept "Save note". It is on the shelf. | حُفظت «حفظ ملاحظة». إنها على الرف. |
| Not kept. It will not ask about this one again. | لم تُحفظ. ولن يسأل عن هذه مرة أخرى. |
| Keep pictures | احفظ الصور |
| Stop keeping pictures | أوقِف حفظ الصور |
| Dastur can keep a picture of every step, so a run can be looked at afterwards. | يستطيع دستور أن يحفظ صورة لكل خطوة، فتُنظَر الجولة بعدها. |
| Keeping a picture of every step. Each run takes a little longer. | يحفظ صورة لكل خطوة. كل جولة تصير أطول قليلاً. |
| Picture | الصورة |
| There is no picture for this step. | لا صورة لهذه الخطوة. |
| Create a desktop shortcut | أنشئ اختصاراً على سطح المكتب |
| Shortcuts: | الاختصارات: |
| Start Dastur when Windows starts | شغّل دستور عند بدء تشغيل ويندوز |
| Startup: | بدء التشغيل: |
| Launch Dastur | شغّل دستور |

## What this pass does not decide

- Whether the shelf is cards or a list. Cards win in the mock because a thumbnail strip is the fastest way to
  recognise a task, but a list shows more per screen at ten skills and up.
- The Ask screen. It is designed next, and it is the one where the model's one-step-at-a-time behaviour has to be
  visible rather than implied.
- The installer, the tray menu and the exit prompt, which have to match this once it settles.
