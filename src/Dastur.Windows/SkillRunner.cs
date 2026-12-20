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
        IHealer? healer = null, bool evidence = false, Action<StepOutcome>? onStep = null, Func<bool>? shouldStop = null)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var parameter in skill.Parameters)
            parameters[parameter.Name] = values?.TryGetValue(parameter.Name, out var given) == true ? given : parameter.Sample;

        var history = new SkillHistory(Path.Combine(_library.Root, "history"));
        using var recorder = new LibraryRecorder(history, Path.Combine(_library.Root, "runs"), null, trigger);
        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop(), null, healer,
            evidence || healer is not null ? new ScreenCapture() : null, recorder);

        return engine.Run(skill, parameters, new RunOptions
        {
            CaptureEvidence = evidence, OnStep = onStep, ShouldStop = shouldStop,
        });
    }
}
