using Xunit;
using Dastur.Core.Model;
using Dastur.Core.Replay;

namespace Dastur.Core.Tests;

/// <summary>
/// A failure reason belongs to the step that produced it. A step that failed and was then run another way - the position
/// fallback, or a heal - used to leave its reason in the run, and a later step's failure inherited it. The person would
/// then read a sentence about a control that had already been dealt with, describing something that was no longer true,
/// and the sentence itself was well formed: no rendering check could ever have caught it.
/// </summary>
public class ReasonOwnershipTests
{
    private static Skill TwoSteps() => new()
    {
        Name = "two steps",
        Steps =
        {
            // The program the skill launches, so the wait below has a program to ask about: a wait names a window, and
            // the app asks whether the program it launched is running - not whether a process called "a-window-that-
            // never-comes" exists, which was the false sentence.
            new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe", WindowTitle = "notepad", TimeoutMs = 1000 },
            // Fails to be found, and is then run at the position it was recorded at, which is a success.
            new Step
            {
                Index = 1, Kind = StepKind.Click, WindowTitle = "notepad", TimeoutMs = 1000,
                Target = new ElementTarget
                {
                    Name = "Save",
                    LastBounds = new Bounds { X = 10, Y = 10, Width = 40, Height = 20 },
                },
            },
            // Then a window that never comes - a real window title, because a fixture named after the thing being
            // checked ("a-window-that-never-comes") is a fixture written to fit the code rather than the world.
            new Step
            {
                Index = 2, Kind = StepKind.Wait, TimeoutMs = 2000,
                Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Untitled - Notepad" },
            },
        },
        Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Untitled - Notepad" } },
    };

    [Fact]
    public void A_reason_does_not_survive_the_step_that_made_it()
    {
        var desktop = new FakeDesktop();
        // The skill launches notepad and the fake starts it, so the program is running and this is the window failure
        // and not the program one.
        var resolver = new FakeResolver();
        // The first step's window is on screen and its control is not found, so the policy says to look again and the
        // step is run at its recorded position: a success, which is what makes this a test of what is left behind.
        resolver.Windows.Add("notepad");
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop, new FakeClock());

        var result = engine.Run(TwoSteps(), new Dictionary<string, string>(), new RunOptions { AllowCoordinateFallback = true });

        Assert.False(result.Verified);
        Assert.Equal("window-not-present", result.ReasonCode);
        Assert.NotEqual("control-not-visible", result.ReasonCode);
        Assert.Equal("Untitled - Notepad", result.ReasonInfo?.Window);
    }

    /// <summary>
    /// The other half: a step that found nothing and was then run at its recorded position has not failed, so a later
    /// assertion failure must not inherit its reason. Without that, the person is told about a control that was handled.
    /// </summary>
    [Fact]
    public void A_step_that_was_run_another_way_leaves_no_reason_behind()
    {
        var desktop = new FakeDesktop();
        var resolver = new FakeResolver();
        resolver.Windows.Add("notepad");
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop, new FakeClock());
        var skill = new Skill
        {
            Name = "one step and an assertion",
            Steps =
            {
                new Step
                {
                    Index = 0, Kind = StepKind.Click, WindowTitle = "notepad", TimeoutMs = 1000,
                    Target = new ElementTarget
                    {
                        Name = "Save",
                        LastBounds = new Bounds { X = 10, Y = 10, Width = 40, Height = 20 },
                    },
                },
            },
            Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "a window that is not there" } },
        };

        var result = engine.Run(skill, new Dictionary<string, string>(), new RunOptions { AllowCoordinateFallback = true });

        Assert.False(result.Verified);
        // The step left no reason behind: it ran by position, which is what the fallback is for. The reason on this run is
        // the check's - a failed assertion now says which kind of check it was and what it wanted - and that is the point:
        // the only failure here is the check, so the check is what the run names.
        Assert.Equal(FailureCodes.AssertionWindow, result.ReasonCode);
        Assert.Equal("a window that is not there", result.ReasonInfo?.Wanted);
        Assert.NotEqual("control-not-visible", result.ReasonCode);
    }

    [Fact]
    public void The_step_that_failed_says_which_window_it_waited_for()
    {
        var desktop = new FakeDesktop();
        var resolver = new FakeResolver();
        resolver.Windows.Add("notepad");
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop, new FakeClock());

        var result = engine.Run(TwoSteps(), new Dictionary<string, string>(), new RunOptions { AllowCoordinateFallback = true });

        Assert.Equal(2, result.FailedStep);
        Assert.Equal(2000, result.ReasonInfo?.WaitMs);
    }
}
