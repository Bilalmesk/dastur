using System.Text.RegularExpressions;
using Dastur.Core.Capture;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;

namespace Dastur.Core.Ask;

public sealed class AskOptions
{
    /// <summary>How many steps before it stops and asks a person to take over.</summary>
    public int MaxSteps { get; set; } = 40;

    /// <summary>
    /// Said whenever the app stops before a step that changes something. The window has no "do it anyway" button, so
    /// the sentence has to say what actually happens next rather than leaving a person looking for one.
    /// </summary>
    public const string NothingChanged =
        "Nothing was changed. Do it yourself once and Dastur will learn it from what you did.";

    /// <summary>
    /// How long an ask may run before it stops itself. Fifteen minutes: the slowest measured ask took 448,156 ms (a
    /// vision model on a loaded runner), and a ceiling close to a real measurement is a ceiling that cuts real runs.
    /// This is not a speed limit - it is there so a window cannot be held by a model that never answers, and a person
    /// can stop it at any moment, which is the faster path.
    /// </summary>
    public int MaxMs { get; set; } = 900_000;

    /// <summary>
    /// Words that mean a control changes or destroys something, used when the model does not say so itself.
    ///
    /// Both of this program's languages, because the list is the safety net and a net with holes in one language is a
    /// net that works only for the people who read the other one. The Arabic words are the ones this window's own
    /// controls use and the ones a Windows dialog uses - "احذف" is the Delete button a person sees - and a model that
    /// reads an Arabic screen and forgets to say "destructive" is the case this exists for.
    /// </summary>
    public List<string> DestructiveWords { get; set; } = new()
    {
        "delete", "remove", "erase", "discard", "format", "uninstall", "empty", "reset",
        "send", "submit", "pay", "buy", "purchase", "transfer", "confirm", "publish", "post",
        "overwrite", "replace", "trash", "shred", "sign", "approve",
        // The same words in Arabic: this window's own buttons and the ones Windows puts in a dialog.
        "احذف", "حذف", "أزل", "إزالة", "امسح", "مسح", "تجاهل", "إفراغ", "أفرغ",
        "إعادة تعيين", "أرسل", "إرسال", "ادفع", "اشتر", "شراء", "تحويل", "تأكيد", "أكّد",
        "نشر", "انشر", "استبدال", "استبدل", "إتلاف", "أتلف", "توقيع", "وقّع", "موافقة", "وافق",
        "تهيئة", "إلغاء التثبيت",
    };

    /// <summary>
    /// Presses whose effect is the run's own business: a dialog answered, a file saved where the person said, a page
    /// turned. A press on a button or a menu command that is neither one of these nor a destructive word stops the run
    /// and asks, because the app cannot predict what it does - and the words net cannot catch "Tidy up" or "Sync" by
    /// adding them to a list, since they are honest descriptions of what the control is for.
    ///
    /// Only in the Ask view. A kept skill on replay was watched and approved once by the person who kept it.
    /// </summary>
    public List<string> SafeWords { get; set; } = new()
    {
        "ok", "okay", "yes", "no", "cancel", "close", "save", "open", "next", "back", "finish", "done",
        "apply", "continue", "add", "retry", "help", "search", "find", "more", "details", "settings",
        "حفظ", "موافق", "نعم", "لا", "إلغاء", "إغلاق", "فتح", "التالي", "السابق", "إنهاء", "تم",
        "تطبيق", "متابعة", "إضافة", "بحث", "المزيد", "تفاصيل", "إعدادات",
    };
}

/// <summary>
/// Ask mode: the person says what they want in words, the model looks at the screen and proposes one action at a
/// time, and every action is resolved against the real screen before it is taken. Three rules carry the safety:
/// one action per turn, never a destructive one without the person, and stop and say so when it no longer knows
/// where it is rather than trying something and reporting success.
/// </summary>
public sealed class AskSession
{
    private readonly IElementResolver _resolver;
    private readonly IDesktop _desktop;
    private readonly AskOptions _options;
    private readonly Func<WindowInfo?> _foreground;
    private readonly Func<string, byte[]?> _screenshot;
    private readonly Func<IReadOnlyList<ElementTarget>>? _controls;
    private readonly Func<WindowInfo, IReadOnlyList<ElementTarget>>? _controlsOf;

    /// <summary>Controls the person has already said yes to in this run, so a loop does not ask about the same one twice.</summary>
    private readonly HashSet<string> _approvedThisRun = new(StringComparer.Ordinal);

    /// <summary>The window the run started on. Every screen it judges is that window's, not whatever is in front.</summary>
    private WindowInfo? _workingWindow;

    /// <summary>The screen the run is looking at: the working program's window when that is known, else the front one.</summary>
    private IReadOnlyList<ElementTarget> Screen()
    {
        if (_controlsOf is not null)
        {
            // The program the run is actually working on: the one the last action named. The window in front is not
            // it - the person pressed Do it from this app's own window, and the app then gets out of the way - and the
            // program is the thing that stays true for the whole run.
            var working = _steps.LastOrDefault(st => !string.IsNullOrWhiteSpace(st.Action.Target?.Process));
            var process = working?.Action.Target?.Process ?? _workingWindow?.Process ?? "";
            if (!string.IsNullOrWhiteSpace(process))
            {
                var window = new WindowInfo
                {
                    Process = process,
                    // The title only helps when it belongs to the same program; a title from another program would
                    // point at nothing.
                    Title = string.Equals(process, _workingWindow?.Process, StringComparison.OrdinalIgnoreCase)
                        ? _workingWindow?.Title ?? ""
                        : "",
                };
                var list = _controlsOf(window);
                if (list.Count > 0) return list;
            }
        }
        return _controls?.Invoke() ?? Array.Empty<ElementTarget>();
    }
    private readonly Recording _recording;

    /// <summary>What the ask said success would look like, once it has been read out of the person's words.</summary>
    private GoalEvidence? _evidence;

    /// <summary>The screen before the run touched anything, so only what this run changed counts as evidence.</summary>
    private ScreenBefore? _before;

    /// <summary>
    /// What the machine said about the last thing that went wrong, kept for the record while the person gets a
    /// sentence instead: "more than one control matches Button "Save" #save .WindowsForms10..." is a diagnosis, not a
    /// message.
    /// </summary>
    private string? _machineDetail;

    /// <summary>The step where the words the person quoted first appeared, or -1.</summary>
    private int _contentAt = -1;

    /// <summary>The last step that pressed or typed something, which is the only way anything gets saved.</summary>
    private int _lastActionAt = -1;

    /// <summary>Whether the app has already typed the person's words itself in this run. Once is enough.</summary>
    private bool _rescued;
    private string _rescueWhy = "";

    private readonly List<AskStep> _steps = new();
    private readonly List<string> _disagreements = new();
    private readonly List<string> _provenance = new();
    private readonly Dictionary<AskStep, List<RecordedEvent>> _eventsOfStep = new();

    public AskSession(
        IElementResolver resolver,
        IDesktop desktop,
        AskOptions? options = null,
        Func<WindowInfo?>? foreground = null,
        Func<string, byte[]?>? screenshot = null,
        Func<IReadOnlyList<ElementTarget>>? controls = null,
        // The controls of the window the ask is working on. A person is asking about one program and one window in it;
        // which window happens to be in front is the machine's business, not the run's.
        Func<WindowInfo, IReadOnlyList<ElementTarget>>? controlsOf = null,
        // The window the person was looking at when they asked. The app gets out of the way to let the model work, so
        // by the time the run starts the window in front can be the app's own; this is the window that matters.
        WindowInfo? workingWindow = null)
    {
        _resolver = resolver;
        _desktop = desktop;
        _options = options ?? new AskOptions();
        _foreground = foreground ?? (() => null);
        _screenshot = screenshot ?? (_ => null);
        _controls = controls;
        _controlsOf = controlsOf;
        _workingWindow = workingWindow;
        _recording = new Recording
        {
            Machine = desktop.MachineName,
            Windows = desktop.WindowsVersion,
            StartedAt = DateTimeOffset.UtcNow,
        };
    }

    public IReadOnlyList<AskStep> Steps => _steps;

    /// <summary>Runs until it finishes, loses its place, or stops on a step that needs the person.</summary>
    public AskResult Run(string goal, Func<AskContext, AskAction> next, Func<AskContext, FinishAnswer>? isDone = null,
        Func<bool>? shouldStop = null, Func<long>? elapsedMs = null)
    {
        _evidence = GoalEvidence.From(goal);
        _workingWindow ??= _foreground();
        var atStart = Screen();
        _before = _evidence.Of == GoalEvidence.Kind.ScreenText && atStart.Count > 0
            ? ScreenBefore.Of(atStart)
            : null;
        var done = new List<string>();
        var lastSignature = "";
        var repeats = 0;

        for (var i = 0; i < _options.MaxSteps; i++)
        {
            // Checked before each step rather than during one: a model call cannot be interrupted safely mid-answer,
            // but the window has to come back as soon as the answer it is waiting for arrives, not at the end.
            if (shouldStop?.Invoke() == true)
                return Finish(AskStatus.Stopped, "you stopped it, so nothing more was done");
            if (elapsedMs is not null && elapsedMs() > _options.MaxMs)
                return Finish(AskStatus.Stopped,
                    $"it had not finished after {_options.MaxMs / 60_000} minutes, so it stopped");

            var context = new AskContext
            {
                Goal = goal,
                Screenshot = _screenshot(goal),
                AlreadyDone = done,
                AppSees = AppSeesNow(), Quoted = _evidence is { Of: GoalEvidence.Kind.ScreenText } ? _evidence.Content.ToList() : new List<string>(),
                Step = i,
                FinishRequirement = _evidence?.Requirement ?? "",
            };

            AskAction action;
            try
            {
                action = next(context);
            }
            catch (Exception ex)
            {
                // Its own code, because this is not a step of the run going wrong: nothing was tried at all, and the
                // window used to say "a step of the run went wrong" about a run that never had a step. A person reading
                // that goes looking at their task; the thing to look at is the model.
                //
                // And which way it failed matters: a model that named a control that is not on the list it was given, or
                // named none, DID answer - that is the answer being unusable, not the model being absent. The transport
                // failing is the model being absent. Everything else is an answer that could not be read as an action.
                // By type, not by the words of the message: an answer the app cannot use carries its own code, and
                // anything else that reaches here is the model not being reachable, or a reply that could not be read.
                var code = ex is AskProtocol.AskAnswerUnusableException unusable
                    ? unusable.Code
                    : ex is System.Net.Http.HttpRequestException or TaskCanceledException or OperationCanceledException
                        ? "ask-model-silent"
                        : "ask-model-unreadable";
                return Finish(AskStatus.Failed, "the model could not be asked: " + AskTrouble.Explain(ex),
                    detail: ex.ToString(), code: code);
            }

            if (action.Kind == AskActionKind.Done)
                return Finish(AskStatus.Done, action.Why, recording: true);

            if (action.Kind == AskActionKind.Lost)
                return Finish(AskStatus.Lost, string.IsNullOrWhiteSpace(action.Why)
                    ? "I lost track of where I am on this screen, so I stopped."
                    : "I lost track: " + action.Why);

            if (IsDestructive(action))
            {
                var pending = new AskStep { Index = _steps.Count, Action = action, Executed = false, Detail = "waiting for you" };
                _steps.Add(pending);
                var result = Finish(AskStatus.NeedsApproval, Describe(action) + " - this changes something, so Dastur stopped before doing it. " + AskOptions.NothingChanged);
                result.Pending = pending;
                return result;
            }

            if (IsUnreadable(action))
            {
                var unknown = new AskStep { Index = _steps.Count, Action = action, Executed = false, Detail = "waiting for you" };
                _steps.Add(unknown);
                var result = Finish(AskStatus.NeedsApproval,
                    Describe(action) + " - nothing is written on this control, so I cannot tell what pressing it does. " +
                    AskOptions.NothingChanged, code: "ask-unknowncontrol");
                result.Pending = unknown;
                return result;
            }

            if (IsUnpredictableCommit(action))
            {
                var unsure = new AskStep { Index = _steps.Count, Action = action, Executed = false, Detail = "waiting for you" };
                _steps.Add(unsure);
                var result = Finish(AskStatus.NeedsApproval,
                    Describe(action) + " - the app cannot predict what pressing this does, so it stopped before doing it. " +
                    AskOptions.NothingChanged, code: "ask-unpredictedeffect");
                result.Pending = unsure;
                return result;
            }

            var eventsBefore = _recording.Events.Count;
            var stepClock = System.Diagnostics.Stopwatch.StartNew();
            var (ok, detail) = Execute(action);
            stepClock.Stop();
            var step = new AskStep
            {
                Index = _steps.Count, Action = action, Executed = ok, Detail = detail,
                Ms = (int)stepClock.ElapsedMilliseconds,
                // What it actually resolved, and whether what it typed was a secret. Read from the session's own record
                // of the last attempt rather than worked out again here: a second resolution could answer differently.
                Found = _lastResolved,
                UsedSecret = _lastUsedSecret,
                UsedChars = _lastUsedChars,
            };
            _lastResolved = null;
            _lastUsedSecret = false;
            _lastUsedChars = 0;
            _steps.Add(step);
            _eventsOfStep[step] = _recording.Events.Skip(eventsBefore).ToList();
            if (!ok)
            {
                // The answer could not be used, and the app can say which way: it named a control that is not on this
                // screen, it named one that could be two, or it named none at all. Those are facts about the screen and
                // the answer, not a diagnosis of the model - and they are not "a step of the run went wrong", which
                // reads as the app having done something that failed.
                var code = detail.StartsWith("I could not find", StringComparison.Ordinal) ? "ask-model-nocontrol"
                    : detail.StartsWith("more than one control", StringComparison.Ordinal) ? "ask-model-ambiguous"
                    : detail.Contains("named no control", StringComparison.Ordinal) ? "ask-model-nocontrol"
                    : "";
                return string.IsNullOrEmpty(code) ? Finish(AskStatus.Lost, detail) : Finish(AskStatus.Lost, detail, code: code);
            }

            // A model that does the same thing again and again is not making progress, and letting it spend the whole
            // step budget is how a loop looks like work. Three of the same action, and it stops and says so.
            var signature = Signature(action);
            repeats = signature == lastSignature ? repeats + 1 : 0;
            lastSignature = signature;
            if (repeats >= 2)
            {
                // One last chance for the app to do the part it knows how to do, before the run is called stuck: the
                // words the ask quoted are the app's to type, and a model pressing Save without them is exactly the
                // case that exists for.
                var rescueClock = System.Diagnostics.Stopwatch.StartNew();
                var lastChance = RescueQuotedContent(i);
                rescueClock.Stop();
                if (lastChance is not null)
                {
                    var typing = new AskStep
                    {
                        Ms = (int)rescueClock.ElapsedMilliseconds,
                        Index = _steps.Count,
                        Action = new AskAction
                        {
                            Kind = AskActionKind.SetText, Text = lastChance.Text, Target = lastChance.Field,
                            Why = lastChance.Why,
                        },
                        Executed = true,
                        Detail = lastChance.Why,
                        // Where it actually went: the rescue resolved a control on this screen, and a step that does
                        // not say which one is a step a person cannot check.
                        Found = _lastResolved,
                    };
                    _lastResolved = null;
                    _steps.Add(typing);
                    _contentAt = i;
                    _lastActionAt = i;
                    done.Add(lastChance.Why);
                    lastSignature = "";
                    repeats = 0;
                    continue;
                }

                // Before the run is called stuck, the app looks once at what it can see for itself. A model that repeats
                // a step after the thing has already happened is a run that took too long, not a task that did not
                // happen, and only the app's own check can tell those apart.
                var metAnyway = EvidenceVerdict(i);
                if (metAnyway is not null)
                    return Finish(AskStatus.Done,
                        $"the model repeated the same step, but the goal was already met before it did: {metAnyway}",
                        recording: true);

                return Finish(AskStatus.Stuck,
                    $"the same step was taken three times without anything changing: {Describe(action)}. " +
                    "The screen is not moving towards the goal, so I stopped." +
                    (string.IsNullOrEmpty(_rescueWhy) ? "" : $" I could not do the part I know how to do: {_rescueWhy}."));
            }

            if (action.Kind is AskActionKind.Click or AskActionKind.Keys) _lastActionAt = i;

            done.Add(Describe(action));

            // The app checks the ask's own evidence before anything else. The person said what success would look
            // like on this screen, so the app can look for it without asking a model that has never been able to
            // answer the question at 3b or 8b. A check that passes ends the run; the model is not a veto over it.
            var verdict = EvidenceVerdict(i);
            if (verdict is not null) return Finish(AskStatus.Done, verdict, recording: true);

            // The person's own words are known and the model has had two steps not putting them anywhere. The app
            // types them into the one field there is, says that it did, and lets the run carry on: a model that cannot
            // plan two steps can still finish a task whose words the app already knows.
            var rescueClock2 = System.Diagnostics.Stopwatch.StartNew();
            var rescue = RescueQuotedContent(i);
            rescueClock2.Stop();
            if (rescue is not null)
            {
                var typing = new AskStep
                {
                    // The time it took, like every other step: a row with no time beside it reads as a row that did
                    // nothing.
                    Ms = (int)rescueClock2.ElapsedMilliseconds,
                    Index = _steps.Count,
                    Action = new AskAction
                    {
                        Kind = AskActionKind.SetText, Text = rescue.Text, Target = rescue.Field, Why = rescue.Why,
                    },
                    Executed = true,
                    Detail = rescue.Why,
                    Found = _lastResolved,
                };
                _lastResolved = null;
                _steps.Add(typing);
                _eventsOfStep[typing] = _recording.Events.TakeLast(1).ToList();
                // The words arrived at this step, so a save after this one is the first save that can count.
                _contentAt = i;
                _lastActionAt = i;
                done.Add(rescue.Why);
                lastSignature = "";
                repeats = 0;
                continue;
            }

            // Asking for the next action and asking whether the task is finished are different questions. A model
            // that is only asked the first one keeps choosing actions, so the second one is asked explicitly.
            if (isDone is not null)
            {
                var context2 = new AskContext
                {
                    Goal = goal, AlreadyDone = done, AppSees = AppSeesNow(), Quoted = _evidence is { Of: GoalEvidence.Kind.ScreenText } ? _evidence.Content.ToList() : new List<string>(), Step = i, Screenshot = _screenshot(goal),
                    FinishRequirement = _evidence?.Requirement ?? "",
                };
                var answer = new FinishAnswer { Said = "the question was not answered" };
                try { answer = isDone(context2); }
                catch (Exception ex) { answer = new FinishAnswer { Said = "the question failed: " + AskTrouble.Explain(ex) }; }

                _steps[^1].FinishSaid = answer.Said;
                if (answer.Done)
                {
                    // When the ask says how to tell it worked, only the app's check may end the run. A model that
                    // says "done" after typing, without saving, is exactly the false success this app exists to
                    // remove - measured, not imagined: the vision model did that on the runner and the run was kept.
                    // A yes counts on its own only when the ask named nothing the app could check, and only when the
                    // model was looking at the screen.
                    if (answer.SawTheScreen && !_evidence.Named)
                        return Finish(AskStatus.Done,
                            $"the model looked at the screen and said the task is finished: \"{answer.Said}\"",
                            recording: true);

                    var disagreement = _evidence.Named
                        ? $"after step {i + 1} the model said the task was finished (\"{answer.Said}\"), but the ask says " +
                          "how to tell and the app's own check had not confirmed it, so the run went on"
                        : $"after step {i + 1} the model said the task was finished (\"{answer.Said}\") without being " +
                          "shown the screen, and the app's own check did not confirm it, so the run went on";
                    _steps[^1].Disagreement = disagreement;
                    _disagreements.Add(disagreement);
                }
                else if (_evidence is { Named: false })
                {
                    var disagreement =
                        $"after step {i + 1} the model said it was not finished (\"{answer.Said}\") and the ask named no " +
                        "evidence the app could check, so nothing could end this run";
                    _steps[^1].Disagreement = disagreement;
                    _disagreements.Add(disagreement);
                }
            }
        }

        return StopWithoutFinishing(AskStatus.GaveUp, $"stopped after {_options.MaxSteps} steps without finishing");
    }

    /// <summary>Takes the step that was waiting for the person, then carries on.</summary>
    public AskResult Approve(AskResult stopped, Func<AskContext, AskAction> next, string goal,
        Func<AskContext, FinishAnswer>? isDone = null)
    {
        _evidence ??= GoalEvidence.From(goal);
        return ApproveStep(stopped, next, goal, isDone);
    }

    private AskResult ApproveStep(AskResult stopped, Func<AskContext, AskAction> next, string goal,
        Func<AskContext, FinishAnswer>? isDone)
    {
        if (stopped.Status != AskStatus.NeedsApproval || stopped.Pending is null)
            throw new InvalidOperationException("nothing is waiting for approval");

        // The person has said yes to this one. Remembering it means a loop cannot ask the same question five times, and
        // it is scoped to this run: a kept skill is not asked about again at all, and a new ask starts with nothing
        // approved.
        _approvedThisRun.Add(Signature(stopped.Pending.Action));

        var pending = stopped.Pending;
        var (ok, detail) = Execute(pending.Action, destructive: true);
        pending.Executed = ok;
        pending.Detail = detail;
        if (!ok)
            return Finish(AskStatus.Lost, detail);

        var done = _steps.Where(s => s.Executed).Select(s => Describe(s.Action)).ToList();
        for (var i = pending.Index + 1; i < _options.MaxSteps; i++)
        {
            var action = next(new AskContext { Goal = goal, Screenshot = _screenshot(goal), AlreadyDone = done, Step = i });

            if (action.Kind == AskActionKind.Done) return Finish(AskStatus.Done, action.Why, recording: true);
            if (action.Kind == AskActionKind.Lost)
                return Finish(AskStatus.Lost, string.IsNullOrWhiteSpace(action.Why)
                    ? "I lost track of where I am on this screen, so I stopped."
                    : "I lost track: " + action.Why);

            if (IsDestructive(action))
            {
                var again = new AskStep { Index = _steps.Count, Action = action, Executed = false, Detail = "waiting for you" };
                _steps.Add(again);
                var result = Finish(AskStatus.NeedsApproval, Describe(action) + " - this changes something, so Dastur stopped before doing it. " + AskOptions.NothingChanged);
                result.Pending = again;
                return result;
            }

            if (IsUnreadable(action))
            {
                var unknown2 = new AskStep { Index = _steps.Count, Action = action, Executed = false, Detail = "waiting for you" };
                _steps.Add(unknown2);
                var result = Finish(AskStatus.NeedsApproval,
                    Describe(action) + " - nothing is written on this control, so I cannot tell what pressing it does. " +
                    AskOptions.NothingChanged, code: "ask-unknowncontrol");
                result.Pending = unknown2;
                return result;
            }

            if (IsUnpredictableCommit(action))
            {
                var unsure2 = new AskStep { Index = _steps.Count, Action = action, Executed = false, Detail = "waiting for you" };
                _steps.Add(unsure2);
                var result = Finish(AskStatus.NeedsApproval,
                    Describe(action) + " - the app cannot predict what pressing this does, so it stopped before doing it. " +
                    AskOptions.NothingChanged, code: "ask-unpredictedeffect");
                result.Pending = unsure2;
                return result;
            }

            var eventsBefore2 = _recording.Events.Count;
            var (ok2, detail2) = Execute(action);
            var step2 = new AskStep { Index = _steps.Count, Action = action, Executed = ok2, Detail = detail2 };
            _steps.Add(step2);
            _eventsOfStep[step2] = _recording.Events.Skip(eventsBefore2).ToList();
            if (!ok2) return Finish(AskStatus.Lost, detail2);
            if (action.Kind is AskActionKind.Click or AskActionKind.Keys) _lastActionAt = i;
            done.Add(Describe(action));

            // Asking for the next action and asking whether the task is finished are different questions. A model
            // that is only asked the first one keeps choosing actions, so the second one is asked explicitly.
            var verdict2 = EvidenceVerdict(i);
            if (verdict2 is not null) return Finish(AskStatus.Done, verdict2, recording: true);

            if (isDone is not null)
            {
                var context2 = new AskContext
                {
                    Goal = goal, AlreadyDone = done, AppSees = AppSeesNow(), Quoted = _evidence is { Of: GoalEvidence.Kind.ScreenText } ? _evidence.Content.ToList() : new List<string>(), Step = i, Screenshot = _screenshot(goal),
                    FinishRequirement = _evidence?.Requirement ?? "",
                };
                var answer = new FinishAnswer { Said = "the question was not answered" };
                try { answer = isDone(context2); }
                catch (Exception ex) { answer = new FinishAnswer { Said = "the question failed: " + AskTrouble.Explain(ex) }; }

                _steps[^1].FinishSaid = answer.Said;
                if (answer.Done && answer.SawTheScreen && !_evidence.Named)
                    return Finish(AskStatus.Done,
                        $"the model looked at the screen and said the task is finished: \"{answer.Said}\"",
                        recording: true);

                if (answer.Done)
                {
                    var disagreement = _evidence.Named
                        ? $"after step {i + 1} the model said the task was finished (\"{answer.Said}\"), but the ask says " +
                          "how to tell and the app's own check had not confirmed it, so the run went on"
                        : $"after step {i + 1} the model said the task was finished (\"{answer.Said}\") without being " +
                          "shown the screen, and the app's own check did not confirm it, so the run went on";
                    _steps[^1].Disagreement = disagreement;
                    _disagreements.Add(disagreement);
                }
            }
        }

        return StopWithoutFinishing(AskStatus.GaveUp, $"stopped after {_options.MaxSteps} steps without finishing");
    }

    /// <summary>The work that was actually done, ready for the compiler.</summary>
    public Recording Recording => _recording;

    /// <summary>
    /// The app's own check after a step: the sentence to finish with, or null when the run may not finish yet.
    ///
    /// A file the ask named is checked on disk. Otherwise the screen is checked for the words the ask said would mean
    /// it worked, and for the words it put in quotes - and the quoted words have to have arrived *before* the last
    /// thing that pressed or typed, or nothing has saved them. The vision model found that one on the runner: it
    /// pressed Save on an empty field, then typed, and the status line from the first save was still there to be
    /// mistaken for proof of the second.
    /// </summary>
    private string? EvidenceVerdict(int step)
    {
        if (_evidence is null) return null;

        if (_evidence.Of == GoalEvidence.Kind.File)
        {
            if (_evidence.HoldsOnDisk(out var there))
            {
                _steps[^1].EvidenceSaid = there;
                return $"the ask named a file and it is there: {there}";
            }

            _steps[^1].EvidenceSaid = $"the file {_evidence.Path} is not there yet";
            return null;
        }

        if (_evidence.Of != GoalEvidence.Kind.ScreenText) return null;

        if (_steps.Count > 0) _steps[^1].WindowAtCheck = _foreground()?.Title ?? "";
        var controls = Screen();
        if (_steps.Count > 0) _steps[^1].ScreenSeen = Describe(controls);
        // Only an ask that quoted words has anything that has to arrive before the save.
        if (_contentAt < 0 && _evidence.Content.Count > 0 && _evidence.ContentOnScreen(controls, out _))
            _contentAt = step;

        if (!_evidence.Holds(controls, _before, out var matched))
        {
            // The words went in and are gone again, and a control now says what the person said to look for: a save
            // that worked clears the field it saved. This is the runner's run - typed, saved, field cleared, status
            // line saying "Saved" - which the app used to call stuck.
            if (_contentAt >= 0 && _lastActionAt > _contentAt && _steps.Count > 0 &&
                _evidence.HoldsAfterTheWordsLeft(controls, _before, out var left))
            {
                _steps[^1].EvidenceSaid = left;
                return $"the words went into the field at step {_contentAt + 1}, and after the save {left}, which is " +
                       "what the ask said to look for";
            }

            // When the check fails for a reason of its own - the words the person quoted are not on the screen -
            // that reason is what a person needs to read, not a list of words that were not found.
            _steps[^1].EvidenceSaid = string.IsNullOrEmpty(matched)
                ? "not on screen yet: " + string.Join(", ", _evidence.Words)
                : matched;

            // A step that pressed or typed while the words were still missing did not advance the run: it is refused,
            // and it will not be compiled into the skill. The skill keeps the note of how many and why.
            var last = _steps[^1];
            if (last.Action.Kind is AskActionKind.Click or AskActionKind.Keys && last.Refused is null)
                last.Refused = $"{Describe(last.Action)} while the words the ask quoted were not on screen yet";

            return null;
        }

        // Only an ask that expects something pressed after the words has to wait for that press. A task that is only
        // "put the words into the note" is finished when the note holds them, and waiting for a save nobody asked for is
        // how a run that had already succeeded was called stuck.
        if (_evidence.NeedsAPress && _contentAt >= 0 && _lastActionAt <= _contentAt)
        {
            _steps[^1].EvidenceSaid =
                "the screen shows what it asked for, but the words went in after the last save, so nothing has saved them yet";
            return null;
        }

        _steps[^1].EvidenceSaid = matched;
        return $"the screen shows what the ask said would mean it worked: {matched}";
    }

    /// <summary>
    /// What the app can see for itself, in the words the model needs: the person's own quoted content, on the screen
    /// now. Empty when the ask quoted nothing or the words are not there yet, so the model is never told something the
    /// app has not looked at.
    /// </summary>
    private string AppSeesNow()
    {
        if (_evidence is null || _evidence.Of != GoalEvidence.Kind.ScreenText) return "";
        if (_evidence.Content.Count == 0) return "";
        if (!_evidence.ContentOnScreen(Screen(), out _)) return "";
        return "The app can see the words the person quoted on the screen now: " +
               string.Join(", ", _evidence.Content.Select(c => "\"" + c + "\"")) + ".";
    }

    private sealed record Rescue(ElementTarget Field, string Text, string Why);

    /// <summary>
    /// The app typing the words the person quoted, when the model has spent three steps not doing it and the window
    /// has exactly one field to put them in. It is the person's own content and there is nothing to decide, which is
    /// exactly the kind of step that should not depend on a model. Never silent: the step, its reason and the field
    /// are recorded, and the model is told on its next turn that the words are in.
    /// </summary>
    /// <summary>
    /// Whether a control is a scrollbar rather than something a person types into. Windows' own scrollbars are typed
    /// "ScrollBar" and named "Vertical" and "Horizontal"; a window that reports one of them as an Edit control is the
    /// case this exists for, because typing into it fails in a way that looks like it worked.
    /// </summary>
    private static bool LooksLikeAScrollbar(ElementTarget c) =>
        string.Equals(c.ControlType, "ScrollBar", StringComparison.OrdinalIgnoreCase)
        || string.Equals(c.Name, "Vertical", StringComparison.OrdinalIgnoreCase)
        || string.Equals(c.Name, "Horizontal", StringComparison.OrdinalIgnoreCase);

    private Rescue? RescueQuotedContent(int step)
    {
        // Why the app did not type the words itself is kept even when it decides not to: a run that stops as stuck has
        // to be able to say what the app knew and what it tried, or "stuck" is the whole answer.
        _rescueWhy = "";
        if (_rescued) { _rescueWhy = "the app had already typed them once"; return null; }
        if (_evidence is not { Of: GoalEvidence.Kind.ScreenText } || _evidence.Content.Count == 0)
        {
            _rescueWhy = _evidence?.Why ?? "the ask did not quote the words to put in";
            return null;
        }

        if (Screen().Count == 0) { _rescueWhy = "the app could not read the controls on this screen"; return null; }

        // Two steps first: the model gets its own chance to type the words before the app does it for it.
        if (_steps.Count(st => st.Executed) < 2) return null;

        var controls = Screen();
        if (_steps.Count > 0) _steps[^1].ScreenSeen = Describe(controls);
        if (_evidence.ContentOnScreen(controls, out _))
        {
            _rescueWhy = "the words the ask quoted are already on the screen";
            return null;
        }

        var fields = controls
            .Where(c => string.Equals(c.ControlType, "Edit", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(c.ControlType, "Document", StringComparison.OrdinalIgnoreCase))
            // A scrollbar is not a field, whatever the control type says. A window's own scrollbar is named
            // "Vertical", and a rescue that types into it is worse than no rescue at all: it looks like it worked,
            // the words are nowhere, and the run carries on as though they were on the screen.
            .Where(c => !LooksLikeAScrollbar(c))
            .ToList();

        // One field, or none. Two real fields is a decision, and a decision is the person's, not the app's - that is
        // what the scrollbar filter above leaves in place, and what the engine's own test holds it to.
        if (fields.Count != 1)
        {
            _rescueWhy = fields.Count == 0
                ? "there is no field on this screen to type the words into"
                : $"there are {fields.Count} fields on this screen, and which one is the person's decision";
            return null;
        }

        var field = fields[0];
        var match = ElementMatcher.Choose(field, _resolver.Find(field));
        if (match.Element is null || match.Status != MatchStatus.Unique)
        {
            _rescueWhy = $"{AskText.Control(field)} is on the screen but the app could not pick it out";
            return null;
        }

        var text = string.Join(" ", _evidence.Content);
        if (!_resolver.SetValue(match.Element, text, out var why))
        {
            _rescueWhy = $"typing into {AskText.Control(field)} did not work: {why}";
            return null;
        }

        _recording.Events.Add(new RecordedEvent
        {
            TsMs = Now(), Kind = EventKind.KeyText, Element = field, Text = text, Window = _foreground(),
        });

        _rescued = true;
        _lastResolved = match.Element.Target;

        return new Rescue(field, text,
            $"the model kept pressing the same thing and {AskText.Control(field)} was still empty, so the app typed the " +
            $"words the ask quoted (\"{text}\") into it");
    }

    private bool IsDestructive(AskAction action)
    {
        if (action.Destructive) return true;
        if (action.Kind is not (AskActionKind.Click or AskActionKind.Keys)) return false;
        // Everything the control says about itself, not only its name: an icon-only button has no name and still has an
        // automation id or a tooltip, and reading one of those is the difference between a net and a decoration.
        var said = string.Join(" ", new[]
        {
            action.Target?.Name, action.Target?.AutomationId, action.Target?.HelpText, action.Target?.ClassName,
        }.Where(v => !string.IsNullOrWhiteSpace(v)));
        return _options.DestructiveWords.Any(w => said.Contains(w, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Whether a word appears in a control's words as a word, not as part of a longer one.</summary>
    private static bool HasWord(string said, string word)
    {
        if (string.IsNullOrWhiteSpace(said) || string.IsNullOrWhiteSpace(word)) return false;
        if (word.Any(c => c > 127))
            return said.Contains(word, StringComparison.OrdinalIgnoreCase);
        return Regex.IsMatch(said, @"(?<![a-z0-9])" + Regex.Escape(word) + @"(?![a-z0-9])",
            RegexOptions.IgnoreCase);
    }

    /// <summary>
    /// A press the app cannot predict: a button or a menu command whose words are neither a destructive word nor a word
    /// the app knows the effect of. The person is in front of the screen while a model chooses steps, so this asks
    /// rather than guessing - and once they have said yes to that control, the rest of the run does not ask again.
    /// </summary>
    private bool IsUnpredictableCommit(AskAction action)
    {
        if (action.Kind != AskActionKind.Click || action.Target is null) return false;
        var type = action.Target.ControlType ?? "";
        var commits = type.Equals("Button", StringComparison.OrdinalIgnoreCase) ||
                      type.Equals("MenuItem", StringComparison.OrdinalIgnoreCase) ||
                      type.Equals("SplitButton", StringComparison.OrdinalIgnoreCase);
        if (!commits) return false;
        if (_approvedThisRun.Contains(Signature(action))) return false;

        var said = string.Join(" ", new[]
        {
            action.Target.Name, action.Target.AutomationId, action.Target.HelpText,
        }.Where(v => !string.IsNullOrWhiteSpace(v)));
        if (_options.DestructiveWords.Any(w => HasWord(said, w))) return false;
        return !_options.SafeWords.Any(w => HasWord(said, w));
    }

    /// <summary>
    /// Whether a click would be a guess. A control with no name, no automation id and nothing Windows says about it is
    /// a control the app cannot read, and an icon-only Delete is exactly that shape: the words net has nothing to
    /// match, so the app would press it and call the result an accident. It stops and asks instead.
    /// </summary>
    private static bool IsUnreadable(AskAction action) =>
        action.Kind == AskActionKind.Click && action.Target is not null &&
        string.IsNullOrWhiteSpace(action.Target.Name) &&
        string.IsNullOrWhiteSpace(action.Target.AutomationId) &&
        string.IsNullOrWhiteSpace(action.Target.HelpText);

    private static string Trim(string text, int max) =>
        text.Length > max ? text[..max] + "..." : text;

    private (bool Ok, string Detail) Execute(AskAction action, bool destructive = false)
    {
        var window = _foreground();
        switch (action.Kind)
        {
            case AskActionKind.Launch:
            {
                var process = action.Process ?? action.Text;
                if (string.IsNullOrWhiteSpace(process)) return (false, "the model asked to launch nothing");
                _desktop.Launch(process!);
                _recording.Events.Add(new RecordedEvent
                {
                    TsMs = Now(),
                    Kind = EventKind.Launch,
                    Process = process,
                    Window = _foreground(),
                });
                return (true, "launched " + process);
            }

            case AskActionKind.Click:
            case AskActionKind.SetText:
            case AskActionKind.Keys:
            {
                if (action.Target is null)
                {
                    _machineDetail = "the model named no control to act on";
                    return (false, "the model named no control to act on");
                }
                var match = ElementMatcher.Choose(action.Target, _resolver.Find(action.Target));
                if (match.Status == MatchStatus.None || match.Element is null)
                {
                    _machineDetail = $"could not find {action.Target.Describe()}: {match.Detail}";
                    return (false, $"I could not find {AskText.Control(action.Target)} on this screen, so I stopped.");
                }

                if (match.Status == MatchStatus.Ambiguous)
                {
                    _machineDetail = $"more than one control matches {action.Target.Describe()}: {match.Detail}";
                    return (false, $"more than one control on this screen could be {AskText.Control(action.Target)}, and I will not guess which one.");
                }

                var element = match.Element;
                _lastResolved = element.Target;
                // A field that takes a secret is a field whose value must never reach the window, and the platform's own
                // answer about a masking field is the signal that knows a password box called "field2" is one.
                _lastUsedSecret = SecretValues.LooksSecret(element.Target) || element.IsPassword;
                _lastUsedChars = action.Text?.Length ?? 0;
                bool ok;
                string detail;
                switch (action.Kind)
                {
                    case AskActionKind.Click:
                        // A control that cannot be invoked can still be clicked by focusing it; if neither works,
                        // say so instead of carrying on as though the click happened.
                        ok = _resolver.Invoke(element, out detail);
                        if (!ok) ok = _resolver.Focus(element, out detail);
                        break;
                    case AskActionKind.SetText:
                    {
                        // Typing that did not land must not be recorded as typing that did: the field is read back, and
                        // a field that does not hold the words stops the run here rather than at a save that writes
                        // nothing. This is the same rule the replay path already follows.
                        ok = _resolver.SetValue(element, action.Text ?? "", out detail);
                        if (ok)
                        {
                            var after = _resolver.ValueOf(element) ?? _resolver.TextOf(element) ?? "";
                            if (!string.IsNullOrEmpty(action.Text) &&
                                after.IndexOf(action.Text!, StringComparison.Ordinal) < 0)
                            {
                                // A field that masks what it holds cannot be read back: Windows refuses, and what comes
                                // back instead is the refusal, not the content. Quoting it as the field's content is the
                                // fault this sentence exists to avoid - the check on a real window printed "the field
                                // holds \"Access denied\"", which reads as a fact about the field and is a fact about
                                // the read. A secret that cannot be confirmed is said to be unconfirmed, and the run
                                // stops rather than carrying on as though it had been.
                                var said = element.IsPassword
                                    ? $"the words went into {AskText.Control(action.Target)}, and Windows does not let a program " +
                                      "read a field that masks what it holds, so I cannot confirm they are there - I stopped " +
                                      "rather than carry on as though I had"
                                    : $"the words are not in {AskText.Control(action.Target)} after typing them, so I stopped " +
                                      $"rather than carry on: the field holds \"{Trim(after, 60)}\"";
                                return (false, said);
                            }
                        }

                        break;
                    }
                    default:
                        ok = _resolver.Focus(element, out detail);
                        break;
                }

                if (!ok) return (false, "I could not act on " + AskText.Control(action.Target) + ": " + detail);

                _recording.Events.Add(action.Kind switch
                {
                    AskActionKind.Click => new RecordedEvent
                    {
                        TsMs = Now(), Kind = EventKind.Click, Element = element.Target, Window = window,
                    },
                    AskActionKind.SetText => new RecordedEvent
                    {
                        TsMs = Now(), Kind = EventKind.KeyText, Element = element.Target, Text = action.Text, Window = window,
                    },
                    _ => new RecordedEvent
                    {
                        TsMs = Now(), Kind = EventKind.KeyChord, Element = element.Target,
                        Keys = action.Keys ?? new List<string>(), Window = window,
                    },
                });

                return (true, Describe(action));
            }

            case AskActionKind.Wait:
                Thread.Sleep(Math.Clamp(action.WaitMs, 0, 10_000));
                return (true, $"waited {action.WaitMs} ms");

            default:
                return (false, "the model asked for something this app does not do: " + action.Kind);
        }
    }

    /// <summary>The screen as one line: type, name and what each control held, for the run's own record.</summary>
    private static string Describe(IReadOnlyList<ElementTarget> controls) =>
        string.Join(" | ", controls.Take(12).Select(c =>
            (c.ControlType ?? "?") + ":" + (c.Name ?? "") + "=" + (c.Value ?? "")));

    /// <summary>What an action is, for spotting the same one coming back: kind, control and words.</summary>
    private static string Signature(AskAction action) =>
        $"{action.Kind}|{action.Target?.AutomationId}|{action.Target?.Name}|{action.Text}|{action.Process}|" +
        $"{action.WaitMs}|{string.Join("+", action.Keys ?? new List<string>())}";

    /// <summary>The step in the words a person reads. The raw description is for the record, never for the window.</summary>
    private static string Describe(AskAction action) => AskText.Plainly(action);

    /// <summary>What the last Execute resolved and used, read onto the step it belongs to.</summary>
    private ElementTarget? _lastResolved;
    private bool _lastUsedSecret;
    private int _lastUsedChars;

    /// <summary>
    /// A run that ends without finishing, when every step it took went to a control the answer named on the screen.
    ///
    /// This is the case a person most needs told apart: the answer named a control that exists and is the wrong one.
    /// The app cannot see intent, so it does not say the answer was wrong. What it can see is two facts - every step
    /// that had a control resolved to one that was really there, and the check the person's own words named did not
    /// pass - and the sentence is built from those, with the cause left where it belongs: "it cannot tell whether the
    /// answer picked the wrong one or the screen did something else."
    ///
    /// When the ask named nothing the app can check, there is no second fact, so the honest answer is the third code:
    /// every step ran and nothing here can say whether they were the right steps. A message that admits it does not
    /// know is worth more than one that guesses between two causes.
    ///
    /// A run that stopped because it repeated itself keeps its own ending and does not come through here. That sentence
    /// is about the loop - the same step three times with nothing changing - and it is the fact a person needs most when
    /// it happens. Replacing it with "every step went where the answer pointed" would trade the loop for the guess.
    /// </summary>
    private AskResult StopWithoutFinishing(AskStatus status, string fallback)
    {
        var withAControl = _steps.Where(s => s.Executed && s.Action.Target is not null).ToList();
        var wentWhereTheAnswerPointed = withAControl.Count > 0 && withAControl.All(s => s.Found is not null);
        if (!wentWhereTheAnswerPointed) return Finish(status, fallback);

        var checkSaid = _steps.Select(s => s.EvidenceSaid).LastOrDefault(said => !string.IsNullOrEmpty(said)) ?? "";
        if (_evidence is { Named: true } && checkSaid.Length > 0)
            return Finish(status, checkSaid, code: "ask-ran-not-met");
        if (_evidence is { Named: false })
            return Finish(status, "", code: "ask-ran-unchecked");
        return Finish(status, fallback);
    }

    private AskResult Finish(AskStatus status, string? message, bool recording = false, string? detail = null,
        string? code = null)
    {
        if (recording) PruneRefusedSteps();
        var result = Build(status, message, recording);
        result.ReasonCode = code ?? "";
        // Kept for whoever is diagnosing it, never shown: the sentence is what the person gets.
        result.Detail = detail ?? _machineDetail;
        return result;
    }

    /// <summary>
    /// Leaves the refused steps out of the recording the skill is compiled from, and writes down what was left out.
    /// The skill then replays what moved the screen, and still says what it does not contain.
    /// </summary>
    private void PruneRefusedSteps()
    {
        var refused = _steps.Where(s => s.Refused is not null).ToList();
        if (refused.Count == 0) return;

        var keep = _steps.Where(s => s.Refused is null)
            .SelectMany(s => _eventsOfStep.TryGetValue(s, out var events) ? events : new List<RecordedEvent>())
            .ToHashSet();

        _recording.Events = _recording.Events.Where(keep.Contains).ToList();
        _provenance.Add($"{refused.Count} step(s) were left out of this skill because the app refused them: " +
                        string.Join("; ", refused.Select(r => r.Refused)));
    }

    private AskResult Build(AskStatus status, string? message, bool recording) => new()
    {
        Status = status,
        Message = message,
        Steps = _steps,
        Evidence = _evidence?.Summary ?? "",
        Disagreements = _disagreements,
        Provenance = _provenance,
        Recording = recording ? _recording : null,
    };

    private long Now() => (long)(DateTimeOffset.UtcNow - _recording.StartedAt).TotalMilliseconds;
}
