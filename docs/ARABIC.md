# Every sentence the window says

Arabic beside English, one sentence per line, generated from the window's own table by `scripts/arabic-list.py`.
If this file and the table disagree, the check in `scripts/land.sh` fails: the list is not a document about the app,
it is the app's words.

The first group is the one that needs a reader rather than a check: a sentence that puts a count or a name inside a
grammatical frame. Every one of those can be wrong in a way that looks exactly like being right.

## Sentences with a value inside them

- **unverifiedSome** — (n) => `تم التشغيل، ونجح ${theirs(n)} تحقّق، ولم يُتحقَّق من كل شيء`  ·  (n) => (Number(n) === 1 ? "Ran, 1 check passed, not everything checked" : `Ran, ${n} checks passed, not everything checked`)
- **offerSaid** — (kind, control, wouldFail) => { const what = kind === "TextPresent" ? `سيكون النص في ${control} عند انتهاء التشغيل` : kind === "ElementGone" ? `سيكون ${control} قد اختفى عند انتهاء التشغيل` : `سيكون ${control} قيد التشغيل عند انتهاء التشغيل`; return wouldFail ? `هذا غير صحيح الآن: ${what}` : what; }  ·  (kind, control, wouldFail) => { const what = kind === "TextPresent" ? `the text will be in ${control} when the run finishes` : kind === "ElementGone" ? `${control} will be gone when the run finishes` : `${control} will be running when the run finishes`; return wouldFail ? `right now that is not true: ${what}` : what; }
- **notRunAt** — (at) => `لم تُشغَّل في ${theirs(at)}: كانت نسخة أخرى منها تعمل`  ·  (at) => `Not run at ${at}: another run of it was going`
- **offerAdded** — (said) => `من الآن فصاعداً، ${theirs(said)}`  ·  (said) => `from now on, ${said}`
- **offerNotUnderstood** — (said) => `لم أستطع تسجيل ذلك الجواب: ${theirs(said)}`  ·  (said) => `I could not record that answer: ${said}`
- **steps** — (n) => (n === 1 ? "خطوة واحدة" : n === 2 ? "خطوتان" : n <= 10 ? `${n} خطوات` : `${n} خطوة`)  ·  (n) => (n === 1 ? "1 step" : `${n} steps`)
- **assertions** — (n) => (n === 1 ? "تحقّق واحد" : n === 2 ? "تحقّقان" : n <= 10 ? `${n} تحقّقات` : `${n} تحقّقاً`)  ·  (n) => (n === 1 ? "1 assertion" : `${n} assertions`)
- **verdict** — (status, ms, checks) => { if (status === "never") return "لم تُشغَّل بعد"; const word = status === "unverified" && checks > 0 ? strings.ar.unverifiedSome(num(checks)) : strings.ar[status]; return `${word} في ${num(ms)} مللي ثانية`; }  ·  (status, ms, checks) => { if (status === "never") return "Not run yet"; const word = status === "unverified" && checks > 0 ? strings.en.unverifiedSome(checks) : strings.en[status]; return `${word} in ${ms} ms`; }
- **"control-not-visible"** — (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية، ولم يكن على الشاشة ما يشبهه.`  ·  (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms, and nothing on the screen looked like it`
- **"control-not-matched"** — (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية. أقرب ما وُجد ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}، ولم يبلغ من التشابه إلا ${num(a.nearestScore)} من ${num(a.neededScore)} لازمة.`  ·  (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms. The closest thing on the screen was ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}, and it only reached ${num(a.nearestScore)} of the ${num(a.neededScore)} it needs`
- **"window-not-present"** — (a) => a.program ? `لم تكن نافذة ${theirs(a.window || t().theWindow)} على الشاشة في أي من ${num(a.count)} نظرة خلال ${num(a.waitMs)} مللي ثانية، بينها ${num(a.gapMs)} مللي ثانية، و${theirs(a.program)} يعمل. قد يكون ما زال يبدأ: انتظر قليلاً، أو تحقّق من أنه لم يتوقّف` : `لم تكن نافذة ${theirs(a.window || t().theWindow)} على الشاشة في أي من ${num(a.count)} نظرة خلال ${num(a.waitMs)} مللي ثانية، بينها ${num(a.gapMs)} مللي ثانية. تأكّد أن البرنامج مفتوح، وأن المهارة تسمّي النافذة التي تستعملها`  ·  (a) => a.program ? `${theirs(a.window || t().theWindow)} was not on screen at any of the ${num(a.count)} looks over ${num(a.waitMs)} ms, up to ${num(a.gapMs)} ms apart, and ${theirs(a.program)} is running. It may still be starting: wait a little longer, or check whether it has hung` : `${theirs(a.window || t().theWindow)} was not on screen at any of the ${num(a.count)} looks over ${num(a.waitMs)} ms, up to ${num(a.gapMs)} ms apart. Check that the program is open, and that the skill names the window you use`
- **"program-not-running"** — (a) => `البرنامج ${theirs(a.program || a.window)} لا يعمل الآن، فنافذته ليست على الشاشة. افتحه، أو تأكّد أن المهارة تسمّي البرنامج الذي تستعمله؛ قد يكون فتحها وأغلقها قبل أن تبدأ هذه الانتظارة`  ·  (a) => `${theirs(a.program || a.window)} is not running now, so its window is not on the screen. Open it, or check that the skill names the program you use - it may have opened and closed before this wait began`
- **"assertion-value"** — (a) => `تحقّقت المهارة من ${at(a)}، فوجدت ${theirs(a.saw || t().nothingThere)}، وكانت تتوقّع ${theirs(a.wanted)}`  ·  (a) => `the skill checked what ${at(a)} holds, and it is not what the skill says it should be: it holds ${theirs(a.saw || t().nothingThere)}, and the skill expected ${theirs(a.wanted)}`
- **"assertion-present"** — (a) => `بحثت المهارة عن ${at(a)} فلم تجده على الشاشة`  ·  (a) => `the skill looked for ${at(a)} and it is not on the screen`
- **"assertion-text"** — (a) => `في ${at(a)} بحثت المهارة عن ${theirs(a.wanted)} فلم تجده، والذي فيه ${theirs(a.saw || t().nothingThere)}`  ·  (a) => `in ${at(a)} the skill looked for ${theirs(a.wanted)} and did not find it; what is there is ${theirs(a.saw || t().nothingThere)}`
- **"assertion-window"** — (a) => `بحثت المهارة عن نافذة باسم ${theirs(a.wanted)} فلم تكن مفتوحة، والنوافذ على الشاشة ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`  ·  (a) => `the skill looked for a window named ${theirs(a.wanted)}, and it is not open; the windows on the screen are ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`
- **"assertion-process"** — (a) => `تحقّقت المهارة من أن ${theirs(a.wanted)} يعمل، فوجدته لا يعمل`  ·  (a) => `the skill checked whether ${theirs(a.wanted)} is running, and it is not`
- **"assertion-file"** — (a) => `تحقّقت المهارة من وجود ${theirs(a.wanted)}، فلم تجده`  ·  (a) => `the skill checked whether ${theirs(a.wanted)} is there, and it is not`
- **"no-check"** — (a) => `كل خطوة نُفّذت، ولا شيء هنا يتحقق مما فعله ${theirs(a.control || t().thatControl)}، فهذه الجولة لا تدّعي أنها نجحت`  ·  (a) => `every step ran, and nothing here checks what ${theirs(a.control || t().thatControl)} did, so this run does not claim it worked`
- **"assertion-gone"** — (a) => `توقّعت المهارة أن ${at(a)} لم يبقَ على الشاشة، فوجدته ما زال عليها`  ·  (a) => `the skill expected ${at(a)} to be gone, and it is still on the screen`
- **modelTestOk** — (name, ms) => `${theirs(name)} أجاب في ${num(ms)} مللي ثانية، فالعنوان يعمل.`  ·  (name, ms) => `${theirs(name)} answered in ${ms} ms, so this address works.`
- **modelHttp** — (status) => `أجاب العنوان برمز ${num(status)}، فهو موجود لكنه لا يجيب كما يجيب النموذج.`  ·  (status) => `The address answered ${status}, so it is there but it would not answer as a model.`
- **modelSet** — (name) => `سيستخدم ${theirs(name)}`  ·  (name) => `Ask will use ${name}`
- **stepWentTo** — (control, kind, program) => `ذهب إلى ${theirs(control)}${kind ? " (" + theirs(kind) + ")" : ""}${program ? " في " + theirs(program) : ""}`  ·  (control, kind, program) => `went to ${control}${kind ? " (" + kind + ")" : ""}${program ? " in " + program : ""}`
- **stepUsed** — (said) => `استعمل ${theirs(said)}`  ·  (said) => `used ${said}`
- **usedHidden** — (n) => (n === 1 ? "كُتب (مخفي، حرف واحد)" : `كُتب (مخفي، ${num(n)} حرفاً)`)  ·  (n) => (n === 1 ? "typed (hidden, 1 character)" : `typed (hidden, ${n} characters)`)
- **"ask-ran-not-met"** — (a) => `نُفِّذت كل الخطوات، وذهب كل منها إلى عنصر سمّاه الجواب على هذه الشاشة. لكن التحقّق الذي حدّدته كلماتك لم ينجح: ${theirs(a.why || "لم يكتب التطبيق سبباً")}. لا أستطيع أن أرى أيّ عنصر كان ينبغي للجواب أن يختاره، فلا أستطيع أن أقول لك أأخطأ الجواب في الاختيار أم فعلت الشاشة شيئاً آخر.`  ·  (a) => `every step ran, and every one went to a control the answer named on this screen. The check your words gave did not pass: ${theirs(a.why || "the app wrote no reason")}. The app cannot see which control the answer should have chosen, so it cannot tell you whether the answer picked the wrong one or the screen did something else.`
- **askUnpredictedeffectNamed** — (name) => `لا أستطيع أن أعرف ما سيفعله الضغط على ${q(theirs(name))}. أضغطه؟`  ·  (name) => `I can't tell what pressing ${q(theirs(name))} will do. Press it?`
- **askNeedsapprovalNamed** — (name) => `الضغط على ${q(theirs(name))} يغيّر شيئًا. أفعله؟`  ·  (name) => `Pressing ${q(theirs(name))} changes something. Do it?`
- **keptAs** — (name) => `حُفظت باسم ${q(theirs(name))}`  ·  (name) => `Kept as ${q(theirs(name))}`
- **foundIt** — (what) => `وُجد ${what}`  ·  (what) => `found ${what}`
- **pickedWhat** — (what) => `اخترت ${what}.`  ·  (what) => `You picked ${what}.`
- **retargeted** — (what) => `تم التغيير: ${what}`  ·  (what) => `Changed: ${what}`
- **usedIt** — (what) => `استُخدم «${what}»`  ·  (what) => `used “${what}”`
- **deleteAsk** — (name) => `حذف ${q(theirs(name))}؟ سيُحذف معها اختصارها وموعدها.`  ·  (name) => `Delete "${name}"? Its hotkey and its schedule go with it.`
- **schedDaily** — (at) => `كل يوم الساعة ${num(at)}`  ·  (at) => `every day at ${num(at)}`
- **schedEvery** — (n) => `كل ${num(n)} دقيقة`  ·  (n) => `every ${num(n)} minutes`
- **schedWeekly** — (days, at) => `أيام ${days} الساعة ${num(at)}`  ·  (days, at) => `every ${days} at ${num(at)}`
- **schedDaysTwo** — (a, b) => `${a} و${b}`  ·  (a, b) => `${a} and ${b}`
- **schedAnd** — (name) => ` و${name}`  ·  (name) => ` and ${name}`
- **skillCount** — (n) => (n === 1 ? "مهارة واحدة" : n === 2 ? "مهارتان" : n <= 10 ? `${num(n)} مهارات` : `${num(n)} مهارة`)  ·  (n) => `${num(n)} ${n === 1 ? "skill" : "skills"}`
- **nextInMinutes** — (n) => (n === 1 ? "بعد دقيقة" : n === 2 ? "بعد دقيقتين" : n <= 10 ? `بعد ${num(n)} دقائق` : `بعد ${num(n)} دقيقة`)  ·  (n) => (n === 1 ? "in a minute" : `in ${num(n)} minutes`)
- **nextInHours** — (n) => (n === 1 ? "بعد ساعة" : n === 2 ? "بعد ساعتين" : n <= 10 ? `بعد ${num(n)} ساعات` : `بعد ${num(n)} ساعة`)  ·  (n) => (n === 1 ? "in an hour" : `in ${num(n)} hours`)
- **nextInDays** — (n) => (n === 1 ? "بعد يوم" : n === 2 ? "بعد يومين" : n <= 10 ? `بعد ${num(n)} أيام` : `بعد ${num(n)} يوم`)  ·  (n) => (n === 1 ? "in a day" : `in ${num(n)} days`)
- **keySet** — (c) => `تعمل بـ ${c}`  ·  (c) => `Runs on ${c}`
- **whenSet** — (w) => `أصبحت تعمل ${w}`  ·  (w) => `Set to run ${w}`
- **waitingFor** — (w) => `النافذة ${w} على الشاشة، ننتظر العنصر أن يظهر`  ·  (w) => `the window ${w} is on screen, waiting for the control to appear`
- **ran** — (status, ms) => `تم التشغيل: ${status} في ${num(ms)} مللي ثانية`  ·  (status, ms) => `ran: ${status} in ${ms} ms`
- **firstRun** — (steps, checks) => `عند تشغيلها ستنفّذ ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? `${num(steps)} خطوات` : `${num(steps)} خطوة`}` + ` ثم تتحقّق من ${checks === 1 ? "تحقّق واحد" : checks === 2 ? "تحقّقين" : checks <= 10 ? `${num(checks)} تحقّقات` : `${num(checks)} تحقّقاً`}.`  ·  (steps, checks) => `When you run it, it will do ${steps === 1 ? "1 step" : steps + " steps"} and then check ${checks === 1 ? "1 check" : checks + " checks"}.`
- **minutesAgo** — (n) => (n === 1 ? "منذ دقيقة" : n === 2 ? "منذ دقيقتين" : n <= 10 ? `منذ ${n} دقائق` : `منذ ${n} دقيقة`)  ·  (n) => `${n} minutes ago`
- **offerWhy** — (times, steps) => `فعلت هذا ${times === 1 ? "مرة واحدة" : times === 2 ? "مرتين" : `${num(times)} مرات`}. كمهارة تصير ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? num(steps) + " خطوات" : num(steps) + " خطوة"}، وتستطيع أن تتحقّق من نفسها.`  ·  (times, steps) => `You did this ${times} times. As a skill it is ${steps === 1 ? "1 step" : steps + " steps"}, and it can check itself.`
- **offerKept** — (name) => `حُفظت «${theirs(name)}». إنها على الرف.`  ·  (name) => `Kept "${name}". It is on the shelf.`
- **updateSays** — (v) => `صدرت نسخة أحدث من دستور: ${v}`  ·  (v) => `A newer Dastur is out: ${v}`
- **inProgram** — (p) => ` في ${p}`  ·  (p) => ` in ${p}`
- **foundAt** — (at, size) => `عند <span class="ltr num">${esc(at)}</span> بحجم <span class="ltr num">${esc(size)}</span>`  ·  (at, size) => `<span class="ltr num">${esc(at)} ${esc(size)}</span>`
- **stepOpen** — (p) => `افتح ${p}`  ·  (p) => `open ${p}`
- **stepPress** — (c, w) => `اضغط ${c}${w}`  ·  (c, w) => `press ${c}${w}`
- **stepFocus** — (c, w) => `ضع المؤشر في ${c}${w}`  ·  (c, w) => `put the cursor in ${c}${w}`
- **stepType** — (c, w) => `اكتب في ${c}${w}`  ·  (c, w) => `type into ${c}${w}`
- **stepClick** — (c, w) => `انقر ${c}${w}`  ·  (c, w) => `click ${c}${w}`
- **stepKeys** — (k) => `اضغط ${k}`  ·  (k) => `press ${k}`
- **stepWaitWindow** — (p) => `انتظر حتى يُفتح ${p}`  ·  (p) => `wait for ${p} to open`
- **stepWaitElement** — (c) => `انتظر حتى يظهر ${c}`  ·  (c) => `wait for ${c} to appear`
- **stepWaitGone** — (c) => `انتظر حتى يختفي ${c}`  ·  (c) => `wait for ${c} to go away`
- **assertWindow** — (v) => `النافذة ${v} على الشاشة`  ·  (v) => `the window ${v} is on screen`
- **assertText** — (v, c) => `${v} موجود في ${c}`  ·  (v, c) => `${v} is in ${c}`
- **assertElement** — (c) => `${c} على الشاشة`  ·  (c) => `${c} is on screen`
- **assertValue** — (c, v) => `${c} يعرض ${v}`  ·  (c, v) => `${c} reads ${v}`
- **assertFile** — (v) => `الملف ${v} موجود`  ·  (v) => `the file ${v} exists`
- **assertProcess** — (p) => `${p} قيد التشغيل`  ·  (p) => `${p} is running`
- **assertGone** — (c) => `${c} لم يبقَ على الشاشة`  ·  (c) => `${c} is gone`
- **whyWhereRecorded** — (c, w, s) => `${c} عند ${w} على ${s}، تماماً حيث وضعتها المهارة`  ·  (c, w, s) => `${c} is at ${w} on ${s}, exactly where the skill put it`
- **whyWindowMoved** — (c, w, s) => `${c} عند ${w} داخل نافذتها، على ${s}: تحرّكت النافذة ولم يتحرّك العنصر`  ·  (c, w, s) => `${c} is ${w} inside its window, on ${s}: the window moved, the control did not`
- **whyScreenMoved** — (c, s) => `${c} على ${s} حيث سجّلتها المهارة، وإن كانت النافذة قد تحرّكت`  ·  (c, s) => `${c} is on ${s} where the skill recorded it, though the window moved`
- **whyById** — (c) => `وُجد ${c} بمعرّف الأتمتة، فهو العنصر نفسه وإن لم تكن الشاشة هي المسجَّلة`  ·  (c) => `${c} was found by its automation id, so it is the same control even on a screen that is not the recorded one`
- **whyByName** — (c, s) => `وُجد ${c} بالاسم والنوع على ${s}`  ·  (c, s) => `${c} was found by name and type on ${s}`
- **whyWindowRight** — (w) => `النافذة ${w} على الشاشة، فالنافذة صحيحة والعنصر لم يظهر بعد`  ·  (w) => `the window ${w} is on screen, so the window is right and the control is not visible yet`
- **whyLearnedBefore** — (why, when, who) => `عُرفت هذه الشاشة من قبل: ${why} (تعلّمها في ${when} من ${who})`  ·  (why, when, who) => `this screen has been worked out before: ${why} (learned ${when} from ${who})`

## The line under a run: why the control was chosen

- **whyTitle** — لماذا اختار ذلك  ·  Why it went there
- **whyUnknown** — اتُّخذ قرار في هذه الخطوة، وليست في النافذة كلمات تقول لماذا: التفصيل في السجل  ·  this step was decided, and the window has no words for why: the log has it

## What a check says when it passes or fails

- **assertionsTitle** — التحقّقات  ·  Assertions

## What a step says

- **stepsTitle** — الخطوات  ·  Steps
- **pickFor** — أشِر إلى العنصر  ·  Point at the control
- **runByPosition** — شغّلها بموضعها  ·  Run it by position
- **failedStepHelp** — «اختر له» تجعل المهارة تتعلّم العنصر الذي تشير إليه. «شغّلها بموضعها» تنقر حيث سجّلتها المهارة ولو تغيّرت الشاشة، فقد تصيب غير العنصر.  ·  "Pick for it" teaches the skill the control you point at. "Run it by position" clicks where the skill recorded it even if the screen has changed, so it may touch something else.
- **picking** — انقر العنصر الذي يجب أن تستخدمه هذه الخطوة.  ·  Click the control this step should use.
- **pickedUse** — استخدم هذا  ·  Use this
- **pickedLeave** — اتركه  ·  Leave it
- **stepPicture** — الصورة  ·  Picture
- **stepNoPicture** — لا صورة لهذه الخطوة.  ·  There is no picture for this step.
- **stepWaitMoment** — انتظر لحظة  ·  wait a moment

## While a run is going

- **stop** — إيقاف  ·  Stop
- **stopping** — جارٍ الإيقاف...  ·  Stopping...
- **stopRun** — أوقِف  ·  Stop
- **running** — قيد التشغيل...  ·  Running...

## The offer to keep a skill

- **offerAdd** — أضف التحقّق  ·  Add the check
- **offerLater** — ليس الآن  ·  Not now
- **teachHint** — أرِني مهمة مرة واحدة لتصبح مهارة تشغّلها متى شئت.  ·  Show me a task once and it becomes a skill you can run, hotkey or schedule.
- **teach** — علّم مهارة  ·  Teach a skill
- **teachAnother** — علّم مهارة أخرى  ·  Teach another skill
- **teaching** — يُسجَّل الآن. نفّذ المهمة في النافذة الأخرى، ثم اضغط {key} للإيقاف.  ·  Recording. Do the task in the other window, then press {key} to stop.
- **offerTitle** — أتحفظ هذه كمهارة؟  ·  Keep this as a skill?
- **offerRefine** — هذا يحدّث مهارة عندك بالفعل.  ·  This updates a skill you already have.
- **offerKeep** — احفظها  ·  Keep it
- **offerNot** — ليس الآن  ·  Not now
- **offerDismissed** — لم تُحفظ. ولن يسأل عن هذه مرة أخرى.  ·  Not kept. It will not ask about this one again.

## Keys, schedules and programs

- **taken** — محجوز  ·  taken

## The panel of one skill

- **notRun** — لم تُشغَّل بعد  ·  Not run yet

## The shelf and the search

- **find** — ابحث عن مهارة  ·  Find a skill
- **skills** — المهارات  ·  Skills
- **none** — لا توجد مهارات بعد.  ·  Nothing on the shelf yet.
- **noMatch** — لا توجد مهارة بهذا الاسم.  ·  No skill matches that.
- **empty** —   ·  

## Asking a model, and the model's answer

- **ask** — اسأل  ·  Ask
- **askTitle** — ماذا تريد أن يُنجَز؟  ·  What do you want done?
- **askHint** — قلها بكلماتك. سأنجزها على الشاشة مرة واحدة وأحفظ ما نجح كمهارة تشغّلها متى شئت.  ·  Say it in your own words. I will work it out on the screen once and keep what worked as a skill you can run again.
- **modelTitle** — النموذج  ·  Model
- **modelSave** — حفظ  ·  Save
- **modelSaved** — تم الحفظ  ·  Saved
- **modelSavedEmpty** — أُزيل  ·  Cleared
- **modelTest** — اختبار  ·  Test
- **modelTesting** — جارٍ السؤال...  ·  Asking...
- **modelNoAnswer** — لم يُجب شيء على هذا العنوان، فتأكد أن النموذج يعمل وأن العنوان صحيح.  ·  Nothing answered at that address, so check that the model is running and that the address is right.
- **modelNoName** — أعطِ النموذج اسماً أولاً: العنوان وحده لا يقول أي نموذج تسأل عنه.  ·  Give the model a name first: the address alone does not say which model to ask.
- **modelNotAModel** — أجاب العنوان، لكن بما لا يُقرأ كردّ نموذج.  ·  The address answered, but with nothing that reads as a model's reply.
- **modelWhere** — من أين يأتي النموذج: Ollama أو LM Studio على هذا الجهاز. شغّله، ثم انسخ العنوان واسم النموذج الذي يعرضه.  ·  Where one comes from: Ollama or LM Studio, on this PC. Start it, then copy the address and the model name it shows.
- **modelUnset** — لا يوجد نموذج بعد  ·  No model yet
- **modelHint** — المهارات تعمل بلا نموذج. أما اسأل فيحتاج نموذجاً: خادم يفهم صيغة OpenAI، على هذا الجهاز أو على عنوان تحدده.  ·  Skills run without a model. Ask needs one: a server that speaks the OpenAI chat shape, on this PC or one you point it at.
- **askPlaceholder** — اكتب كلمة «hello» في الملاحظة ثم احفظها  ·  Put the words hello into the note and save it
- **askEmpty** — اكتب ما تريد مني أن أفعله. وإذا وضعت الكلمات التي تريد كتابتها بين علامتي تنصيص، أستطيع أن أتحقّق من أنها ظهرت صحيحة.  ·  Write what you want me to do. If you put the exact words you want typed in quotes, I can check they came out right.
- **askGo** — نفّذ  ·  Do it
- **asking** — يُنجَز على الشاشة…  ·  Working it out on the screen…
- **askNeedsWords** — اكتب الكلمات بين علامتي تنصيص، وقل كيف ستعرف أنها نجحت.  ·  Name the words in quotes, and say how you would know it worked.
- **askNeedsWordsWhy** — حينها يكتب التطبيق تلك الكلمات بنفسه ويتحقق من النتيجة، ويُحفظ ما نجح كمهارة تشغّلها متى شئت.  ·  Then the app types those words itself and checks the result, and what worked is kept as a skill you can run again.

## Updating, renaming, removing

- **rename** — أعِد التسمية  ·  Rename
- **removeKey** — أزِل  ·  Remove
- **updateGet** — تنزيل  ·  Download

## The window itself

- **dir** — rtl  ·  ltr
- **brand** — دستور  ·  Dastur
- **activity** — السجل  ·  Activity
- **openLibrary** — افتح المجلد  ·  Open the folder
- **activityTitle** — ما الذي شُغّل  ·  What has run
- **activityHint** — كل تشغيل، الأحدث أولاً، مع مدّته وكيف انتهى.  ·  Every run, newest first, with how long it took and how it ended.

## Everything else

- **verified** — تم التحقق  ·  Verified
- **healed** — تم التحقق بعد إصلاح  ·  Verified, healed
- **paused** — متوقفة بانتظارك  ·  Paused for you
- **failed** — فشل  ·  Failed
- **unverified** — تم التشغيل، بلا تحقق  ·  Ran, nothing checked
- **never** — لم تُشغَّل بعد  ·  Not run yet
- **historyTitle** — آخر التشغيلات  ·  Last runs
- **learnedTitle** — ما عُرف على هذه الشاشة  ·  Learned on this screen
- **noDecisions** — لا تشغيل بعد، فلم يُقرَّر شيء.  ·  No run yet, so nothing has been decided.
- **"no-identity"** — لا يعطي هذا العنصر ويندوز أي وصف يُهتدى به، فلا يمكن إيجاده بالاسم: لا سبيل إلى تشغيله إلا في موضعه الذي سُجّل فيه.  ·  This control tells Windows nothing about itself, so it cannot be found by name: it can only be replayed where it was recorded.
- **"target has no automation id, name or class; replay needs coordinates for this step"** — لا يعطي هذا العنصر ويندوز أي وصف يُهتدى به، فلا يمكن إيجاده بالاسم: لا سبيل إلى تشغيله إلا في موضعه الذي سُجّل فيه.  ·  This control tells Windows nothing about itself, so it cannot be found by name: it can only be replayed where it was recorded.
- **"nothing-recorded"** — لم يُسجَّل شيء. نفّذ المهمة مرة واحدة في النافذة التي تعمل عليها، ثم أوقف التسجيل.  ·  Nothing was recorded. Do the task once in the window you are working in, then stop the lesson.
- **ceiling** — أُنهي التشغيل لأنه توقّف عن الاستجابة: خطوة لم تُكمل عملها. الخطوات أدناه تُبيّن أين توقّف.  ·  The run was ended because it stopped responding: a step never came back. The steps below show where it was.
- **"save-denied"** — لم يُحفظ ذلك: رفض ويندوز الإذن بالكتابة في مجلد المهارة.  ·  That could not be saved: Windows refused permission to write in {folder}.
- **"save-inuse"** — لم يُحفظ ذلك: برنامج آخر يفتح ذلك الملف الآن.  ·  That could not be saved: another program has that file open.
- **"save-full"** — لم يُحفظ ذلك: القرص ممتلئ.  ·  That could not be saved: the disk is full.
- **"save-failed"** — لم يُحفظ ذلك، ولم يذكر ويندوز سبباً.  ·  That could not be saved, and Windows gave no reason. The skill's folder is {folder}.
- **theWindow** — النافذة المطلوبة  ·  the window
- **thatControl** — ذلك العنصر  ·  that control
- **nothingThere** — لا شيء  ·  nothing
- **listSeparator** — ،   ·  , 
- **controlType** — { document: "مستند", edit: "حقل", button: "زر", window: "نافذة", pane: "لوحة", menu: "قائمة", "menu-item": "عنصر قائمة", list: "قائمة", "list-item": "عنصر قائمة", text: "نص", "check-box": "مربّع اختيار", "combo-box": "قائمة منسدلة", hyperlink: "رابط", tab: "تبويب", "tab-item": "تبويب", tree: "شجرة", "tree-item": "عنصر", slider: "شريط تمرير", image: "صورة", group: "مجموعة", table: "جدول", "data-item": "عنصر بيانات", "tool-bar": "شريط أدوات", "scroll-bar": "شريط تمرير", "split-button": "زر", "title-bar": "شريط العنوان", header: "ترويسة", "header-item": "ترويسة", "progress-bar": "شريط تقدّم", custom: "عنصر", }  ·  { document: "document", edit: "field", button: "button", window: "window", pane: "pane", menu: "menu", "menu-item": "menu item", list: "list", "list-item": "list item", text: "text", "check-box": "check box", "combo-box": "list box", hyperlink: "link", tab: "tab", "tab-item": "tab", tree: "tree", "tree-item": "item", slider: "slider", image: "image", group: "group", table: "table", "data-item": "row", "tool-bar": "toolbar", "scroll-bar": "scroll bar", "split-button": "button", "title-bar": "title bar", header: "header", "header-item": "header", "progress-bar": "progress bar", custom: "control", }
- **controlTypeOther** — عنصر  ·  control
- **goneTitle** — لا يوجد مجلد في هذا العنوان، فلم يفتح دستور مكتبة.  ·  There is no folder at this address, so Dastur did not open a library.
- **goneSub** — لم يُنشأ شيء هناك ولم يُحذف شيء. إن كانت مهاراتك في مجلد آخر، فافتح دستور بلا مجلد لتستخدم المكتبة في ملفك الشخصي، أو شغّله على المجلد الذي فيه مهاراتك.  ·  Nothing was created there and nothing was taken away. If your skills are in another folder, open Dastur without one to use the library in your own profile, or start it with the folder your skills are in.
- **noDecisionsNeeded** — لم تكن هناك حاجة إلى قرار: كل خطوة فعلت ما تقوله المهارة.  ·  Nothing had to be decided: every step did what the skill says.
- **noChecks** — لا توجد تحقّقات على هذه المهارة بعد.  ·  No checks on this skill yet.
- **nameLabel** — اسم المهارة  ·  Name this skill
- **noRuns** — لم يُشغَّل شيء بعد.  ·  Nothing has run yet.
- **"ask-no-model"** — لا يوجد نموذج بعد، فليس هناك ما يُسأل عنه. ضع عنواناً واسماً في الحقلين تحت الصندوق، أو علّم هذه المهارة بيدك.  ·  No model is set up yet, so there is nothing to ask. Put an address and a name in the two fields under the box, or teach this one by hand instead.
- **"ask-lost"** — لم يعد يعرف موضعه على الشاشة، فتوقّف بدل أن يخمّن.  ·  the run no longer knew where it was on the screen, so it stopped rather than guess.
- **"ask-nowindow"** — لم تكن هناك نافذة أخرى لأعمل عليها: التي كانت في المقدمة هي دستور نفسه. افتح النافذة التي تريد أن أعمل عليها ثم اسألني مرة أخرى.  ·  لم تكن هناك نافذة أخرى لأعمل عليها: التي كانت في المقدمة هي دستور نفسه. افتح النافذة التي تريد أن أعمل عليها ثم اسألني مرة أخرى.
- **"ask-nowindow"** — لم تكن هناك نافذة أخرى لأعمل عليها: التي كانت في المقدمة هي دستور نفسه. افتح النافذة التي تريد أن أعمل عليها ثم اسألني مرة أخرى.  ·  لم تكن هناك نافذة أخرى لأعمل عليها: التي كانت في المقدمة هي دستور نفسه. افتح النافذة التي تريد أن أعمل عليها ثم اسألني مرة أخرى.
- **"ask-model-nocontrol"** — طلب النموذج عنصراً ليس على هذه الشاشة، فلم يُعمل شيء بذلك الجواب. ربما تغيّرت الشاشة بعد أن سُئل النموذج.  ·  the model asked for a control that is not on this screen, so nothing was done with that answer. The screen may have changed since the model was asked.
- **"ask-model-ambiguous"** — طلب النموذج عنصراً يمكن أن يكون أكثر من شيء على هذه الشاشة، فلم يُعمل شيء بذلك الجواب بدل أن يخمّن أيّها.  ·  the model asked for a control that more than one thing on this screen could be, so nothing was done with that answer rather than guessing which one.
- **"ask-model-unreadable"** — أجاب النموذج، لكن بما لا أستطيع تنفيذه، فلم يُجرَّب شيء.  ·  the model answered, but not with something I can do, so nothing was tried.
- **"ask-ran-unchecked"** — نُفِّذت كل الخطوات، وذهب كل منها إلى عنصر سمّاه الجواب على هذه الشاشة. لكن كلماتك لم تقل كيف أعرف أنه نجح، فليس أمامي ما أتحقّق منه، ولا أستطيع أن أقول لك هل فعلت هذه الخطوات ما أردت.  ·  every step ran, and every one went to a control the answer named on this screen. Your words did not say how to tell it worked, so there is nothing here the app can check, and it cannot tell you whether these steps did what you wanted.
- **"ask-gaveup"** — نفدت خطواته قبل أن يُنجز ما طلبته.  ·  the run used up its steps before it finished what you asked for.
- **"ask-stuck"** — أعاد الشيء نفسه مراراً دون أن يتغيّر شيء، فتوقّف.  ·  the run did the same thing again and again without anything changing, so it stopped.
- **"ask-failed"** — تعثّر في خطوة منه، فتوقّف عندها.  ·  a step of the run went wrong, so it stopped there.
- **"ask-model-silent"** — لم يُجب النموذج، فلم يُجرَّب شيء. تأكد أنه يعمل، وأن العنوان والاسم في الحقلين تحت الصندوق صحيحان.  ·  the model did not answer, so nothing was tried. Check that it is running, and that the address and the name in the two fields under the box are right.
- **"ask-stopped"** — أُوقف قبل أن ينتهي.  ·  the run was stopped before it finished.
- **"ask-needsapproval"** — توقّف عند خطوة تُغيّر شيئاً، وينتظر منك الموافقة.  ·  it stopped at a step that changes something, and it is waiting for you to say yes.
- **"ask-unknowncontrol"** — لا شيء مكتوب على هذا الزر، فلا أستطيع أن أعرف ما يفعله الضغط عليه. أضغطه؟  ·  Nothing is written on this button, so I can't tell what pressing it does. Press it?
- **"ask-unpredictedeffect"** — لا أستطيع أن أعرف ما سيفعله الضغط على هذا العنصر. أضغطه؟  ·  I can't tell what pressing this will do. Press it?
- **"promotion-unfinished"** — لم يكتمل التشغيل.  ·  the run did not finish.
- **"promotion-nothing-replayed"** — اكتمل التشغيل لكنه لم يحفظ سجلاً لما فعله.  ·  it finished but kept no record of what it did.
- **"promotion-cannot-check"** — ما فعله لا يستطيع أن يتحقّق من نفسه.  ·  what the run did could not be checked.
- **notKept** — لم تُحفظ  ·  It was not kept
- **changes** — يغيّر شيئًا  ·  changes something
- **repaired** — أصلحها المُصلح  ·  repaired by the healer
- **run** — شغّل  ·  Run
- **delete** — احذف  ·  Delete
- **deleteGo** — احذفها  ·  Delete it
- **cancel** — أبقِها  ·  Keep it
- **triggers** — { manual: "يدويًا", app: "من النافذة", hotkey: "باختصار", schedule: "بجدولة" }  ·  { manual: "by hand", app: "from the window", hotkey: "from a key", schedule: "on a schedule" }
- **keyLabel** — الاختصار  ·  Key
- **runsLabel** — متى تعمل  ·  Runs
- **setKey** — اختر اختصارًا  ·  Set a key
- **pressKeys** — اضغط المفاتيح  ·  Press the keys
- **neverOnItsOwn** — عند تشغيلها فقط  ·  Only when you run it
- **dayNames** — { monday: "الاثنين", tuesday: "الثلاثاء", wednesday: "الأربعاء", thursday: "الخميس", friday: "الجمعة", saturday: "السبت", sunday: "الأحد" }  ·  { monday: "Monday", tuesday: "Tuesday", wednesday: "Wednesday", thursday: "Thursday", friday: "Friday", saturday: "Saturday", sunday: "Sunday" }
- **nextNow** — بعد لحظات  ·  any moment now
- **dailyAt** — كل يوم  ·  Every day
- **everyMinutes** — كل فترة  ·  Every so often
- **onDays** — في أيام معينة  ·  On certain days
- **dayShort** — (d) => ({ mon: "إث", tue: "ثل", wed: "أر", thu: "خم", fri: "جم", sat: "سب", sun: "أح" })[d] || d  ·  (d) => ({ mon: "Mon", tue: "Tue", wed: "Wed", thu: "Thu", fri: "Fri", sat: "Sat", sun: "Sun" })[d] || d
- **minutes** — دقيقة  ·  minutes
- **save** — احفظ  ·  Save
- **keyCleared** — لا اختصار لها الآن  ·  No key for it now
- **whenCleared** — لم تعد تعمل وحدها  ·  No longer runs on its own
- **needsModifier** — أضف Ctrl أو Alt أو Shift  ·  Add Ctrl, Alt or Shift
- **justNow** — الآن  ·  just now
- **today** — اليوم  ·  today
- **yesterday** — أمس  ·  yesterday
- **watchOff** — يستطيع دستور أن يلاحظ مهمة تكرّرها فيعرض عليك حفظها كمهارة. لا يراقب إلا إذا طلبت، وعلى هذا الجهاز وحده.  ·  Dastur can notice a task you repeat and offer to keep it as a skill. It watches only if you ask, and only on this PC.
- **watchOn** — يراقب الآن. يحفظ الاقتراح على هذا الجهاز ولا شيء غيره، ولا يشغّل شيئاً من تلقاء نفسه.  ·  Watching. It keeps a suggestion on this PC and nothing else, and it never runs anything by itself.
- **watchStart** — راقب ما أكرّره  ·  Watch for repeats
- **watchStop** — أوقِف المراقبة  ·  Stop watching
- **evidenceOff** — يستطيع دستور أن يحفظ صورة لكل خطوة، فتُنظَر الجولة بعدها.  ·  Dastur can keep a picture of every step, so a run can be looked at afterwards.
- **evidenceOn** — يحفظ صورة لكل خطوة. كل جولة تصير أطول قليلاً.  ·  Keeping a picture of every step. Each run takes a little longer.
- **evidenceStart** — احفظ الصور  ·  Keep pictures
- **evidenceStop** — أوقِف حفظ الصور  ·  Stop keeping pictures
- **it** — العنصر  ·  it
- **noControlMatched** — لم يجد عنصرًا مطابقًا  ·  no control matched
- **ruleName** — (id) => ({ geometry: "الموضع", description: "الوصف", window: "النافذة", shape: "الشكل", model: "النموذج" })[id] || t().ruleOther  ·  (id) => ({ geometry: "geometry", description: "description", window: "window", shape: "shape", model: "model" })[id] || t().ruleOther
- **ruleOther** — قاعدة  ·  a rule
