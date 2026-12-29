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
    public void A_wait_widens_only_when_nothing_suggests_a_window_is_coming()
    {
        // Two waits, both six seconds, both finding nothing. The difference is whether a program the skill launched is
        // running and has not drawn its window: while one is, the wait keeps looking every 25 ms, because a window that
        // appears and goes inside a tenth of a second is caught by a fast look and missed by a slow one. With nothing on
        // its way, fast looking has bought nothing and the wait widens.
        static (Skill Skill, FakeDesktop Desktop, FakeResolver Resolver) Rig(bool programRunning)
        {
            var resolver = new FakeResolver();
            var desktop = new FakeDesktop();
            var wait = new Step
            {
                Index = programRunning ? 1 : 0, Kind = StepKind.Wait, TimeoutMs = 6000,
                Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Untitled - Notepad" },
            };
            var skill = new Skill { Name = "wait", Steps = { wait } };
            // The skill that launched something has a program on its way; the one that launched nothing has not, and
            // that is the case where fast looking buys nothing.
            if (programRunning) skill.Steps.Insert(0, new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe" });
            // Either way notepad is on this machine: the wait knows the program is running, so its sentence carries the
            // count. What differs is whether the skill launched it, which is the only thing that says a window is coming.
            desktop.Processes.Add("notepad");
            return (skill, desktop, resolver);
        }

        var withProgram = Rig(programRunning: true);
        var running = new ReplayEngine(withProgram.Resolver, new FakeInput(), withProgram.Desktop, new FakeClock());
        var runningStep = running.Run(withProgram.Skill).Steps.Last();
        Assert.False(runningStep.Ok);
        var runningChecks = int.Parse(System.Text.RegularExpressions.Regex.Match(runningStep.Detail, @"\((\d+) check").Groups[1].Value);
        // Five seconds of looking every 25 ms is the price of catching a window that blinks, and it is worth it: the
        // saving that came from widening early was saved on the second the window was most likely to appear.
        Assert.InRange(runningChecks, 180, 240);

        var withoutProgram = Rig(programRunning: false);
        var idle = new ReplayEngine(withoutProgram.Resolver, new FakeInput(), withoutProgram.Desktop, new FakeClock());
        var idleStep = idle.Run(withoutProgram.Skill).Steps.Last();
        Assert.False(idleStep.Ok);
        var idleChecks = int.Parse(System.Text.RegularExpressions.Regex.Match(idleStep.Detail, @"\((\d+) check").Groups[1].Value);
        Assert.True(idleChecks < runningChecks, $"a wait with nothing coming asked {idleChecks} times and one with a program starting asked {runningChecks}");
        Assert.Contains("was not on screen at any of the looks within 6000 ms", idleStep.Detail);
        Assert.Contains("up to 250 ms apart", idleStep.Detail);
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
