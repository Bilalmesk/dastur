using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A wait records how it went: how many times it asked and how long the slowest ask took. Without that, a run that
/// took twenty seconds waiting for a window cannot be told apart from one where asking was itself the slow part, and
/// that is the difference between the app being slow and the program it opened being slow.
/// </summary>
public class WaitRecordTests
{
    private static (ReplayEngine Engine, FakeResolver Resolver, FakeClock Clock) Rig()
    {
        var resolver = new FakeResolver();
        resolver.Windows.Add("Notepad");
        var clock = new FakeClock();
        var desktop = new FakeDesktop();
        // Notepad is running; these tests are about a window that does not appear, not about a program that is absent.
        desktop.Processes.Add("Notepad");
        return (new ReplayEngine(resolver, new FakeInput(), desktop, clock), resolver, clock);
    }

    private static Skill Waiting(int timeoutMs = 5000) => new()
    {
        Name = "wait for the note",
        Steps = { new Step { Index = 0, Kind = StepKind.Wait, TimeoutMs = timeoutMs,
            Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Notepad" } } },
        Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" } },
    };

    [Fact]
    public void A_wait_that_had_to_poll_says_how_many_times_it_asked()
    {
        var (engine, resolver, clock) = Rig();
        resolver.WindowAppearsOnCheck = 3;

        var result = engine.Run(Waiting());

        Assert.True(result.Verified);
        var step = Assert.Single(result.Steps);
        Assert.Contains("appeared after 50 ms", step.Detail);
        Assert.Contains("3 checks", step.Detail);
        Assert.Contains("the longest taking", step.Detail);
        Assert.Equal(new[] { 25, 25 }, clock.Sleeps);
    }

    [Fact]
    public void A_wait_that_ran_out_of_time_says_so_with_the_same_numbers()
    {
        var (engine, resolver, _) = Rig();
        resolver.Windows.Clear();

        var result = engine.Run(Waiting(timeoutMs: 100));

        Assert.False(result.Verified);
        var step = Assert.Single(result.Steps);
        Assert.False(step.Ok);
        Assert.Contains("did not appear", step.Detail);
        Assert.Contains("did not appear within 100 ms", step.Detail);
        Assert.Contains("checks", step.Detail);
    }
}
