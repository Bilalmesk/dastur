using System.ComponentModel;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A skill whose program is not there has to say so. "could not launch notepad.exe: The system cannot find the file
/// specified" is the operating system talking to itself; the person needs to know the program is not on the machine, or
/// that it started and closed, or that it is not running at all - three different things a person fixes differently.
/// </summary>
public class MissingProgramTests
{
    private static (ReplayEngine Engine, FakeDesktop Desktop) Rig()
    {
        var desktop = new FakeDesktop();
        var resolver = new FakeResolver();
        return (new ReplayEngine(resolver, new FakeInput(), desktop, new FakeClock()), desktop);
    }

    private static Skill SkillWith(params Step[] steps) => new()
    {
        Name = "test",
        Steps = steps.Select((s, i) => { s.Index = i; return s; }).ToList(),
        Assertions = { new Assertion { Kind = AssertionKind.ProcessRunning, Value = "notepad" } },
    };

    [Fact]
    public void A_program_that_is_not_on_the_machine_says_so()
    {
        var (engine, desktop) = Rig();
        desktop.LaunchThrows = new Win32Exception(2, "The system cannot find the file specified");

        var result = engine.Run(SkillWith(new Step { Kind = StepKind.Launch, Text = "notepad.exe", WindowTitle = "notepad" }));

        Assert.False(result.Verified);
        Assert.Equal("notepad is not on this machine, so it could not be started", result.Reason);
        Assert.DoesNotContain("system cannot find", result.Reason!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_program_that_starts_and_closes_says_that_rather_than_waiting_out_the_clock()
    {
        var (engine, desktop) = Rig();
        desktop.LaunchQuitsImmediately = true;

        var result = engine.Run(SkillWith(new Step { Kind = StepKind.Launch, Text = "notepad.exe", WindowTitle = "notepad", TimeoutMs = 300 }));

        Assert.False(result.Verified);
        Assert.Equal("notepad started and then closed, so there was no window to wait for", result.Reason);
    }

    [Fact]
    public void A_window_waited_for_from_a_program_that_is_not_running_says_it_is_not_running()
    {
        var (engine, _) = Rig();

        var result = engine.Run(SkillWith(new Step
        {
            Kind = StepKind.Wait,
            Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "notepad" },
            TimeoutMs = 200,
        }));

        Assert.False(result.Verified);
        Assert.Contains("notepad is not running", result.Reason);
        Assert.Contains("open it", result.Reason);
    }

    [Fact]
    public void A_program_that_is_running_but_shows_no_window_still_says_how_long_it_waited()
    {
        var (engine, desktop) = Rig();
        desktop.Processes.Add("notepad");

        var result = engine.Run(SkillWith(new Step
        {
            Kind = StepKind.Wait,
            Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "notepad" },
            TimeoutMs = 200,
        }));

        Assert.False(result.Verified);
        Assert.Contains("was not on screen at any of the looks within 200 ms", result.Reason);
    }
}
