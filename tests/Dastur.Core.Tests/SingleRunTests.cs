using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// Two runs of the same skill at once is how a person ends up with two Notepads and half a sentence in each. The lease
/// is per skill and per library, it is released when the run ends, and it never stops a run that could go ahead.
/// </summary>
public class SingleRunTests
{
    private static string Root() => Path.Combine(Path.GetTempPath(), "dastur-lease-" + Guid.NewGuid().ToString("n")[..8]);

    [Fact]
    public void A_second_run_of_the_same_skill_stands_aside()
    {
        var root = Root();
        using var first = SingleRun.TryEnter(root, "notepad-note");
        using var second = SingleRun.TryEnter(root, "notepad-note");

        Assert.True(first.Held);
        Assert.False(second.Held);
    }

    [Fact]
    public void The_skill_lease_itself_is_per_skill_two_different_ones_both_take_their_own()
    {
        // Only about this lease: what stops two different skills driving one keyboard is ScreenLease, and its tests say
        // so. This one is here so a change to it cannot quietly make the per-skill guard library-wide.
        var root = Root();
        using var first = SingleRun.TryEnter(root, "notepad-note");
        using var other = SingleRun.TryEnter(root, "save-a-note");

        Assert.True(first.Held);
        Assert.True(other.Held);
    }

    [Fact]
    public void The_same_skill_in_another_library_is_not_the_same_run()
    {
        using var here = SingleRun.TryEnter(Root(), "notepad-note");
        using var there = SingleRun.TryEnter(Root(), "notepad-note");

        Assert.True(here.Held);
        Assert.True(there.Held);
    }

    [Fact]
    public void Letting_go_lets_the_next_run_in()
    {
        var root = Root();
        var first = SingleRun.TryEnter(root, "notepad-note");
        Assert.True(first.Held);
        first.Dispose();

        using var second = SingleRun.TryEnter(root, "notepad-note");
        Assert.True(second.Held);
    }

    [Fact]
    public void A_run_that_stood_aside_is_not_a_failure()
    {
        var busy = new RunResult { Busy = true, Reason = "\"notepad note\" is already running, so this one did not start" };

        Assert.Equal("busy", busy.Status);
        Assert.False(busy.Verified);
    }
}
