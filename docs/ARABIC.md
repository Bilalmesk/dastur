# Every sentence the window says

Arabic beside English, one sentence per line, generated from the window's own table by `scripts/arabic-list.py`.
If this file and the table disagree, the check in `scripts/land.sh` fails: the list is not a document about the app,
it is the app's words.

The first group is the one that needs a reader rather than a check: a sentence that puts a count or a name inside a
grammatical frame. Every one of those can be wrong in a way that looks exactly like being right.

## Sentences with a value inside them

- **steps** — (n) => (n === 1 ? "خطوة واحدة" : n === 2 ? "خطوتان" : n <= 10 ? `${n} خطوات` : `${n} خطوة`)  ·  (n) => (n === 1 ? "1 step" : `${n} steps`)
- **assertions** — (n) => (n === 1 ? "تحقّق واحد" : n === 2 ? "تحقّقان" : n <= 10 ? `${n} تحقّقات` : `${n} تحقّقاً`)  ·  (n) => (n === 1 ? "1 assertion" : `${n} assertions`)
- **verdict** — (status, ms) => status === "never" ? "لم تُشغَّل بعد" : `${strings.ar[status]} في ${ms} مللي ثانية`  ·  (status, ms) => status === "never" ? "Not run yet" : `${strings.en[status]} in ${ms} ms`
- **"control-not-visible"** — (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية، ولم يكن على الشاشة ما يشبهه.`  ·  (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms, and nothing on the screen looked like it`
- **"control-not-matched"** — (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية. أقرب ما وُجد ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}، ولم يبلغ من التشابه إلا ${num(a.nearestScore)} من ${num(a.neededScore)} لازمة.`  ·  (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms. The closest thing on the screen was ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}, and it only reached ${num(a.nearestScore)} of the ${num(a.neededScore)} it needs`
- **"window-not-present"** — (a) => `لم تظهر نافذة ${theirs(a.window || t().theWindow)} خلال ${num(a.waitMs)} مللي ثانية. تأكّد أن البرنامج مفتوح، وأن المهارة تسمّي النافذة التي تستعملها`  ·  (a) => `${theirs(a.window || t().theWindow)} did not appear within ${num(a.waitMs)} ms. Check that the program is open, and that the skill names the window you use`
- **"program-not-running"** — (a) => `البرنامج ${theirs(a.program || a.window)} لا يعمل، فلم تظهر نافذته. افتحه، أو تأكّد أن المهارة تسمّي البرنامج الذي تستعمله`  ·  (a) => `${theirs(a.program || a.window)} is not running, so its window never appeared. Open it, or check that the skill names the program you use`
- **"assertion-value"** — (a) => `تحقّقت المهارة من ${at(a)}، فوجدت ${theirs(a.saw || t().nothingThere)}، وكانت تتوقّع ${theirs(a.wanted)}`  ·  (a) => `the skill checked what ${at(a)} holds, and it is not what the skill says it should be: it holds ${theirs(a.saw || t().nothingThere)}, and the skill expected ${theirs(a.wanted)}`
- **"assertion-present"** — (a) => `بحثت المهارة عن ${at(a)} فلم تجده على الشاشة`  ·  (a) => `the skill looked for ${at(a)} and it is not on the screen`
- **"assertion-text"** — (a) => `في ${at(a)} بحثت المهارة عن ${theirs(a.wanted)} فلم تجده، والذي فيه ${theirs(a.saw || t().nothingThere)}`  ·  (a) => `in ${at(a)} the skill looked for ${theirs(a.wanted)} and did not find it; what is there is ${theirs(a.saw || t().nothingThere)}`
- **"assertion-window"** — (a) => `بحثت المهارة عن نافذة باسم ${theirs(a.wanted)} فلم تكن مفتوحة، والنوافذ على الشاشة ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`  ·  (a) => `the skill looked for a window named ${theirs(a.wanted)}, and it is not open; the windows on the screen are ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`
- **"assertion-process"** — (a) => `تحقّقت المهارة من أن ${theirs(a.wanted)} يعمل، فوجدته لا يعمل`  ·  (a) => `the skill checked whether ${theirs(a.wanted)} is running, and it is not`
- **"assertion-file"** — (a) => `تحقّقت المهارة من وجود ${theirs(a.wanted)}، فلم تجده`  ·  (a) => `the skill checked whether ${theirs(a.wanted)} is there, and it is not`
- **modelTestOk** — (name, ms) => `${name} أجاب في ${ms} مللي ثانية، فالعنوان يعمل.`  ·  (name, ms) => `${name} answered in ${ms} ms, so this address works.`
- **modelSet** — (name) => `سيستخدم ${name}`  ·  (name) => `Ask will use ${name}`
- **asked** — (status, steps) => `${status} بعد ` + (steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? `${steps} خطوات` : `${steps} خطوة`)  ·  (status, steps) => `${status} after ${steps} step(s)`
- **keptAs** — (name) => `حُفظت باسم "${name}"`  ·  (name) => `Kept as "${name}"`
- **foundIt** — (what) => `وجد ${what}`  ·  (what) => `found ${what}`
- **pickedWhat** — (what) => `اخترت ${what}.`  ·  (what) => `You picked ${what}.`
- **retargeted** — (what) => `تم التغيير: ${what}`  ·  (what) => `Changed: ${what}`
- **usedIt** — (what) => `استخدم «${what}»`  ·  (what) => `used “${what}”`
- **deleteAsk** — (name) => `حذف "${name}"؟ سيُحذف معها اختصارها وموعدها.`  ·  (name) => `Delete "${name}"? Its hotkey and its schedule go with it.`
- **keySet** — (c) => `تعمل بـ ${c}`  ·  (c) => `Runs on ${c}`
- **whenSet** — (w) => `أصبحت تعمل ${w}`  ·  (w) => `Set to run ${w}`
- **waitingFor** — (w) => `النافذة ${w} على الشاشة، ننتظر العنصر أن يظهر`  ·  (w) => `the window ${w} is on screen, waiting for the control to appear`
- **ran** — (status, ms) => `تم التشغيل: ${status} في ${ms} مللي ثانية`  ·  (status, ms) => `ran: ${status} in ${ms} ms`
- **firstRun** — (steps, checks) => `عند تشغيلها ستنفّذ ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? `${steps} خطوات` : `${steps} خطوة`}` + // After "من" the noun is genitive, so it is "تحقّق واحد" and not "تحقّقاً واحداً": the case belongs to the sentence, and the // sentence is where it has to be right. ` ثم تتحقّق من ${checks === 1 ? "تحقّق واحد" : checks === 2 ? "تحقّقين" : checks <= 10 ? `${checks} تحقّقات` : `${checks} تحقّقاً`}.`  ·  (steps, checks) => `When you run it, it will do ${steps === 1 ? "1 step" : steps + " steps"} and then check ${checks === 1 ? "1 check" : checks + " checks"}.`
- **minutesAgo** — (n) => (n === 1 ? "منذ دقيقة" : n === 2 ? "منذ دقيقتين" : n <= 10 ? `منذ ${n} دقائق` : `منذ ${n} دقيقة`)  ·  (n) => `${n} minutes ago`
- **offerWhy** — (times, steps) => `فعلت هذا ${times} مرات. كمهارة تصير ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? steps + " خطوات" : steps + " خطوة"}، وتستطيع أن تتحقّق من نفسها.`  ·  (times, steps) => `You did this ${times} times. As a skill it is ${steps === 1 ? "1 step" : steps + " steps"}, and it can check itself.`
- **offerKept** — (name) => `حُفظت «${name}». إنها على الرف.`  ·  (name) => `Kept "${name}". It is on the shelf.`
- **updateSays** — (v) => `صدر إصدار أحدث من دستور: ${v}`  ·  (v) => `A newer Dastur is out: ${v}`
- **inProgram** — (p) => ` في ${p}`  ·  (p) => ` in ${p}`, // The found line's numbers, with the words between them: the literals stay left-to-right, the sentence does not.
- **foundAt** — (at, size) => `عند <span class="ltr num">${esc(at)}</span> بحجم <span class="ltr num">${esc(size)}</span>`  ·  (at, size) => `<span class="ltr num">${esc(at)} ${esc(size)}</span>`, // A step that looked for its control and found nothing. It replaces the found line rather than following it.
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
- **assertProcess** — (p) => `${p} قيد التشغيل`  ·  (p) => `${p} is running`, // Why a step went where it went. The policy's own sentences are English and stay in the log; these are the same // facts said in the window's language.
- **whyWhereRecorded** — (c, w, s) => `${c} عند ${w} على ${s}، تماماً حيث وضعتها المهارة`  ·  (c, w, s) => `${c} is at ${w} on ${s}, exactly where the skill put it`
- **whyWindowMoved** — (c, w, s) => `${c} عند ${w} داخل نافذتها، على ${s}: تحرّكت النافذة ولم يتحرّك العنصر`  ·  (c, w, s) => `${c} is ${w} inside its window, on ${s}: the window moved, the control did not`
- **whyScreenMoved** — (c, s) => `${c} على ${s} حيث سجّلتها المهارة، وإن كانت النافذة قد تحرّكت`  ·  (c, s) => `${c} is on ${s} where the skill recorded it, though the window moved`
- **whyById** — (c) => `وُجد ${c} بمعرّف الأتمتة، فهو العنصر نفسه وإن لم تكن الشاشة هي المسجَّلة`  ·  (c) => `${c} was found by its automation id, so it is the same control even on a screen that is not the recorded one`
- **whyByName** — (c, s) => `وُجد ${c} بالاسم والنوع على ${s}`  ·  (c, s) => `${c} was found by name and type on ${s}`
- **whyWindowRight** — (w) => `النافذة ${w} على الشاشة، فالنافذة صحيحة والعنصر لم يظهر بعد`  ·  (w) => `the window ${w} is on screen, so the window is right and the control is not visible yet`
- **whyLearnedBefore** — (why, when, who) => `عُرفت هذه الشاشة من قبل: ${why} (تعلّمها في ${when} من ${who})`  ·  (why, when, who) => `this screen has been worked out before: ${why} (learned ${when} from ${who})`

## The line under a run: why the control was chosen

- **whyTitle** — لماذا اختار ذلك  ·  Why it went there
- **whyWhereRecorded** — (c, w, s) => `${c} عند ${w} على ${s}، تماماً حيث وضعتها المهارة`  ·  (c, w, s) => `${c} is at ${w} on ${s}, exactly where the skill put it`
- **whyWindowMoved** — (c, w, s) => `${c} عند ${w} داخل نافذتها، على ${s}: تحرّكت النافذة ولم يتحرّك العنصر`  ·  (c, w, s) => `${c} is ${w} inside its window, on ${s}: the window moved, the control did not`
- **whyScreenMoved** — (c, s) => `${c} على ${s} حيث سجّلتها المهارة، وإن كانت النافذة قد تحرّكت`  ·  (c, s) => `${c} is on ${s} where the skill recorded it, though the window moved`
- **whyById** — (c) => `وُجد ${c} بمعرّف الأتمتة، فهو العنصر نفسه وإن لم تكن الشاشة هي المسجَّلة`  ·  (c) => `${c} was found by its automation id, so it is the same control even on a screen that is not the recorded one`
- **whyByName** — (c, s) => `وُجد ${c} بالاسم والنوع على ${s}`  ·  (c, s) => `${c} was found by name and type on ${s}`
- **whyWindowRight** — (w) => `النافذة ${w} على الشاشة، فالنافذة صحيحة والعنصر لم يظهر بعد`  ·  (w) => `the window ${w} is on screen, so the window is right and the control is not visible yet`
- **whyLearnedBefore** — (why, when, who) => `عُرفت هذه الشاشة من قبل: ${why} (تعلّمها في ${when} من ${who})`  ·  (why, when, who) => `this screen has been worked out before: ${why} (learned ${when} from ${who})`
- **whyUnknown** — اتُّخذ قرار في هذه الخطوة، وليست في النافذة كلمات تقول لماذا: التفصيل في السجل  ·  this step was decided, and the window has no words for why: the log has it

## What a check says when it passes or fails

- **assertions** — (n) => (n === 1 ? "تحقّق واحد" : n === 2 ? "تحقّقان" : n <= 10 ? `${n} تحقّقات` : `${n} تحقّقاً`)  ·  (n) => (n === 1 ? "1 assertion" : `${n} assertions`)
- **assertionsTitle** — التحقّقات  ·  Assertions
- **assertWindow** — (v) => `النافذة ${v} على الشاشة`  ·  (v) => `the window ${v} is on screen`
- **assertText** — (v, c) => `${v} موجود في ${c}`  ·  (v, c) => `${v} is in ${c}`
- **assertElement** — (c) => `${c} على الشاشة`  ·  (c) => `${c} is on screen`
- **assertValue** — (c, v) => `${c} يعرض ${v}`  ·  (c, v) => `${c} reads ${v}`
- **assertFile** — (v) => `الملف ${v} موجود`  ·  (v) => `the file ${v} exists`
- **assertProcess** — (p) => `${p} قيد التشغيل`  ·  (p) => `${p} is running`, // Why a step went where it went. The policy's own sentences are English and stay in the log; these are the same // facts said in the window's language.

## What a step says

- **steps** — (n) => (n === 1 ? "خطوة واحدة" : n === 2 ? "خطوتان" : n <= 10 ? `${n} خطوات` : `${n} خطوة`)  ·  (n) => (n === 1 ? "1 step" : `${n} steps`)
- **stepsTitle** — الخطوات  ·  Steps
- **foundIt** — (what) => `وجد ${what}`  ·  (what) => `found ${what}`
- **pickFor** — أشِر إلى العنصر  ·  "Point at the control", // The way through for a control Windows cannot describe: replay it where it was recorded. It re-runs the whole // skill, because a run cannot be resumed halfway, and it is offered on the step that stopped rather than as a // setting, because that is where a person finds out they need it.
- **runByPosition** — شغّلها بموضعها  ·  Run it by position
- **failedStepHelp** — «اختر له» تجعل المهارة تتعلّم العنصر الذي تشير إليه. «شغّلها بموضعها» تنقر حيث سجّلتها المهارة ولو تغيّرت الشاشة، فقد تصيب غير العنصر.  ·  "Pick for it" teaches the skill the control you point at. "Run it by position" clicks where the skill recorded it even if the screen has changed, so it may touch something else.
- **picking** — انقر العنصر الذي يجب أن تستخدمه هذه الخطوة.  ·  Click the control this step should use.
- **pickedWhat** — (what) => `اخترت ${what}.`  ·  (what) => `You picked ${what}.`
- **pickedUse** — استخدم هذا  ·  Use this
- **pickedLeave** — اتركه  ·  Leave it
- **usedIt** — (what) => `استخدم «${what}»`  ·  (what) => `used “${what}”`
- **stepPicture** — الصورة  ·  Picture
- **stepNoPicture** — لا صورة لهذه الخطوة.  ·  "There is no picture for this step.", // The version is put in by renderUpdate, isolated so a number does not jump sides in an Arabic line.
- **foundAt** — (at, size) => `عند <span class="ltr num">${esc(at)}</span> بحجم <span class="ltr num">${esc(size)}</span>`  ·  (at, size) => `<span class="ltr num">${esc(at)} ${esc(size)}</span>`, // A step that looked for its control and found nothing. It replaces the found line rather than following it.
- **stepOpen** — (p) => `افتح ${p}`  ·  (p) => `open ${p}`
- **stepPress** — (c, w) => `اضغط ${c}${w}`  ·  (c, w) => `press ${c}${w}`
- **stepFocus** — (c, w) => `ضع المؤشر في ${c}${w}`  ·  (c, w) => `put the cursor in ${c}${w}`
- **stepType** — (c, w) => `اكتب في ${c}${w}`  ·  (c, w) => `type into ${c}${w}`
- **stepClick** — (c, w) => `انقر ${c}${w}`  ·  (c, w) => `click ${c}${w}`
- **stepKeys** — (k) => `اضغط ${k}`  ·  (k) => `press ${k}`
- **stepWaitWindow** — (p) => `انتظر حتى يُفتح ${p}`  ·  (p) => `wait for ${p} to open`
- **stepWaitElement** — (c) => `انتظر حتى يظهر ${c}`  ·  (c) => `wait for ${c} to appear`
- **stepWaitGone** — (c) => `انتظر حتى يختفي ${c}`  ·  (c) => `wait for ${c} to go away`
- **stepWaitMoment** — انتظر لحظة  ·  wait a moment

## While a run is going

- **stop** — إيقاف  ·  Stop
- **stopping** — جارٍ الإيقاف...  ·  Stopping...
- **stopRun** — أوقِف  ·  Stop
- **running** — قيد التشغيل...  ·  Running...
- **waitingFor** — (w) => `النافذة ${w} على الشاشة، ننتظر العنصر أن يظهر`  ·  (w) => `the window ${w} is on screen, waiting for the control to appear`

## The offer to keep a skill

- **teachHint** — أرِني مهمة مرة واحدة لتصبح مهارة تشغّلها متى شئت.  ·  Show me a task once and it becomes a skill you can run, hotkey or schedule.
- **teach** — علّم مهارة  ·  Teach a skill
- **teachAnother** — علّم مهارة أخرى  ·  Teach another skill
- **teaching** — يُسجَّل الآن. نفّذ المهمة في النافذة الأخرى، ثم اضغط {key} للإيقاف.  ·  Recording. Do the task in the other window, then press {key} to stop.
- **keptAs** — (name) => `حُفظت باسم "${name}"`  ·  (name) => `Kept as "${name}"`
- **offerTitle** — أتحفظ هذه كمهارة؟  ·  Keep this as a skill?
- **offerWhy** — (times, steps) => `فعلت هذا ${times} مرات. كمهارة تصير ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? steps + " خطوات" : steps + " خطوة"}، وتستطيع أن تتحقّق من نفسها.`  ·  (times, steps) => `You did this ${times} times. As a skill it is ${steps === 1 ? "1 step" : steps + " steps"}, and it can check itself.`
- **offerRefine** — هذا يحدّث مهارة عندك بالفعل.  ·  This updates a skill you already have.
- **offerKeep** — احفظها  ·  Keep it
- **offerNot** — ليس الآن  ·  Not now
- **offerKept** — (name) => `حُفظت «${name}». إنها على الرف.`  ·  (name) => `Kept "${name}". It is on the shelf.`
- **offerDismissed** — لم تُحفظ. ولن يسأل عن هذه مرة أخرى.  ·  Not kept. It will not ask about this one again.

## Keys, schedules and programs

- **taken** — محجوز  ·  taken

## The panel of one skill

- **verdict** — (status, ms) => status === "never" ? "لم تُشغَّل بعد" : `${strings.ar[status]} في ${ms} مللي ثانية`  ·  (status, ms) => status === "never" ? "Not run yet" : `${strings.en[status]} in ${ms} ms`
- **notRun** — "لم تُشغَّل بعد", // The counts are said here in the case the sentence puts them in, not in the case the shelf's badge uses: "ستنفّذ خطوتان" is // what a table of nominatives produces, and it reads wrong to anyone who speaks Arabic.  ·  Not run yet
- **firstRun** — (steps, checks) => `عند تشغيلها ستنفّذ ${steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? `${steps} خطوات` : `${steps} خطوة`}` + // After "من" the noun is genitive, so it is "تحقّق واحد" and not "تحقّقاً واحداً": the case belongs to the sentence, and the // sentence is where it has to be right. ` ثم تتحقّق من ${checks === 1 ? "تحقّق واحد" : checks === 2 ? "تحقّقين" : checks <= 10 ? `${checks} تحقّقات` : `${checks} تحقّقاً`}.`  ·  (steps, checks) => `When you run it, it will do ${steps === 1 ? "1 step" : steps + " steps"} and then check ${checks === 1 ? "1 check" : checks + " checks"}.`

## The shelf and the search

- **find** — ابحث عن مهارة  ·  Find a skill
- **skills** — المهارات  ·  "Skills", // The rule: the language decides. Arabic mode says اسأل and دستور; English mode says Ask and Dastur. Sentences are // built from these two names rather than typed with the other language's spelling, so a new sentence cannot land in // the wrong form.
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
- **modelTestOk** — (name, ms) => `${name} أجاب في ${ms} مللي ثانية، فالعنوان يعمل.`  ·  (name, ms) => `${name} answered in ${ms} ms, so this address works.`
- **modelNoAnswer** — لم يُجب شيء على هذا العنوان، فتأكد أن النموذج يعمل وأن العنوان صحيح.  ·  Nothing answered at that address, so check that the model is running and that the address is right.
- **modelNoName** — أعطِ النموذج اسماً أولاً: العنوان وحده لا يقول أي نموذج تسأل.  ·  Give the model a name first: the address alone does not say which model to ask.
- **modelWhere** — من أين يأتي النموذج: Ollama أو LM Studio على هذا الجهاز. شغّله، ثم انسخ العنوان واسم النموذج الذي يعرضه.  ·  Where one comes from: Ollama or LM Studio, on this PC. Start it, then copy the address and the model name it shows.
- **modelSet** — (name) => `سيستخدم ${name}`  ·  (name) => `Ask will use ${name}`
- **modelUnset** — لا يوجد نموذج بعد  ·  No model yet
- **modelHint** — المهارات تعمل بلا نموذج. أما اسأل فيحتاج نموذجاً: خادم يفهم صيغة OpenAI، على هذا الجهاز أو على عنوان تحدده.  ·  Skills run without a model. Ask needs one: a server that speaks the OpenAI chat shape, on this PC or one you point it at.
- **askPlaceholder** — اكتب كلمة «hello» في الملاحظة ثم احفظها  ·  Put the words hello into the note and save it
- **askEmpty** — اكتب ما تريد إنجازه، واذكر الكلمات بين علامتي تنصيص.  ·  Write what you want done, and name the words in quotes.
- **askGo** — نفّذ  ·  Do it
- **asking** — يُنجَز على الشاشة…  ·  Working it out on the screen…
- **asked** — (status, steps) => `${status} بعد ` + (steps === 1 ? "خطوة واحدة" : steps === 2 ? "خطوتين" : steps <= 10 ? `${steps} خطوات` : `${steps} خطوة`)  ·  (status, steps) => `${status} after ${steps} step(s)`
- **askNeedsWords** — اكتب الكلمات بين علامتي تنصيص، وقل كيف ستعرف أنها نجحت.  ·  Name the words in quotes, and say how you would know it worked.
- **askNeedsWordsWhy** — حينها يكتب التطبيق تلك الكلمات بنفسه ويتحقق من النتيجة، ويُحفظ ما نجح كمهارة تشغّلها متى شئت.  ·  Then the app types those words itself and checks the result, and what worked is kept as a skill you can run again.

## Updating, renaming, removing

- **rename** — أعِد التسمية  ·  Rename
- **removeKey** — أزِل  ·  Remove
- **updateSays** — (v) => `صدر إصدار أحدث من دستور: ${v}`  ·  (v) => `A newer Dastur is out: ${v}`
- **updateGet** — تنزيل  ·  "Download", // Steps and assertions, said in the language the window is in. The engine's own sentences are English and stay // that way in the log and the command line; a card a person reads is not a log.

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
- **never** — "لم تُشغَّل بعد", // Arabic counts in bands: one, two, three-to-ten, then the singular again. The file already did this for // "minutes ago"; the counts that matter most were the ones that did not.  ·  "Not run yet", // "1 steps" is the kind of thing that makes a careful person trust the rest of the window less.
- **historyTitle** — آخر التشغيلات  ·  Last runs
- **learnedTitle** — تعلّمها على هذه الشاشة  ·  Learned on this screen
- **noDecisions** — لا تشغيل بعد، فلم يُقرَّر شيء.  ·  "No run yet, so nothing has been decided.", // The compiler writes this sentence into the skill when a recorded control has nothing Windows can find it by. The // panel looks a note up in this table by the note itself, so the sentence a person reads is the table's.
- **"no-identity"** — لا يعطي هذا العنصر ويندوز أي وصف يُهتدى به، فلا يمكن إيجاده بالاسم: لا سبيل إلى تشغيله إلا في موضعه الذي سُجّل فيه.  ·  "This control tells Windows nothing about itself, so it cannot be found by name: it can only be replayed where it was recorded.", // The same fact as the compiler used to write it into the skill, for a skill recorded before the token existed.
- **"target has no automation id, name or class; replay needs coordinates for this step"** — لا يعطي هذا العنصر ويندوز أي وصف يُهتدى به، فلا يمكن إيجاده بالاسم: لا سبيل إلى تشغيله إلا في موضعه الذي سُجّل فيه.  ·  This control tells Windows nothing about itself, so it cannot be found by name: it can only be replayed where it was recorded.
- **"nothing-recorded"** — لم يُسجَّل شيء. نفّذ المهمة مرة واحدة في النافذة التي تعمل عليها، ثم أوقف التسجيل.  ·  Nothing was recorded. Do the task once in the window you are working in, then stop the lesson.
- **ceiling** — أُنهي التشغيل لأنه توقّف عن الاستجابة: خطوة لم تُكمل عملها. الخطوات أدناه تُبيّن أين توقّف.  ·  The run was ended because it stopped responding: a step never came back. The steps below show where it was.
- **"control-not-visible"** — (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية، ولم يكن على الشاشة ما يشبهه.`  ·  (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms, and nothing on the screen looked like it`
- **"control-not-matched"** — (a) => `${theirs(a.window || t().theWindow)} على الشاشة، فالنافذة هي المطلوبة والعنصر لم يظهر بعد: انتظرته ${num(a.waitMs)} مللي ثانية. أقرب ما وُجد ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}، ولم يبلغ من التشابه إلا ${num(a.nearestScore)} من ${num(a.neededScore)} لازمة.`  ·  (a) => `${theirs(a.window || t().theWindow)} is on screen, so the window is right and the control is not visible yet; it did not appear within ${num(a.waitMs)} ms. The closest thing on the screen was ${at({ whereKind: a.nearestKind, whereName: a.nearestName, whereId: a.nearestId, whereProcess: a.nearestProcess })}, and it only reached ${num(a.nearestScore)} of the ${num(a.neededScore)} it needs`
- **"save-failed"** — لم تُحفظ التسمية. تعذّرت الكتابة في المجلد الذي فيه مكتبتك: قد يكون مفتوحًا في برنامج آخر، أو للقراءة فقط، أو ممتلئًا.  ·  That could not be saved. The folder your library is in could not be written to - it may be open in another program, read-only, or full.
- **theWindow** — النافذة المطلوبة  ·  the window
- **thatControl** — ذلك العنصر  ·  that control
- **nothingThere** — لا شيء  ·  nothing
- **listSeparator** — ،   ·  ", ", // The kinds of control the window can name. Windows calls a control by a type - Document, Edit, Button - and that // word is ours, not the target's: the target gave us its names, and nothing else. A type with no word here is said // as a generic control rather than in English, and the sweep fails when the program can send a type this lacks.
- **controlType** — { document: "مستند", edit: "حقل", button: "زر", window: "نافذة", pane: "لوحة", menu: "قائمة", "menu-item": "عنصر قائمة", list: "قائمة", "list-item": "عنصر قائمة", text: "نص", "check-box": "مربّع اختيار", "combo-box": "قائمة منسدلة", hyperlink: "رابط", tab: "تبويب", "tab-item": "تبويب", tree: "شجرة", "tree-item": "عنصر", slider: "شريط تمرير", image: "صورة", group: "مجموعة", table: "جدول", "data-item": "عنصر بيانات", "tool-bar": "شريط أدوات", "scroll-bar": "شريط تمرير", "split-button": "زر", "title-bar": "شريط العنوان", header: "ترويسة", "header-item": "ترويسة", "progress-bar": "شريط تقدّم", custom: "عنصر", }  ·  { document: "document", edit: "field", button: "button", window: "window", pane: "pane", menu: "menu", "menu-item": "menu item", list: "list", "list-item": "list item", text: "text", "check-box": "check box", "combo-box": "list box", hyperlink: "link", tab: "tab", "tab-item": "tab", tree: "tree", "tree-item": "item", slider: "slider", image: "image", group: "group", table: "table", "data-item": "row", "tool-bar": "toolbar", "scroll-bar": "scroll bar", "split-button": "button", "title-bar": "title bar", header: "header", "header-item": "header", "progress-bar": "progress bar", custom: "control", }
- **controlTypeOther** — عنصر  ·  control
- **"window-not-present"** — (a) => `لم تظهر نافذة ${theirs(a.window || t().theWindow)} خلال ${num(a.waitMs)} مللي ثانية. تأكّد أن البرنامج مفتوح، وأن المهارة تسمّي النافذة التي تستعملها`  ·  (a) => `${theirs(a.window || t().theWindow)} did not appear within ${num(a.waitMs)} ms. Check that the program is open, and that the skill names the window you use`
- **"program-not-running"** — (a) => `البرنامج ${theirs(a.program || a.window)} لا يعمل، فلم تظهر نافذته. افتحه، أو تأكّد أن المهارة تسمّي البرنامج الذي تستعمله`  ·  (a) => `${theirs(a.program || a.window)} is not running, so its window never appeared. Open it, or check that the skill names the program you use`
- **"assertion-value"** — (a) => `تحقّقت المهارة من ${at(a)}، فوجدت ${theirs(a.saw || t().nothingThere)}، وكانت تتوقّع ${theirs(a.wanted)}`  ·  (a) => `the skill checked what ${at(a)} holds, and it is not what the skill says it should be: it holds ${theirs(a.saw || t().nothingThere)}, and the skill expected ${theirs(a.wanted)}`
- **"assertion-present"** — (a) => `بحثت المهارة عن ${at(a)} فلم تجده على الشاشة`  ·  (a) => `the skill looked for ${at(a)} and it is not on the screen`
- **"assertion-text"** — (a) => `في ${at(a)} بحثت المهارة عن ${theirs(a.wanted)} فلم تجده، والذي فيه ${theirs(a.saw || t().nothingThere)}`  ·  (a) => `in ${at(a)} the skill looked for ${theirs(a.wanted)} and did not find it; what is there is ${theirs(a.saw || t().nothingThere)}`
- **"assertion-window"** — (a) => `بحثت المهارة عن نافذة باسم ${theirs(a.wanted)} فلم تكن مفتوحة، والنوافذ على الشاشة ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`  ·  (a) => `the skill looked for a window named ${theirs(a.wanted)}, and it is not open; the windows on the screen are ${theirList(a.sawList) || theirs(a.saw || t().nothingThere)}`
- **"assertion-process"** — (a) => `تحقّقت المهارة من أن ${theirs(a.wanted)} يعمل، فوجدته لا يعمل`  ·  (a) => `the skill checked whether ${theirs(a.wanted)} is running, and it is not`
- **"assertion-file"** — (a) => `تحقّقت المهارة من وجود ${theirs(a.wanted)}، فلم تجده`  ·  (a) => `the skill checked whether ${theirs(a.wanted)} is there, and it is not`
- **goneTitle** — لا يوجد مجلد في هذا العنوان، فلم يفتح دستور مكتبة.  ·  There is no folder at this address, so Dastur did not open a library.
- **goneSub** — لم يُنشأ شيء هناك ولم يُحذف شيء. إن كانت مهاراتك في مجلد آخر، فافتح دستور بلا مجلد لتستخدم المكتبة في ملفك الشخصي، أو شغّله على المجلد الذي فيه مهاراتك.  ·  Nothing was created there and nothing was taken away. If your skills are in another folder, open Dastur without one to use the library in your own profile, or start it with the folder your skills are in.
- **noDecisionsNeeded** — لم تكن هناك حاجة إلى قرار: كل خطوة فعلت ما تقوله المهارة.  ·  Nothing had to be decided: every step did what the skill says.
- **nameLabel** — اسم المهارة  ·  Name this skill
- **noRuns** — لم يُشغَّل شيء بعد.  ·  Nothing has run yet.
- **notKept** — لم تُحفظ  ·  It was not kept
- **changes** — يغيّر شيئًا  ·  changes something
- **retargeted** — (what) => `تم التغيير: ${what}`  ·  (what) => `Changed: ${what}`
- **repaired** — أصلحها المُصلح  ·  repaired by the healer
- **run** — شغّل  ·  Run
- **delete** — احذف  ·  Delete
- **deleteAsk** — (name) => `حذف "${name}"؟ سيُحذف معها اختصارها وموعدها.`  ·  (name) => `Delete "${name}"? Its hotkey and its schedule go with it.`
- **deleteGo** — احذفها  ·  Delete it
- **cancel** — أبقِها  ·  Keep it
- **triggers** — { manual: "يدويًا", app: "من النافذة", hotkey: "باختصار", schedule: "بجدولة" }  ·  { manual: "by hand", app: "from the window", hotkey: "from a key", schedule: "on a schedule" }
- **keyLabel** — الاختصار  ·  Key
- **runsLabel** — متى تعمل  ·  Runs
- **setKey** — اختر اختصارًا  ·  Set a key
- **pressKeys** — اضغط المفاتيح  ·  Press the keys
- **neverOnItsOwn** — عند تشغيلها فقط  ·  Only when you run it
- **dailyAt** — كل يوم  ·  Every day
- **everyMinutes** — كل فترة  ·  Every so often
- **onDays** — في أيام معينة  ·  On certain days
- **dayShort** — (d) => ({ mon: "إث", tue: "ثل", wed: "أر", thu: "خم", fri: "جم", sat: "سب", sun: "أح" })[d] || d  ·  (d) => ({ mon: "Mon", tue: "Tue", wed: "Wed", thu: "Thu", fri: "Fri", sat: "Sat", sun: "Sun" })[d] || d
- **minutes** — دقيقة  ·  minutes
- **save** — احفظ  ·  Save
- **keySet** — (c) => `تعمل بـ ${c}`  ·  (c) => `Runs on ${c}`
- **keyCleared** — لا اختصار لها الآن  ·  No key for it now
- **whenSet** — (w) => `أصبحت تعمل ${w}`  ·  (w) => `Set to run ${w}`
- **whenCleared** — لم تعد تعمل وحدها  ·  No longer runs on its own
- **needsModifier** — أضف Ctrl أو Alt أو Shift  ·  Add Ctrl, Alt or Shift
- **ran** — (status, ms) => `تم التشغيل: ${status} في ${ms} مللي ثانية`  ·  (status, ms) => `ran: ${status} in ${ms} ms`
- **justNow** — الآن  ·  just now
- **minutesAgo** — (n) => (n === 1 ? "منذ دقيقة" : n === 2 ? "منذ دقيقتين" : n <= 10 ? `منذ ${n} دقائق` : `منذ ${n} دقيقة`)  ·  (n) => `${n} minutes ago`
- **today** — اليوم  ·  today
- **yesterday** — "أمس", // Watching. The window is Arabic, so the words are: the switch and the card both.  ·  "yesterday", // Watching for a task a person repeats. The switch says what it is for, because "watch what I do" with no reason // beside it is a switch nobody turns on.
- **watchOff** — يستطيع دستور أن يلاحظ مهمة تكرّرها فيعرض عليك حفظها كمهارة. لا يراقب إلا إذا طلبت، وعلى هذا الجهاز وحده.  ·  Dastur can notice a task you repeat and offer to keep it as a skill. It watches only if you ask, and only on this PC.
- **watchOn** — يراقب الآن. يحفظ الاقتراح على هذا الجهاز ولا شيء غيره، ولا يشغّل شيئاً من تلقاء نفسه.  ·  Watching. It keeps a suggestion on this PC and nothing else, and it never runs anything by itself.
- **watchStart** — راقب ما أكرّره  ·  Watch for repeats
- **watchStop** — أوقِف المراقبة  ·  Stop watching
- **evidenceOff** — يستطيع دستور أن يحفظ صورة لكل خطوة، فتُنظَر الجولة بعدها.  ·  Dastur can keep a picture of every step, so a run can be looked at afterwards.
- **evidenceOn** — يحفظ صورة لكل خطوة. كل جولة تصير أطول قليلاً.  ·  Keeping a picture of every step. Each run takes a little longer.
- **evidenceStart** — احفظ الصور  ·  Keep pictures
- **evidenceStop** — أوقِف حفظ الصور  ·  Stop keeping pictures
- **it** — العنصر  ·  it
- **inProgram** — (p) => ` في ${p}`  ·  (p) => ` in ${p}`, // The found line's numbers, with the words between them: the literals stay left-to-right, the sentence does not.
- **noControlMatched** — لم يجد عنصرًا مطابقًا  ·  "no control matched", // The five rule names in the decision line under a run. The ids are the engine's, and they are the same words. // The rules that can decide a step, in the window's language. A rule the table does not know is said as a rule // rather than printed as its id: a raw token on screen is the fault this whole line of work is about.
- **ruleName** — (id) => ({ geometry: "الموضع", description: "الوصف", window: "النافذة", shape: "الشكل", model: "النموذج" })[id] || t().ruleOther  ·  (id) => ({ geometry: "geometry", description: "description", window: "window", shape: "shape", model: "model" })[id] || t().ruleOther
- **ruleOther** — قاعدة  ·  a rule
