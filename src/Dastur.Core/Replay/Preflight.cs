using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>
/// What a run needs before its first step, asked before anything is touched.
///
/// The sentence this program is built on is that it can name the condition about to break the run instead of
/// discovering it afterwards. A skill whose window is not open is that condition at its plainest: every acting step
/// carries the window it acts on, and the skill either starts that program itself or it does not. So the run can say so
/// at the start, rather than failing at step four after a timeout with a sentence about a control that was never the
/// problem.
///
/// It can only ever stop a run earlier than it would have failed on its own. It never decides that a run will work: a
/// window that is open may still hold none of the controls the skill wants, and that is the run's own business.
/// </summary>
public static class Preflight
{
    /// <summary>
    /// The refusal as a run result, or null when there is nothing to say. A refusal is not a run: it has no steps, no
    /// timing worth reading and nothing typed anywhere, and it says which window it was waiting for. It is the same
    /// shape a failed run has, because the window, the history and the tray all read runs and nothing else.
    /// </summary>
    public static RunResult? Stop(Skill skill, IElementResolver resolver, IDesktop desktop)
    {
        var verdict = Check(skill, resolver, desktop);
        if (verdict.Ok) return null;
        return new RunResult
        {
            FailedAt = "the window this skill needs",
            Reason = verdict.Detail,
            ReasonCode = verdict.Code,
            ReasonInfo = new FailureReason
            {
                Code = verdict.Code!,
                Window = verdict.Window ?? "",
                Control = verdict.Program ?? "",
            },
            Steps = new List<StepOutcome>(),
        };
    }

    public sealed record Verdict(bool Ok, string? Code, string? Detail, string? Window, string? Program)
    {
        public static readonly Verdict Good = new(true, null, null, null, null);
    }

    /// <summary>
    /// The first step that acts, and whether the world holds what it needs. A launch step is the run's own way of making
    /// the window and a wait step is its own way of giving the world time, so either one ends the question: from there
    /// what is on the screen is the run's business.
    /// </summary>
    public static Verdict Check(Skill skill, IElementResolver resolver, IDesktop desktop)
    {
        // What the engine can see, it sees: a launch step is the only way it knows a skill starts a program. What it
        // cannot see is everything else that starts one - a chord that opens a shell, a click on an icon, a document
        // that opens its own program - so a refusal says "appears to" unless the skill holds nothing of that kind at
        // all. A preflight that is wrong about a skill that would have worked is worse than no preflight, because it
        // teaches people to ignore it.
        var certain = !skill.Steps.Any(s => s.Kind is StepKind.Launch or StepKind.Keys or StepKind.Invoke or StepKind.Click);

        foreach (var step in skill.Steps.OrderBy(s => s.Index))
        {
            if (step.Kind is StepKind.Launch or StepKind.Wait) return Verdict.Good;

            var window = step.WindowTitle;
            var program = step.Target?.Process;
            if (!string.IsNullOrWhiteSpace(window) && !resolver.WindowPresent(window!))
                return new Verdict(false, FailureCodes.WindowNotPresent,
                    $"this skill needs the window \"{window}\" and nothing in it " +
                    (certain ? "opens" : "appears to open") + " that window, so it was not run",
                    window, program);
            if (!string.IsNullOrWhiteSpace(program) && !desktop.ProcessRunning(program!))
                return new Verdict(false, FailureCodes.ProgramNotRunning,
                    $"this skill needs {program} to be running and nothing in it " +
                    (certain ? "starts" : "appears to start") + $" {program}, so it was not run",
                    window, program);
            // The first step that acts has what it needs. Whether the next one will is not knowable from here.
            return Verdict.Good;
        }
        return Verdict.Good;
    }
}
