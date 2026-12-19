using Dastur.Core.Healing;
using Dastur.Core.Model;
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

        // A generative slot is filled before anything is touched, so a run that cannot get its words stops
        // where it is harmless instead of typing something stale and calling the result a success.
        var (prepared, problem) = PrepareSlots(skill, values, options, ctx);
        if (problem is not null)
            return Finish(skill, outcomes, null, start, ctx, paused: false, detail: problem,
                failedAt: "a value that has to be written");

        values = prepared;

        foreach (var step in skill.Steps)
        {
            var stepStart = _clock.NowMs;
            var (status, detail) = Execute(skill, step, values, options, ctx);
            var outcome = new StepOutcome
            {
                Index = step.Index,
                Step = step.Describe(),
                Ok = status == StepStatus.Ok,
                ElapsedMs = _clock.NowMs - stepStart,
                Detail = detail,
            };
            outcomes.Add(outcome);

            var screenshot = options.CaptureEvidence ? _screen?.Capture() : null;
            _recorder?.OnStep(step, outcome, screenshot);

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
        string? failedAt = null)
    {
        // A run that never started, because a value could not be written, is not a success just because no step
        // failed: it did nothing, and it says so.
        var verified = !paused && failedStep is null && failedAssertion is null && failedAt is null;
        var result = new RunResult
        {
            Verified = verified,
            Paused = paused,
            Healed = ctx.Healed,
            FailedStep = failedStep?.Index,
            FailedAt = failedStep?.Describe() ?? failedAssertion?.Assertion ?? failedAt,
            Reason = detail,
            TotalMs = _clock.NowMs - start,
            Steps = outcomes,
            Assertions = assertions ?? new List<AssertionOutcome>(),
            Healing = ctx.Healing,
            SlotsFilled = ctx.SlotsFilled,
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
                try { _desktop.Launch(step.Text!); }
                catch (Exception ex) { return (StepStatus.Failed, $"could not launch {step.Text}: {ex.Message}"); }
                if (!string.IsNullOrEmpty(step.WindowTitle) && !WaitUntil(() => _resolver.WindowPresent(step.WindowTitle!), timeout, options))
                    return (StepStatus.Failed, $"launched {step.Text} but no window matching \"{step.WindowTitle}\" appeared within {timeout} ms");
                return (StepStatus.Ok, "launched");

            case StepKind.Wait:
                return ExecuteWait(step, timeout, options);

            case StepKind.Keys:
            {
                var keys = step.Keys ?? new List<string>();
                if (keys.Count == 0) return (StepStatus.Failed, "keys step has no keys");
                if (step.Target is not null)
                {
                    var (found, detail, status) = ResolveOrHeal(skill, step, options, ctx);
                    if (found is null) return (status, detail);
                    _resolver.Focus(found, out _);
                }
                _input.PressKeys(keys);
                return (StepStatus.Ok, string.Join("+", keys));
            }

            case StepKind.Focus:
            {
                if (step.Target is null) return (StepStatus.Failed, "focus step has no target");
                var (found, detail, status) = ResolveOrHeal(skill, step, options, ctx);
                if (found is null) return (status, detail);
                return _resolver.Focus(found, out var why) ? (StepStatus.Ok, "focused") : (StepStatus.Failed, why);
            }

            case StepKind.Invoke:
            {
                if (step.Target is null) return (StepStatus.Failed, "invoke step has no target");
                var (found, detail, status) = ResolveOrHeal(skill, step, options, ctx);
                if (found is null) return (status, detail);
                return _resolver.Invoke(found, out var why) ? (StepStatus.Ok, "invoked") : (StepStatus.Failed, why);
            }

            case StepKind.SetText:
            {
                var (text, missing) = ParamBinder.Bind(step.Text, values);
                if (missing.Count > 0) return (StepStatus.Failed, $"no value given for parameter(s): {string.Join(", ", missing)}");
                if (step.Target is null) return (StepStatus.Failed, "type step has no target");
                var (found, detail, status) = ResolveOrHeal(skill, step, options, ctx);
                if (found is null) return (status, detail);
                if (_resolver.SetValue(found, text!, out var why)) return (StepStatus.Ok, $"typed {text!.Length} chars");
                if (!_resolver.Focus(found, out why)) return (StepStatus.Failed, why);
                _input.TypeText(text!);
                return (StepStatus.Ok, $"typed {text!.Length} chars as keystrokes");
            }

            case StepKind.Click:
            {
                if (step.Target is null) return (StepStatus.Failed, "click step has no target");
                var (found, detail, status) = ResolveOrHeal(skill, step, options, ctx);
                if (found is null) return (status, detail);
                if (found.Target.LastBounds is null) return (StepStatus.Failed, "target has no bounds to click");
                _input.Click(found.Target.LastBounds.CenterX, found.Target.LastBounds.CenterY);
                return (StepStatus.Ok, "clicked");
            }

            default:
                return (StepStatus.Failed, $"unknown step kind {step.Kind}");
        }
    }

    private (StepStatus Status, string Detail) ExecuteWait(Step step, int timeout, RunOptions options)
    {
        var wait = step.Wait ?? new WaitFor { Kind = WaitKind.Delay, Value = "0" };
        switch (wait.Kind)
        {
            case WaitKind.Delay:
                _clock.Sleep(int.TryParse(wait.Value, out var ms) ? ms : 0);
                return (StepStatus.Ok, "waited");
            case WaitKind.WindowPresent:
                return WaitUntil(() => _resolver.WindowPresent(wait.Value ?? ""), timeout, options)
                    ? (StepStatus.Ok, $"window \"{wait.Value}\" appeared")
                    : (StepStatus.Failed, $"window \"{wait.Value}\" did not appear within {timeout} ms");
            case WaitKind.ElementPresent:
                if (wait.Target is null) return (StepStatus.Failed, "element wait has no target");
                return WaitUntil(() => _resolver.IsPresent(wait.Target!), timeout, options)
                    ? (StepStatus.Ok, "element appeared")
                    : (StepStatus.Failed, $"{wait.Target!.Describe()} did not appear within {timeout} ms");
            case WaitKind.ElementGone:
                if (wait.Target is null) return (StepStatus.Failed, "element wait has no target");
                return WaitUntil(() => !_resolver.IsPresent(wait.Target!), timeout, options)
                    ? (StepStatus.Ok, "element went away")
                    : (StepStatus.Failed, $"{wait.Target!.Describe()} stayed on screen for {timeout} ms");
            default:
                return (StepStatus.Failed, $"unknown wait kind {wait.Kind}");
        }
    }

    /// <summary>Finds the step's control, and asks the healer only when it cannot.</summary>
    private (FoundElement? Element, string Detail, StepStatus Status) ResolveOrHeal(
        Skill skill, Step step, RunOptions options, Context ctx)
    {
        var wanted = step.Target!;
        var match = ElementMatcher.Choose(wanted, _resolver.Find(wanted));
        if (match.Status == MatchStatus.Unique && match.Element is not null)
            return (match.Element, match.Detail, StepStatus.Ok);

        var why = match.Status == MatchStatus.Ambiguous ? $"ambiguous target: {match.Detail}" : $"could not find {wanted.Describe()}: {match.Detail}";

        if (_healer is null)
        {
            if (options.AllowCoordinateFallback && wanted.LastBounds is not null)
                return (Synthetic(wanted), "coordinate fallback", StepStatus.Ok);
            return (null, why, StepStatus.Failed);
        }

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var broad = new ElementTarget { Process = wanted.Process };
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
            try { proposal = _healer.Propose(request); }
            catch (Exception ex) { proposal = null; why += $"; the healer failed: {ex.Message}"; }
            var latency = _clock.NowMs - started;

            var (decision, reason) = HealPolicy.Judge(step, wanted, proposal);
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

        if (options.AllowCoordinateFallback && wanted.LastBounds is not null)
            return (Synthetic(wanted), "coordinate fallback", StepStatus.Ok);

        return (null, $"{why}. The healer proposed twice and neither was usable.", StepStatus.Failed);
    }

    private static FoundElement Synthetic(ElementTarget target) => new(new ElementTarget
    {
        Name = target.Name,
        ControlType = target.ControlType,
        LastBounds = target.LastBounds,
    });

    private bool WaitUntil(Func<bool> condition, int timeoutMs, RunOptions options)
    {
        var start = _clock.NowMs;
        while (true)
        {
            if (condition()) return true;
            if (_clock.NowMs - start >= timeoutMs) return false;
            _clock.Sleep(options.PollMs);
        }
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
        public bool Healed { get; set; }
    }
}
