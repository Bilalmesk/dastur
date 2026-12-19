using Dastur.Core.Targeting;
using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>
/// Replays a skill step by step and only reports success when every step ran and every assertion held.
/// There is no path through this class that returns Verified after a failure: the result is a record,
/// not a summary, and the caller cannot get one without the assertions having been evaluated.
/// </summary>
public sealed class ReplayEngine
{
    private readonly IElementResolver _resolver;
    private readonly IInputSink _input;
    private readonly IDesktop _desktop;
    private readonly IClock _clock;

    public ReplayEngine(IElementResolver resolver, IInputSink input, IDesktop desktop, IClock? clock = null)
    {
        _resolver = resolver;
        _input = input;
        _desktop = desktop;
        _clock = clock ?? new SystemClock();
    }

    public RunResult Run(Skill skill, IReadOnlyDictionary<string, string>? values = null, RunOptions? options = null)
    {
        options ??= new RunOptions();
        values ??= DefaultValues(skill);
        var outcomes = new List<StepOutcome>();
        var start = _clock.NowMs;

        foreach (var step in skill.Steps)
        {
            var stepStart = _clock.NowMs;
            var (ok, detail) = Execute(step, values, options);
            outcomes.Add(new StepOutcome
            {
                Index = step.Index,
                Step = step.Describe(),
                Ok = ok,
                ElapsedMs = _clock.NowMs - stepStart,
                Detail = detail,
            });
            if (!ok)
            {
                return new RunResult
                {
                    Verified = false,
                    FailedStep = step.Index,
                    FailedAt = step.Describe(),
                    Reason = detail,
                    TotalMs = _clock.NowMs - start,
                    Steps = outcomes,
                };
            }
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
        return new RunResult
        {
            Verified = failed is null,
            FailedAt = failed?.Assertion,
            Reason = failed?.Detail,
            TotalMs = _clock.NowMs - start,
            Steps = outcomes,
            Assertions = assertionOutcomes,
        };
    }

    private (bool Ok, string Detail) Execute(Step step, IReadOnlyDictionary<string, string> values, RunOptions options)
    {
        var timeout = step.TimeoutMs > 0 ? step.TimeoutMs : options.DefaultTimeoutMs;

        switch (step.Kind)
        {
            case StepKind.Launch:
                if (string.IsNullOrEmpty(step.Text)) return (false, "launch step has no process");
                try { _desktop.Launch(step.Text!); }
                catch (Exception ex) { return (false, $"could not launch {step.Text}: {ex.Message}"); }
                if (!string.IsNullOrEmpty(step.WindowTitle) && !WaitUntil(() => _resolver.WindowPresent(step.WindowTitle!), timeout, options))
                    return (false, $"launched {step.Text} but no window matching \"{step.WindowTitle}\" appeared within {timeout} ms");
                return (true, "launched");

            case StepKind.Wait:
                return ExecuteWait(step, timeout, options);

            case StepKind.Keys:
            {
                var keys = step.Keys ?? new List<string>();
                if (keys.Count == 0) return (false, "keys step has no keys");
                if (step.Target is not null)
                {
                    var (found, detail) = Resolve(step.Target, options);
                    if (found is null) return (false, detail);
                    _resolver.Focus(found, out _);
                }
                _input.PressKeys(keys);
                return (true, string.Join("+", keys));
            }

            case StepKind.Focus:
            {
                if (step.Target is null) return (false, "focus step has no target");
                var (found, detail) = Resolve(step.Target, options);
                if (found is null) return (false, detail);
                return _resolver.Focus(found, out var why) ? (true, "focused") : (false, why);
            }

            case StepKind.Invoke:
            {
                if (step.Target is null) return (false, "invoke step has no target");
                var (found, detail) = Resolve(step.Target, options);
                if (found is null) return (false, detail);
                return _resolver.Invoke(found, out var why) ? (true, "invoked") : (false, why);
            }

            case StepKind.SetText:
            {
                var (text, missing) = ParamBinder.Bind(step.Text, values);
                if (missing.Count > 0) return (false, $"no value given for parameter(s): {string.Join(", ", missing)}");
                if (step.Target is null) return (false, "type step has no target");
                var (found, detail) = Resolve(step.Target, options);
                if (found is null) return (false, detail);
                if (_resolver.SetValue(found, text!, out var why)) return (true, $"typed {text!.Length} chars");
                if (!_resolver.Focus(found, out why)) return (false, why);
                _input.TypeText(text!);
                return (true, $"typed {text!.Length} chars as keystrokes");
            }

            case StepKind.Click:
            {
                if (step.Target is null) return (false, "click step has no target");
                var (found, detail) = Resolve(step.Target, options);
                if (found is null) return (false, detail);
                if (found.Target.LastBounds is null) return (false, "target has no bounds to click");
                _input.Click(found.Target.LastBounds.CenterX, found.Target.LastBounds.CenterY);
                return (true, "clicked");
            }

            default:
                return (false, $"unknown step kind {step.Kind}");
        }
    }

    private (bool Ok, string Detail) ExecuteWait(Step step, int timeout, RunOptions options)
    {
        var wait = step.Wait ?? new WaitFor { Kind = WaitKind.Delay, Value = "0" };
        switch (wait.Kind)
        {
            case WaitKind.Delay:
                _clock.Sleep(int.TryParse(wait.Value, out var ms) ? ms : 0);
                return (true, "waited");
            case WaitKind.WindowPresent:
                return WaitUntil(() => _resolver.WindowPresent(wait.Value ?? ""), timeout, options)
                    ? (true, $"window \"{wait.Value}\" appeared")
                    : (false, $"window \"{wait.Value}\" did not appear within {timeout} ms");
            case WaitKind.ElementPresent:
                if (wait.Target is null) return (false, "element wait has no target");
                return WaitUntil(() => _resolver.IsPresent(wait.Target!), timeout, options)
                    ? (true, "element appeared")
                    : (false, $"{wait.Target!.Describe()} did not appear within {timeout} ms");
            case WaitKind.ElementGone:
                if (wait.Target is null) return (false, "element wait has no target");
                return WaitUntil(() => !_resolver.IsPresent(wait.Target!), timeout, options)
                    ? (true, "element went away")
                    : (false, $"{wait.Target!.Describe()} stayed on screen for {timeout} ms");
            default:
                return (false, $"unknown wait kind {wait.Kind}");
        }
    }

    private (FoundElement? Element, string Detail) Resolve(ElementTarget target, RunOptions options)
    {
        var candidates = _resolver.Find(target);
        var match = ElementMatcher.Choose(target, candidates);
        if (match.Status == MatchStatus.Unique && match.Element is not null)
            return (match.Element, match.Detail);

        if (match.Status == MatchStatus.Ambiguous)
            return (null, $"ambiguous target: {match.Detail}");

        if (options.AllowCoordinateFallback && target.LastBounds is not null)
        {
            var synthetic = new FoundElement(new ElementTarget
            {
                Name = target.Name,
                ControlType = target.ControlType,
                LastBounds = target.LastBounds,
            });
            return (synthetic, "coordinate fallback");
        }

        return (null, $"could not find {target.Describe()}: {match.Detail}");
    }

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

    public static Dictionary<string, string> DefaultValues(Skill skill) =>
        skill.Parameters.ToDictionary(p => p.Name, p => p.Sample);
}
