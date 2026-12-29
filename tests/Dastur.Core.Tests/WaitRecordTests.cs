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
        Assert.Contains("was not on screen at any of the", step.Detail);
        Assert.Contains("was not on screen at any of the looks within 100 ms", step.Detail);
        Assert.Contains("checks", step.Detail);
    }
}

/// <summary>
/// A wait that lasts seconds must not ask the screen thousands of times. A window that is coming almost always comes
/// within the first second, so the first second is asked about often and the rest rarely: the window still appears at
/// the same moment, and the cost of noticing it falls by an order of magnitude.
/// </summary>
public class WaitBackoffTests
{
    [Fact]
    public void A_six_second_wait_asks_the_screen_far_fewer_times_than_a_fixed_poll_would()
    {
        var resolver = new FakeResolver();
        var clock = new FakeClock();
        var desktop = new FakeDesktop();
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop, clock);
        var skill = new Skill
        {
            Name = "wait",
            Steps =
            {
                new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe" },
                new Step
                {
                    Index = 1, Kind = StepKind.Wait, TimeoutMs = 6000,
                    Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Untitled - Notepad" },
                },
            },
        };

        var result = engine.Run(skill);

        var step = result.Steps.Last();
        Assert.False(step.Ok);
        // A fixed 25 ms poll over six seconds is 240 checks. Forty of those buy a 25 ms first second; after that the
        // screen is asked every 100 ms and then every 250 ms, so the same six seconds costs under a third as much.
        var checks = int.Parse(System.Text.RegularExpressions.Regex.Match(step.Detail, @"\((\d+) check").Groups[1].Value);
        Assert.True(checks < 120, $"a six-second wait asked {checks} times: {step.Detail}");
        Assert.Contains("was not on screen at any of the looks within 6000 ms", step.Detail);
        // A wait that backed off says so, because a window that came and went between two looks is not a window that
        // never appeared, and the record has to let a reader tell the two apart.
        Assert.Contains("up to 250 ms apart", step.Detail);

        // And the waits it chose are the shape asked for: often inside the first second, rarely after five.
        Assert.Contains(25, clock.Sleeps);
        Assert.Contains(100, clock.Sleeps);
        Assert.Contains(250, clock.Sleeps);
        Assert.DoesNotContain(clock.Sleeps, ms => ms is not (25 or 100 or 250));
    }

    [Fact]
    public void A_window_that_appears_at_once_is_still_seen_at_once()
    {
        var resolver = new FakeResolver();
        resolver.Windows.Add("Untitled - Notepad");
        var clock = new FakeClock();
        var engine = new ReplayEngine(resolver, new FakeInput(), new FakeDesktop(), clock);
        var skill = new Skill
        {
            Name = "wait",
            Steps =
            {
                new Step
                {
                    Index = 0, Kind = StepKind.Wait, TimeoutMs = 6000,
                    Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Untitled - Notepad" },
                },
            },
        };

        var result = engine.Run(skill);

        var step = Assert.Single(result.Steps);
        Assert.True(step.Ok, step.Detail);
        Assert.Contains("appeared after 0 ms (1 check", step.Detail);
        Assert.Empty(clock.Sleeps);
    }
}
