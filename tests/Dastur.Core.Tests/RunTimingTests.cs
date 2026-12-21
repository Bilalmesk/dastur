using Xunit;
using Dastur.Core.History;

namespace Dastur.Core.Tests;

/// <summary>
/// The per-step times a person reads in the panel come straight from the run record. What matters is that they are
/// the run's own numbers: a step the run never reached has none, and the slow step is named only when it really is
/// what made the run slow.
/// </summary>
public class RunTimingTests
{
    private static RunRecord Run(long totalMs, params (int Index, long Ms)[] steps) => new()
    {
        TotalMs = totalMs,
        Steps = steps.Select(s => new StepRecord { Index = s.Index, ElapsedMs = s.Ms, Ok = true }).ToList(),
    };

    [Fact]
    public void A_step_the_run_never_reached_has_no_time()
    {
        var byStep = RunTiming.ByStep(Run(1200, (0, 100), (1, 1100)));

        Assert.Equal(100, byStep[0]);
        Assert.Equal(1100, byStep[1]);
        Assert.False(byStep.ContainsKey(2));
        Assert.Empty(RunTiming.ByStep(null));
    }

    [Fact]
    public void The_slowest_step_is_the_one_that_ate_the_run()
    {
        var run = Run(20277, (0, 40), (1, 19800), (2, 300));

        Assert.Equal(1, RunTiming.Slowest(run)!.Index);
        Assert.True(RunTiming.OneStepDominates(run));
    }

    [Fact]
    public void A_run_spread_evenly_across_steps_is_not_blamed_on_one_of_them()
    {
        var run = Run(2000, (0, 500), (1, 500), (2, 500), (3, 500));

        Assert.False(RunTiming.OneStepDominates(run));
        Assert.False(RunTiming.OneStepDominates(Run(300, (0, 300))));
        Assert.False(RunTiming.OneStepDominates(null));
    }
}
