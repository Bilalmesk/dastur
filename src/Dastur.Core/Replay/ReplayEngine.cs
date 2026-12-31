using Dastur.Core.Healing;
using Dastur.Core.Model;
using Dastur.Core.Policy;
using Dastur.Core.Targeting;

namespace Dastur.Core.Replay;

/// <summary>
/// Replays a skill step by step and only reports success when every step ran and every assertion held.
/// A step that cannot find its control may be healed, but only under the policy in <see cref="HealPolicy"/>,
/// and a healed run is recorded as healed rather than as a clean one.
/// </summary>
public sealed class ReplayEngine
{
    private readonly IElementResolver _resolver;
    private readonly IInputSink _input;
    private readonly IDesktop _desktop;
    private readonly IClock _clock;
    private readonly IHealer? _healer;
    private readonly IScreenSource? _screen;
    private readonly IRunRecorder? _recorder;

    public ReplayEngine(
        IElementResolver resolver,
        IInputSink input,
        IDesktop desktop,
        IClock? clock = null,
        IHealer? healer = null,
        IScreenSource? screen = null,
        IRunRecorder? recorder = null)
    {
        _resolver = resolver;
        _input = input;
        _desktop = desktop;
        _clock = clock ?? new SystemClock();
        _healer = healer;
        _screen = screen;
        _recorder = recorder;
    }

    public RunResult Run(Skill skill, IReadOnlyDictionary<string, string>? values = null, RunOptions? options = null)
    {
        options ??= new RunOptions();
        var ctx = new Context();
        var outcomes = new List<StepOutcome>();
        var start = _clock.NowMs;
        // Taken before anything in this run can ask a model, and subtracted at the end: the number the record carries
        // is this run's own, not the process's.
        ctx.ModelCallsAtStart = Dastur.Core.Model.ModelTraffic.Sent;

        // A generative slot is filled before anything is touched, so a run that cannot get its words stops
        // where it is harmless instead of typing something stale and calling the result a success.
        var (prepared, problem) = PrepareSlots(skill, values, options, ctx);
        if (problem is not null)
            return Finish(skill, outcomes, null, start, ctx, paused: false, detail: problem,
                failedAt: "a value that has to be written");

        values = prepared;

        // A skill with no steps is not a run that succeeds instantly. Saying "verified" in one millisecond is a green
        // with no work behind it, which is the one thing this app must never produce: a card with no name and no
        // steps is exactly what a stray file in the library folder produced, and it read as a working skill.
        if (skill.Steps.Count == 0)
            return Finish(skill, outcomes, null, start, ctx, paused: false,
                detail: "there is nothing to run: this skill has no steps, so it was not run", failed: true);

        foreach (var step in skill.Steps)
        {
            if (options.ShouldStop?.Invoke() == true)
                return Finish(skill, outcomes, null, start, ctx, paused: true,
                    detail: $"you stopped it before step {step.Index + 1}");

            // A failure belongs to the step that produced it: the reason the window is told must be this step's, not one
            // left by a step that failed and was then run another way.
            ctx.Failure = null;
            var stepStart = _clock.NowMs;
            var (status, detail) = Execute(skill, step, values, options, ctx);
            // A reason belongs to a failure. A step that found nothing and was then run at its recorded position has not
            // failed, so it leaves no reason behind for a later assertion failure to inherit - which is how a person
            // came to be told about a control that had already been dealt with.
            if (status != StepStatus.Failed) ctx.Failure = null;
            var outcome = new StepOutcome
            {
                Index = step.Index,
                Step = step.Describe(),
                Plain = step.Plainly(),
                Ok = status == StepStatus.Ok,
                ElapsedMs = _clock.NowMs - stepStart,
                Detail = detail,
                Found = ctx.LastFound,
                Used = ctx.LastUsed,
                UsedSecret = ctx.LastUsedSecret,
                UsedChars = ctx.LastUsedChars,
                Resolution = ctx.LastResolution,
            };
            ctx.LastFound = null;
            ctx.LastUsed = null;
            ctx.LastUsedSecret = false;
            ctx.LastUsedChars = 0;
            ctx.LastResolution = "not-a-control-step";
            outcomes.Add(outcome);

            var screenshot = options.CaptureEvidence ? _screen?.Capture() : null;
            _recorder?.OnStep(step, outcome, screenshot);

            // Whoever is watching gets the step as it happens, not the whole list at the end.
            options.OnStep?.Invoke(outcome);

            if (status == StepStatus.Paused)
                return Finish(skill, outcomes, null, start, ctx, paused: true, detail);
            if (status == StepStatus.Failed)
                return Finish(skill, outcomes, null, start, ctx, paused: false, detail, step);
        }

        // An assertion can be true a moment after the last click, so it is allowed to settle. It is never
        // reported as passed unless it actually passed.
        var assertionStart = _clock.NowMs;
        List<AssertionOutcome> assertionOutcomes;
        while (true)
        {
            assertionOutcomes = AssertionEvaluator.Evaluate(skill, values, _resolver, _desktop);
            if (assertionOutcomes.All(a => a.Ok)) break;
            if (_clock.NowMs - assertionStart >= options.AssertionTimeoutMs) break;
            _clock.Sleep(options.PollMs);
        }

        var failed = assertionOutcomes.FirstOrDefault(a => !a.Ok);
        // An assertion that failed is a failure like any other, and the window says it in its own language when there is
        // a sentence for that kind of check: what was wanted, what was seen, and what was looked at.
        if (failed?.Code is { Length: > 0 } assertionCode)
        {
            ctx.Failure = new FailureReason
            {
                Code = assertionCode,
                Wanted = failed.Wanted ?? "",
                Saw = failed.Saw ?? "",
                Where = failed.Where ?? "",
                WhereKind = failed.WhereKind ?? "",
                WhereName = failed.WhereName ?? "",
                WhereId = failed.WhereId ?? "",
                WhereProcess = failed.WhereProcess ?? "",
                SawList = failed.SawList is null ? new() : new List<string>(failed.SawList),
            };
        }
        return Finish(skill, outcomes, assertionOutcomes, start, ctx, paused: false,
            detail: failed?.Detail, failedAssertion: failed);
    }

    /// <summary>
    /// Fills every slot that this run has no value for. A value given for this run wins, then a pinned one, then
    /// the filler. When none of those can answer, the reason says which slot it was and what it wanted.
    /// </summary>
    private (Dictionary<string, string> Values, string? Problem) PrepareSlots(
        Skill skill, IReadOnlyDictionary<string, string>? given, RunOptions options, Context ctx)
    {
        var values = given is null
            ? DefaultValues(skill)
            : new Dictionary<string, string>(given, StringComparer.Ordinal);

        foreach (var slot in skill.Parameters.Where(p => p.IsSlot))
        {
            if (values.TryGetValue(slot.Name, out var already) && !string.IsNullOrWhiteSpace(already))
            {
                ctx.SlotsFilled.Add($"{slot.Name} = \"{Short(already)}\" (given for this run)");
                continue;
            }

            if (options.SlotFiller is null)
                return (values, NeedsWriting(slot));

            SlotFill fill;
            try
            {
                fill = options.SlotFiller.Fill(new SlotRequest { Skill = skill, Slot = slot, Known = values });
            }
            catch (Exception ex)
            {
                return (values, $"\"{slot.Name}\" could not be written: {ex.Message}. The run stopped before it touched anything.");
            }

            if (string.IsNullOrWhiteSpace(fill.Value))
                return (values, $"\"{slot.Name}\" could not be written: {fill.Why ?? "nothing came back"}. The run stopped before it touched anything.");

            var written = fill.Value!.Trim();
            values[slot.Name] = written;
            ctx.SlotsFilled.Add($"{slot.Name} = \"{Short(written)}\" (written by {fill.Model ?? "a model"})");

        }

        return (values, null);
    }

    private static string NeedsWriting(Parameter slot)
    {
        var what = slot.Prompt ?? $"write the value for \"{slot.Name}\"";
        var shape = string.IsNullOrWhiteSpace(slot.Shape) ? "" : $" It has to be {slot.Shape}.";
        return $"this run needs a written answer for \"{slot.Name}\": {what}.{shape} " +
               "No model is configured, so nothing was touched: give the value for this run, or configure one.";
    }

    private static string Short(string text) => text.Length <= 80 ? text : text[..80] + "...";

    private RunResult Finish(
        Skill skill,
        List<StepOutcome> outcomes,
        List<AssertionOutcome>? assertions,
        long start,
        Context ctx,
        bool paused,
        string? detail,
        Step? failedStep = null,
        AssertionOutcome? failedAssertion = null,
        string? failedAt = null,
        bool failed = false)
    {
        // A run that never started, because a value could not be written, is not a success just because no step
        // failed: it did nothing, and it says so.
        var verified = !failed && !paused && failedStep is null && failedAssertion is null && failedAt is null;

        // And a run whose steps can do nothing without saying so is not a success either, when the skill holds no check
        // that could have caught it. The skill is read here, at the end of the run, so a skill recorded before this
        // existed is judged the same way as one recorded after: the verdict is about this run and this skill, not about
        // what the compiler knew on the day it was taught.
        var uncheckedSteps = verified ? SilentSteps.Unchecked(skill) : new List<Step>();
        var unverified = uncheckedSteps.Count > 0;
        if (unverified)
        {
            detail ??= SilentSteps.Sentence(uncheckedSteps);
            ctx.Failure ??= new FailureReason
            {
                Code = FailureCodes.NoCheck,
                Control = uncheckedSteps[0].Target?.Name ?? uncheckedSteps[0].Target?.AutomationId ?? "",
                Window = uncheckedSteps[0].WindowTitle ?? "",
                Count = uncheckedSteps.Count,
            };
        }

        var result = new RunResult
        {
            Verified = verified,
            Unverified = unverified,
            Paused = paused,
            Healed = ctx.Healed,
            FailedStep = failedStep?.Index,
            FailedAt = failedStep?.Describe() ?? failedAssertion?.Assertion ?? failedAt,
            Reason = detail,
            ReasonCode = ctx.Failure?.Code,
            ReasonInfo = ctx.Failure,
            TotalMs = _clock.NowMs - start,
            Steps = outcomes,
            Assertions = assertions ?? new List<AssertionOutcome>(),
            Healing = ctx.Healing,
            SlotsFilled = ctx.SlotsFilled,
            Decisions = ctx.Decisions,
            Learned = ctx.Learned,
            // Counted below every caller, in the one method that sends a model request: this is the difference across
            // the run, so a path nobody thought of is counted by the same arithmetic as the ones they did.
            ModelCalls = Dastur.Core.Model.ModelTraffic.Sent - ctx.ModelCallsAtStart,
        };
        _recorder?.OnFinished(skill, result);
        return result;
    }

    private (StepStatus Status, string Detail) Execute(
        Skill skill, Step step, IReadOnlyDictionary<string, string> values, RunOptions options, Context ctx)
    {
        var timeout = step.TimeoutMs > 0 ? step.TimeoutMs : options.DefaultTimeoutMs;

        switch (step.Kind)
        {
            case StepKind.Launch:
                if (string.IsNullOrEmpty(step.Text)) return (StepStatus.Failed, "launch step has no process");

                // Starting a second copy of something that is already open is how a skill ends up with two identical
                // windows and a control that cannot be told apart. A person pressing Run twice on a note skill wants
                // one Notepad, not two, and the step says what it did.
                if (_desktop.ProcessRunning(step.Text!))
                {
                    if (!string.IsNullOrEmpty(step.WindowTitle))
                    {
                        var already = WaitUntil(() => _resolver.WindowPresent(step.WindowTitle!), timeout, options);
                        if (!already.Ok)
                            return (StepStatus.Failed, $"{step.Text} is already running but no window matching \"{step.WindowTitle}\" is on screen after {timeout} ms");
                    }
                    return (StepStatus.Ok, "already running, so it was not started again");
                }

                try { _desktop.Launch(step.Text!); }
                catch (Exception ex) { return (StepStatus.Failed, LaunchTrouble.Explain(step.Text!, ex)); }
                if (!string.IsNullOrEmpty(step.WindowTitle))
                {
                    var shown = WaitUntil(() => _resolver.WindowPresent(step.WindowTitle!), timeout, options);
                    if (!shown.Ok)
                    {
                        // Two different things look the same from here: a program that started and is taking its time,
                        // and one that started and went away again. The second has no window coming, ever, and the
                        // sentence should say that instead of leaving the person waiting for the next run.
                        var name = LaunchTrouble.Program(step.Text);
                        return (StepStatus.Failed, _desktop.ProcessRunning(step.Text!)
                            ? shown.Describe("", $"launched {name} but no window matching \"{step.WindowTitle}\" was on screen at any of the looks within {timeout} ms")
                            : $"{name} started and then closed, so there was no window to wait for");
                    }
                    return (StepStatus.Ok, shown.Describe($"launched {step.Text} and its window was there", ""));
                }
                return (StepStatus.Ok, "launched");

            case StepKind.Wait:
            {
                // A wait step names a window, not a program. The program that window belongs to is the one the skill
                // launched before it, and that is what to ask about when the window does not appear: asking whether a
                // process called "Untitled - Notepad" exists answers no every time, and that is how the app came to
                // tell a person their program was not running while it was running.
                var launched = skill.Steps
                    .Where(s => s.Index < step.Index && s.Kind == StepKind.Launch && !string.IsNullOrWhiteSpace(s.Text))
                    .LastOrDefault()?.Text;
                return ExecuteWait(step, timeout, options, ctx, launched);
            }

            case StepKind.Keys:
            {
                var keys = step.Keys ?? new List<string>();
                if (keys.Count == 0) return (StepStatus.Failed, "keys step has no keys");
                if (step.Target is not null)
                {
                    var (found, detail, status) = Resolve(skill, step, timeout, options, ctx);
                    if (found is null) return (status, detail);
                    _resolver.Focus(found, out _);
                }
                _input.PressKeys(keys);
                return (StepStatus.Ok, string.Join("+", keys));
            }

            case StepKind.Focus:
            {
                if (step.Target is null) return (StepStatus.Failed, "focus step has no target");
                var (found, detail, status) = Resolve(skill, step, timeout, options, ctx);
                ctx.LastFound = found?.Target;
                ctx.LastResolution = found is null ? "no-control-matched" : "resolved";
                if (found is null) return (status, detail);
                return _resolver.Focus(found, out var why) ? (StepStatus.Ok, "focused") : (StepStatus.Failed, why);
            }

            case StepKind.Invoke:
            {
                if (step.Target is null) return (StepStatus.Failed, "invoke step has no target");
                var (found, detail, status) = Resolve(skill, step, timeout, options, ctx);
                ctx.LastFound = found?.Target;
                ctx.LastResolution = found is null ? "no-control-matched" : "resolved";
                if (found is null) return (status, detail);
                return _resolver.Invoke(found, out var why) ? (StepStatus.Ok, "invoked") : (StepStatus.Failed, why);
            }

            case StepKind.SetText:
            {
                var (text, missing) = ParamBinder.Bind(step.Text, values);
                if (missing.Count > 0) return (StepStatus.Failed, $"no value given for parameter(s): {string.Join(", ", missing)}");
                if (step.Target is null) return (StepStatus.Failed, "type step has no target");
                var (found, detail, status) = Resolve(skill, step, timeout, options, ctx);
                ctx.LastFound = found?.Target;
                // A value typed into a field that takes a secret never reaches the record: the window shows the run's
                // steps so a person can see a wrong control, and that is worth nothing next to writing a password into a
                // file. What is kept is that something was typed and how much of it.
                var secret = found is not null &&
                             (found.IsPassword || SecretValues.LooksSecret(found.Target));
                ctx.LastUsed = secret ? null : text;
                ctx.LastUsedSecret = secret;
                ctx.LastUsedChars = secret ? (text ?? "").Length : 0;
                ctx.LastResolution = found is null ? "no-control-matched" : "resolved";
                if (found is null) return (status, detail);
                if (_resolver.SetValue(found, text!, out var why)) return (StepStatus.Ok, $"typed {text!.Length} chars");
                if (!_resolver.Focus(found, out why))
                {
                    // A control the policy only knows as a place - the coordinate fallback - has nothing to focus: there
                    // is no live element behind it. The way in is the way a person does it, click where it was recorded
                    // and then type. Only for that case: a real control that refuses focus is a failure worth keeping.
                    if (found.Handle is not null || found.Target.LastBounds is null) return (StepStatus.Failed, why);
                    _input.Click(found.Target.LastBounds.CenterX, found.Target.LastBounds.CenterY);
                    _input.TypeText(text!);
                    return (StepStatus.Ok, $"typed {text!.Length} chars at the position it was recorded at");
                }
                _input.TypeText(text!);
                return (StepStatus.Ok, $"typed {text!.Length} chars as keystrokes");
            }

            case StepKind.Click:
            {
                if (step.Target is null) return (StepStatus.Failed, "click step has no target");
                var (found, detail, status) = Resolve(skill, step, timeout, options, ctx);
                ctx.LastFound = found?.Target;
                ctx.LastResolution = found is null ? "no-control-matched" : "resolved";
                if (found is null) return (status, detail);
                if (found.Target.LastBounds is null) return (StepStatus.Failed, "target has no bounds to click");
                _input.Click(found.Target.LastBounds.CenterX, found.Target.LastBounds.CenterY);
                return (StepStatus.Ok, "clicked");
            }

            default:
                return (StepStatus.Failed, $"unknown step kind {step.Kind}");
        }
    }

    /// <summary>
    /// The program a window title names, if it names one. A wait step gives a window, and a window's title usually
    /// carries its program - "Untitled - Notepad" ends with it, and "Notepad" is it. Asking whether a process called
    /// "Untitled - Notepad" exists answers no every time, which is how the app came to tell a person their program was
    /// not running while it was running. Every word of the title is asked about instead, and the first that names a
    /// running program is the one the window belongs to.
    /// </summary>
    private string? TitleProgram(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return null;
        var words = title.Split(new[] { ' ', '-', '–', '—', ':', '|', '(', ')', '[', ']', '.', ',' },
            StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            if (word.Length < 3) continue;
            if (_desktop.ProcessRunning(word)) return word;
        }
        return null;
    }

    private (StepStatus Status, string Detail) ExecuteWait(
        Step step, int timeout, RunOptions options, Context ctx, string? launched = null)
    {
        var wait = step.Wait ?? new WaitFor { Kind = WaitKind.Delay, Value = "0" };
        switch (wait.Kind)
        {
            case WaitKind.Delay:
                _clock.Sleep(int.TryParse(wait.Value, out var ms) ? ms : 0);
                return (StepStatus.Ok, "waited");
            case WaitKind.WindowPresent:
            {
                var shown = WaitUntil(() => _resolver.WindowPresent(wait.Value ?? ""), timeout, options,
                    coming: launched is null ? null : () => _desktop.ProcessRunning(launched));
                if (shown.Ok) return (StepStatus.Ok, shown.Describe($"the window \"{wait.Value}\" appeared", ""));

                // Three situations, and they are not the same sentence. The program the skill launched is running and
                // has not drawn its window - it may still be starting, or it may have hung. The program it launched
                // started and has gone, so no window is coming. Or the skill never launched anything and this wait is
                // for an app the person opens, in which case the app knows nothing about the program and says only
                // what it knows: the window is not there.
                var launchedRunning = launched is not null && _desktop.ProcessRunning(launched);
                var titleProgram = TitleProgram(wait.Value);
                var running = launchedRunning || titleProgram is not null;
                var program = launched is not null ? LaunchTrouble.Program(launched) : (titleProgram ?? LaunchTrouble.Program(wait.Value));

                if (!running)
                {
                    // Nothing on this machine is running under any name the window's title carries. That is what the
                    // app knows, and it is all it may say: a program that opened its window and closed again before this
                    // wait began is not running either, and "its window never appeared" would be false about it. So the
                    // sentence says the program is gone now and the window is not on the screen, which is true of both.
                    ctx.Failure = new FailureReason
                    {
                        Code = "program-not-running",
                        Window = wait.Value ?? "",
                        Program = program,
                        Count = shown.Checks,
                        GapMs = shown.LongestGapMs,
                    };
                    return (StepStatus.Failed, shown.Describe("",
                        $"{program} is not running now, so its window is not on the screen - open it, or check that the skill names the program you use. It may have opened and closed before this wait began"));
                }

                ctx.Failure = new FailureReason
                {
                    Code = "window-not-present",
                    Window = wait.Value ?? "",
                    // What a failed wait can honestly claim depends on how often it looked, so the window is told how.
                    Count = shown.Checks,
                    GapMs = shown.LongestGapMs,
                    // Only filled when the program is known to be running: the sentence that says "X is running, but"
                    // must not be built from a name nobody confirmed.
                    Program = running ? program : "",
                    WaitMs = timeout,
                };
                return (StepStatus.Failed,
                    shown.Describe("", $"\"{wait.Value}\" was not on screen at any of the looks within {timeout} ms, and {program} is running"));
            }
            case WaitKind.ElementPresent:
            {
                if (wait.Target is null) return (StepStatus.Failed, "element wait has no target");
                var there = WaitUntil(() => _resolver.IsPresent(wait.Target!), timeout, options);
                return there.Ok
                    ? (StepStatus.Ok, there.Describe("the control appeared", ""))
                    : (StepStatus.Failed, there.Describe("", $"{wait.Target!.Describe()} did not appear within {timeout} ms"));
            }
            case WaitKind.ElementGone:
            {
                if (wait.Target is null) return (StepStatus.Failed, "element wait has no target");
                var gone = WaitUntil(() => !_resolver.IsPresent(wait.Target!), timeout, options);
                return gone.Ok
                    ? (StepStatus.Ok, gone.Describe("the control went away", ""))
                    : (StepStatus.Failed, gone.Describe("", $"{wait.Target!.Describe()} stayed on screen for {timeout} ms"));
            }
            default:
                return (StepStatus.Failed, $"unknown wait kind {wait.Kind}");
        }
    }

    /// <summary>
    /// Finds the step's control by asking the policy, which is the only thing that decides how. It acts when a rule
    /// knows, asks a consultant when none does, and stops when there is nobody to ask. Every decision is kept with
    /// its reason, so a run can explain itself afterwards in the same words.
    /// </summary>
    private (FoundElement? Element, string Detail, StepStatus Status) Resolve(
        Skill skill, Step step, int timeout, RunOptions options, Context ctx)
    {
        var wanted = step.Target!;
        var candidates = _resolver.Find(wanted);
        var match = ElementMatcher.Choose(wanted, candidates);

        var decision = options.Policy.Decide(new PolicyContext
        {
            Skill = skill,
            Step = step,
            Wanted = wanted,
            Match = match,
            Candidates = candidates,
            Screen = _desktop.Screen,
            WindowTitles = _resolver.WindowTitles(),
            HasConsultant = options.Consultant is not null || _healer is not null,
            WindowBounds = match.Element is { } located ? _resolver.WindowBoundsOf(located) : null,
        });

        ctx.Decisions.Add(new StepDecision
        {
            StepIndex = step.Index,
            Step = step.Describe(),
            Rule = decision.Rule,
            Confidence = decision.Confidence,
            Reason = decision.Reason,
            // The same explanation as fields, so the window can say it in its own language.
            Why = decision.Why,
        });

        switch (decision.Outcome)
        {
            case PolicyOutcome.Act when decision.Element is not null:
                return (decision.Element, decision.Reason, StepStatus.Ok);

            case PolicyOutcome.Act:
                // A rule that was not sure said to look again. Bring the window forward first - that is what the
                // rule meant - then give it the step's own timeout, then carry on to asking rather than failing.
                options.OnWaiting?.Invoke(step.Index, step.WindowTitle);
                if (step.WindowTitle is { Length: > 0 } windowTitle)
                    _resolver.FocusWindow(windowTitle);

                if (WaitUntil(() => ElementMatcher.Choose(wanted, _resolver.Find(wanted)).Element is not null, timeout, options).Ok)
                {
                    var appeared = ElementMatcher.Choose(wanted, _resolver.Find(wanted)).Element!;
                    var itAppeared = decision.Reason + ", and it appeared";
                    if (ctx.Decisions.Count > 0) ctx.Decisions[^1].Reason = itAppeared;
                    return (appeared, itAppeared, StepStatus.Ok);
                }

                // The window was right and the control never turned up, so the reason has to say what was actually
                // on the screen rather than only that the window was there.
                var missed = $"{decision.Reason}; it did not appear within {timeout} ms ({match.Detail})";
                // The same failure as data, so the window can say it in its own language: our numbers, their words.
                ctx.Failure = new FailureReason
                {
                    // Two different sentences, because they are two different situations for the person: nothing on
                    // the screen looked like the control, or something nearly did and was not close enough. One sentence
                    // with a hole where the nearest control would go tells them neither.
                    Code = match.Best is null ? "control-not-visible" : "control-not-matched",
                    Window = step.WindowTitle ?? "",
                    Nearest = match.Best?.Element.Target.Describe() ?? "",
                    NearestKind = match.Best is null ? "" : ControlKinds.Token(match.Best.Element.Target.ControlType),
                    NearestName = match.Best?.Element.Target.Name ?? "",
                    NearestId = match.Best?.Element.Target.AutomationId ?? "",
                    NearestProcess = match.Best?.Element.Target.Process ?? "",
                    NearestScore = match.Best?.Score,
                    NeededScore = ElementMatcher.AcceptThreshold,
                    WaitMs = timeout,
                };
                // A control that never turned up is the commonest way a step fails, and it is the case a person presses
                // "run it by position" for: the window is there, the control is not findable, and the place it was
                // recorded at is all that is left. Waiting first is what makes this safe - the fallback only happens
                // after the search has been given the step's own time and has come back with nothing.
                if (options.AllowCoordinateFallback && wanted.LastBounds is not null)
                {
                    var byPosition = $"{missed}; ran at the position it was recorded at, because that was asked for";
                    if (ctx.Decisions.Count > 0) ctx.Decisions[^1].Reason = byPosition;
                    return (Synthetic(wanted), byPosition, StepStatus.Ok);
                }
                if (ctx.Decisions.Count > 0) ctx.Decisions[^1].Reason = missed;
                decision = decision with { Reason = missed };
                break;

            case PolicyOutcome.Stop when options.AllowCoordinateFallback && wanted.LastBounds is not null:
                return (Synthetic(wanted), "coordinate fallback", StepStatus.Ok);

            case PolicyOutcome.Stop:
                return (null, decision.Reason, StepStatus.Failed);
        }

        // Nothing on this screen is known. Ask, and judge the answer before it is allowed to become an action.
        if (options.Consultant is { } consultant && decision.Question is { } question)
        {
            PolicyAnswer? answer = null;
            var failure = "";
            try { answer = consultant.Ask(question); }
            catch (Exception ex) { failure = "; the consultant failed: " + ex.Message; }

            var (accept, confidence, reason) = ConsultantPolicy.Judge(question, answer);
            if (accept && answer?.Target is not null)
            {
                var applied = ApplyLearned(skill, step, question, answer, confidence, reason, ctx);
                if (applied is not null)
                    return (applied, $"asked {answer.Consultant}: {reason}", StepStatus.Ok);
                reason += ", but the control it named does not resolve on this screen";
            }

            var why = $"asked {consultant.Name} and the answer was not usable: {reason}{failure}";
            if (_healer is null) return (null, why, StepStatus.Failed);
            return HealOrFail(skill, step, wanted, options, ctx, why);
        }

        return HealOrFail(skill, step, wanted, options, ctx, decision.Reason);
    }

    /// <summary>
    /// Writes an accepted answer into the skill, so this exact screen never has to be asked about again, and hands
    /// back the control it named once that control is confirmed to be there.
    /// </summary>
    private FoundElement? ApplyLearned(
        Skill skill, Step step, PolicyQuestion question, PolicyAnswer answer,
        double confidence, string reason, Context ctx)
    {
        var retry = ElementMatcher.Choose(answer.Target!, _resolver.Find(answer.Target!));
        if (retry.Status != MatchStatus.Unique || retry.Element is null) return null;

        var learned = new LearnedTarget
        {
            ShapeKey = ShapeKey.Of(question.Screen, question.WindowTitle, question.Candidates.Select(c => c.Target)),
            StepIndex = step.Index,
            Target = retry.Element.Target,
            Confidence = confidence,
            Why = reason,
            Consultant = answer.Consultant,
            At = DateTimeOffset.UtcNow,
        };

        skill.Learned ??= new List<LearnedTarget>();
        skill.Learned.Add(learned);
        ctx.Learned.Add(learned);

        // The decision the run keeps has to say what actually happened, not just that it was going to ask.
        if (ctx.Decisions.Count > 0)
        {
            var entry = ctx.Decisions[^1];
            entry.Learned = true;
            entry.Confidence = confidence;
            entry.Reason = $"{entry.Reason}; {answer.Consultant} chose {learned.Target.Describe()} " +
                           $"({confidence:0.00}) and it was written into the skill";
        }

        return retry.Element;
    }

    /// <summary>The older path, kept whole: ask the healer, judge it by the healing policy, apply only what resolves.</summary>
    private (FoundElement? Element, string Detail, StepStatus Status) HealOrFail(
        Skill skill, Step step, ElementTarget wanted, RunOptions options, Context ctx, string why)
    {
        if (_healer is null)
        {
            if (options.AllowCoordinateFallback && wanted.LastBounds is not null)
                return (Synthetic(wanted), "coordinate fallback", StepStatus.Ok);
            return (null, why, StepStatus.Failed);
        }

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            // The application the rest of this skill works in, when the failed step's own target does not name one:
            // without it the candidates are every control on the desktop, Windows' own tray included, and a model
            // asked which of them "saves" has a hundred wrong answers to choose from.
            var expectedProcess = !string.IsNullOrEmpty(wanted.Process)
                ? wanted.Process
                : skill.Steps.Where(s => s.Index != step.Index && !string.IsNullOrEmpty(s.Target?.Process))
                    .Select(s => s.Target!.Process!).FirstOrDefault();

            var broad = new ElementTarget { Process = expectedProcess };
            var candidates = _resolver.Find(broad);
            var request = new HealRequest
            {
                Skill = skill,
                Step = step,
                Wanted = wanted,
                Intent = Healing.Intent.For(skill, step),
                Candidates = candidates,
                WindowTitle = _resolver.WindowTitles().FirstOrDefault(),
                ScreenshotPng = _screen?.Capture(),
                WhyItFailed = why,
            };

            HealProposal? proposal;
            var started = _clock.NowMs;
            // Counted before the call, so a healer that throws still counts as one attempt to ask a model: the number
            // says how many times the run went outside itself, not how many times it came back with something.
            try { proposal = _healer.Propose(request); }
            catch (Exception ex) { proposal = null; why += $"; the healer failed: {ex.Message}"; }
            var latency = _clock.NowMs - started;

            var (decision, reason) = HealPolicy.Judge(step, wanted, proposal, expectedProcess, candidates);
            var record = new HealRecord
            {
                StepIndex = step.Index,
                Step = step.Describe(),
                Intent = request.Intent,
                Wanted = wanted.Describe(),
                Why = why,
                Proposed = proposal?.Target?.Describe(),
                Confidence = proposal?.Confidence ?? 0,
                Decision = decision.ToString(),
                Reason = reason,
                Applied = false,
                Candidates = candidates.Count,
                Model = proposal?.Model ?? "",
                SawTheScreen = proposal?.SawTheScreen ?? false,
                LatencyMs = latency,
                Rationale = proposal?.Rationale,
                At = DateTimeOffset.UtcNow,
            };
            ctx.Healing.Add(record);
            _recorder?.OnHealing(record);

            if (decision == HealDecision.AskThePerson)
                return (null, $"healing stopped: {reason}. The window is yours: fix it by hand and run again.", StepStatus.Paused);

            if (decision == HealDecision.Act && proposal?.Target is not null)
            {
                var previous = step.Target;
                step.Target = proposal.Target;
                var retry = ElementMatcher.Choose(step.Target, _resolver.Find(step.Target));
                if (retry.Status == MatchStatus.Unique && retry.Element is not null)
                {
                    // Only a rewrite that actually resolves becomes part of the skill. Anything else is
                    // reverted, so a proposal that looked right and was not cannot quietly stay in the file.
                    record.Applied = true;
                    ctx.Healed = true;
                    step.Healed ??= new List<HealEntry>();
                    step.Healed.Add(new HealEntry
                    {
                        At = DateTimeOffset.UtcNow,
                        Reason = reason,
                        Before = wanted,
                        After = proposal.Target,
                        Confidence = proposal.Confidence,
                        Model = proposal.Model,
                    });
                    return (retry.Element, $"healed: {reason}", StepStatus.Ok);
                }

                step.Target = previous;
                record.Reason = $"{reason}; the proposal did not resolve either: {retry.Detail}";
                why = $"healed to {proposal.Target.Describe()} but it still does not resolve: {retry.Detail}";
            }
        }

        return (null, $"{why}. The healer proposed twice and neither was usable.", StepStatus.Failed);
    }

    private static FoundElement Synthetic(ElementTarget target) => new(new ElementTarget
    {
        Name = target.Name,
        ControlType = target.ControlType,
        LastBounds = target.LastBounds,
    });

    /// <summary>
    /// Polls until the condition holds or the time is up, and says how it went: how many times it asked and how long
    /// the slowest ask took. A wait that took twenty seconds is two very different things depending on that answer -
    /// forty slow asks means the thing was late, one slow ask means asking was what took the time - and a record that
    /// only carries the total cannot tell them apart.
    /// </summary>
    private WaitResult WaitUntil(Func<bool> condition, int timeoutMs, RunOptions options, Func<bool>? coming = null)
    {
        var start = _clock.NowMs;
        var checks = 0;
        var longest = 0L;
        var longestGap = 0;
        var delay = options.PollMs;
        while (true)
        {
            var askedAt = _clock.NowMs;
            var ok = condition();
            var took = _clock.NowMs - askedAt;
            checks++;
            if (took > longest) longest = took;
            var elapsed = _clock.NowMs - start;
            if (ok) return new WaitResult(true, checks, longest, elapsed, longestGap);
            if (elapsed >= timeoutMs) return new WaitResult(false, checks, longest, elapsed, longestGap);
            _clock.Sleep(delay);
            if (delay > longestGap) longestGap = delay;
            delay = NextPoll(elapsed, options.PollMs, coming?.Invoke() ?? false);
        }
    }

    /// <summary>
    /// How long to wait before asking again. A window that is coming almost always comes within the first second, so the
    /// first second is asked about often and the rest rarely: 545 checks in a fifteen-second wait is a second of work
    /// spent looking at a screen that had not changed, and a person watching a skill run hears the fan rather than
    /// seeing the window. The window still appears at the same moment - what falls is the cost of noticing.
    /// </summary>
    private static int NextPoll(long elapsedMs, int configured, bool coming)
    {
        // Looking often is only worth what it catches. A window that comes and goes inside a tenth of a second is caught
        // by a fast look and missed by a slow one, so the wait stays fast while there is something to suggest a window is
        // on its way - the program the skill launched is running and has not drawn it yet - and widens once that is no
        // longer true, or once five seconds of fast looking has bought nothing. The first second is fast regardless,
        // because almost every window that is coming comes at once.
        if (elapsedMs < 1000) return Math.Max(configured, 25);
        if (coming && elapsedMs < 5000) return Math.Max(configured, 25);
        if (elapsedMs < 5000) return Math.Max(configured, 100);
        return Math.Max(configured, 250);
    }

    private sealed record WaitResult(bool Ok, int Checks, long LongestCheckMs, long ElapsedMs, int LongestGapMs)
    {
        /// <summary>
        /// How the wait went, in words a person can read in the record. The gap is part of it because it changes what a
        /// failed wait can honestly claim: a wait that looked every 25 ms and found nothing saw the whole fifteen
        /// seconds, and one that looked every 250 ms saw a window that came and went between two looks and cannot say it
        /// was never there. So the sentence says how the looking was done, and a reader can tell which it is.
        /// </summary>
        public string Describe(string happened, string never) =>
            (Ok ? $"{happened} after {ElapsedMs} ms" : never)
            + $" ({Checks} check{(Checks == 1 ? "" : "s")}, the longest taking {LongestCheckMs} ms"
            + (LongestGapMs > 0 ? $", up to {LongestGapMs} ms apart" : "")
            + ")";
    }

    /// <summary>
    /// The values a skill already holds. A slot a person pinned counts; one that still has to be written does not,
    /// so a run cannot quietly reuse last time's words.
    /// </summary>
    public static Dictionary<string, string> DefaultValues(Skill skill) =>
        skill.Parameters
            .Where(p => !p.IsSlot || p.Pinned)
            .ToDictionary(p => p.Name, p => p.Sample);

    private sealed class Context
    {
        public List<HealRecord> Healing { get; } = new();
        public List<string> SlotsFilled { get; } = new();

        /// <summary>What the model counter read when this run started, so the record carries this run's own number.</summary>
        public int ModelCallsAtStart { get; set; }
        public List<StepDecision> Decisions { get; } = new();
        public List<LearnedTarget> Learned { get; } = new();
        public bool Healed { get; set; }

        /// <summary>
        /// The control this step resolved and the value it used, kept only until the outcome is written: a person
        /// looking at a step that failed needs to see what it was called with at that moment, and the record kept only
        /// the step's definition and the reason it went there.
        /// </summary>
        public ElementTarget? LastFound { get; set; }
        public string? LastUsed { get; set; }

        /// <summary>Whether the value was typed into a field that takes a secret, and so was never kept.</summary>
        public bool LastUsedSecret { get; set; }

        /// <summary>How many characters were typed when they were a secret: the count is what tells "nothing" from "nine".</summary>
        public int LastUsedChars { get; set; }

        /// <summary>The failure, as data, set at the place that knows which kind it was.</summary>
        public FailureReason? Failure { get; set; }

        /// <summary>Whether the step found a control, found none, or never looked: a fact, not an empty struct.</summary>
        public string LastResolution { get; set; } = "not-a-control-step";
    }
}
