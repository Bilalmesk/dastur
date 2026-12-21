namespace Dastur.Core.History;

/// <summary>
/// What each step of a run cost, read from the record rather than measured again. A run that took twenty seconds is
/// not a slow app until the record shows which step it sat on, and a total on its own leaves a person guessing.
/// A step the run never reached has no time, and none is invented for it.
/// </summary>
public static class RunTiming
{
    /// <summary>Milliseconds per step index, only for the steps this run actually recorded.</summary>
    public static Dictionary<int, long> ByStep(RunRecord? run) =>
        run is null
            ? new Dictionary<int, long>()
            : run.Steps.GroupBy(s => s.Index).ToDictionary(g => g.Key, g => g.First().ElapsedMs);

    /// <summary>The step that took the longest, or null when the run recorded none.</summary>
    public static StepRecord? Slowest(RunRecord? run) =>
        run?.Steps is { Count: > 0 } steps
            ? steps.OrderByDescending(s => s.ElapsedMs).First()
            : null;

    /// <summary>
    /// True when one step is the reason a run was slow: it took at least a second and at least most of the run.
    /// A run spread evenly across ten steps is slow for a different reason than one step waiting on a window.
    /// </summary>
    public static bool OneStepDominates(RunRecord? run, long atLeastMs = 1000, double share = 0.7)
    {
        var slowest = Slowest(run);
        if (slowest is null || run is null || run.TotalMs <= 0) return false;
        return slowest.ElapsedMs >= atLeastMs && slowest.ElapsedMs >= run.TotalMs * share;
    }
}
