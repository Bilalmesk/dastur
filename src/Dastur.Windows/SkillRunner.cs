using Dastur.Core.Healing;
using Dastur.Core.History;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Replay;

namespace Dastur.Windows;

/// <summary>
/// Runs one skill the same way whatever asked for it: a person at the window, a chord, or Windows' scheduler.
/// The history says which, so a run from the app is never recorded as though a person did it by hand.
/// </summary>
public sealed class SkillRunner
{
    private readonly SkillLibrary _library;

    public SkillRunner(SkillLibrary library) => _library = library;

    public RunResult Run(Skill skill, IReadOnlyDictionary<string, string>? values = null, string trigger = "app",
        IHealer? healer = null, bool evidence = false, Action<StepOutcome>? onStep = null, Func<bool>? shouldStop = null,
        Action<int, string?>? onWaiting = null,
        int ceilingMs = RunCeiling.DefaultMs, bool allowCoordinates = false)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var parameter in skill.Parameters)
            parameters[parameter.Name] = values?.TryGetValue(parameter.Name, out var given) == true ? given : parameter.Sample;

        // Two of the same run at once is how a person ends up with two Notepads and half a sentence in each: a hotkey
        // pressed twice, or a schedule firing while they are already running it. The second one says so and touches
        // nothing rather than racing the first.
        using var lease = SingleRun.TryEnter(_library.Root, skill.Id);
        if (!lease.Held)
            return new RunResult
            {
                Busy = true,
                Reason = $"\"{skill.Name}\" is already running, so this one did not start",
            };

        // And one run at a time for the whole library: two different skills at once are two runs driving one keyboard
        // and one focus, and whichever window is in front gets both. A refused run names the skill that is going, and
        // a run is only refused when that name is known.
        using var screen = ScreenLease.TryEnter(_library.Root, skill.Id, skill.Name);
        if (!screen.Held && screen.HeldBy.Length > 0)
            return new RunResult
            {
                Busy = true,
                Reason = $"\"{screen.HeldBy}\" is already running, so this one did not start",
            };

        var startedAt = DateTimeOffset.UtcNow;
        var history = new SkillHistory(Path.Combine(_library.Root, "history"));

        // A run that has been given up on does not get to write a second record when the thread it was left on
        // finally comes back: what happened to the person is the record below, and two records would read as two runs.
        var timedOut = false;
        var lastStep = "";
        using var recorder = new LibraryRecorder(history, Path.Combine(_library.Root, "runs"), startedAt, trigger,
            () => !timedOut);
        using var resolver = new UiaResolver();
        var desktop = new WinDesktop();
        // Before anything is touched: does this run have the window it is about to need? Every trigger comes through
        // here - the window's button, a hotkey, Windows' scheduler - so a skill whose window is not open says so at the
        // door instead of failing at its first acting step after a timeout.
        var refused = Dastur.Core.Replay.Preflight.Stop(skill, resolver, desktop);
        if (refused is not null)
        {
            history.Append(skill, refused, startedAt, Environment.MachineName, null, null, trigger);
            return refused;
        }
        var engine = new ReplayEngine(resolver, new WinInput(), desktop, null, healer,
            evidence || healer is not null ? new ScreenCapture() : null, recorder);

        var result = RunCeiling.Run(
            () => engine.Run(skill, parameters, new RunOptions
            {
                CaptureEvidence = evidence,
                // Only when a person pressed the button on the step that stopped, or passed --allow-coordinates: a click
                // at a recorded position is how a run touches the wrong thing and still says it worked.
                AllowCoordinateFallback = allowCoordinates,
                ShouldStop = () => timedOut || shouldStop?.Invoke() == true,
                OnStep = step =>
                {
                    lastStep = $"step {step.Index + 1} ({step.Step})";
                    onStep?.Invoke(step);
                },
                OnWaiting = (index, window) => onWaiting?.Invoke(index, window),
            }),
            ceilingMs,
            () => lastStep.Length > 0 ? lastStep : null,
            OpenWindows.Names,
            () => timedOut = true);

        if (result.TimedOut)
            history.Append(skill, result, startedAt, Environment.MachineName, null, null, trigger);

        return result;
    }
}
