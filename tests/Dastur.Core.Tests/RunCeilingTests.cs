using Dastur.Core.History;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The ceiling that turns a run which will never finish into a sentence a person can read. A run stuck on a window
/// the skill did not expect used to write nothing at all, and the shelf went on showing the last run that worked.
/// </summary>
public class RunCeilingTests
{
    [Fact]
    public void A_run_that_finishes_comes_back_exactly_as_it_was()
    {
        var done = new RunResult { Verified = true, TotalMs = 245 };

        var result = RunCeiling.Run(() => done, 5_000);

        Assert.Same(done, result);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public void A_run_that_never_finishes_is_ended_and_says_what_it_was_on_and_what_was_open()
    {
        var stopAsked = false;
        var started = Environment.TickCount64;

        var result = RunCeiling.Run(
            () => { Thread.Sleep(10_000); return new RunResult { Verified = true }; },
            ceilingMs: 300,
            lastStep: () => "step 2 (type the note)",
            windowsOpen: () => new[] { "Notepad", "Dastur" },
            stopWhenPossible: () => stopAsked = true);

        Assert.True(result.TimedOut);
        Assert.False(result.Verified);
        Assert.Equal(300, result.TotalMs);
        Assert.True(stopAsked, "the run has to be asked to stop at its next step, or it keeps driving the screen");
        Assert.Contains("stopped responding after under a second", result.Reason);
        Assert.Contains("after step 2 (type the note) finished", result.Reason);
        Assert.Contains("Notepad and Dastur were open at the time", result.Reason);
        Assert.True(Environment.TickCount64 - started < 5_000, "the ceiling did not actually cut the wait short");
    }

    [Fact]
    public void The_windows_are_named_the_way_a_person_would_name_them()
    {
        // The runner's own helper window is called "C:\\ProgramData\\GitHub\\HostedComputeAgent\\hosted-compute-agent",
        // and a reason that says that names a folder rather than the thing the person was looking at. Long names are
        // cut, duplicates go, and a short list is enough to recognise the screen.
        var result = RunCeiling.Run(
            () => { Thread.Sleep(5_000); return new RunResult(); },
            ceilingMs: 150,
            windowsOpen: () => new[]
            {
                "Notepad",
                "C:\\ProgramData\\GitHub\\HostedComputeAgent\\hosted-compute-agent",
                "notepad",
                "Dastur",
                "Terminal",
                "Calculator",
                "Slack",
            });

        Assert.Contains("Notepad", result.Reason);
        Assert.Contains("Dastur", result.Reason);
        Assert.DoesNotContain("hosted-compute-agent", result.Reason);
        Assert.DoesNotContain("ProgramData", result.Reason);
        Assert.DoesNotContain("Slack", result.Reason);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(result.Reason, "Notepad"));
    }

    [Fact]
    public void A_run_that_never_finishes_its_first_step_says_that_instead_of_naming_a_step()
    {
        var result = RunCeiling.Run(() => { Thread.Sleep(5_000); return new RunResult(); }, 200);

        Assert.True(result.TimedOut);
        Assert.Contains("before it finished its first step", result.Reason);
        Assert.DoesNotContain("finished, so", result.Reason);
    }

    [Fact]
    public void A_run_that_throws_is_a_failure_with_its_reason_not_a_silent_zero()
    {
        var result = RunCeiling.Run(() => throw new InvalidOperationException("the window went away"), 5_000);

        Assert.False(result.Verified);
        Assert.True(result.TimedOut);
        Assert.Contains("the window went away", result.Reason);
    }

    [Fact]
    public void The_default_ceiling_leaves_a_slow_model_run_room()
    {
        // The slowest measured run that had to ask a model for its words was 66,694 ms (a 3B model on the Windows
        // runner). The ceiling is not a speed limit, so it sits well above that rather than near it.
        Assert.True(RunCeiling.DefaultMs >= 4 * 66_694,
            $"the ceiling is {RunCeiling.DefaultMs} ms, which is too close to the measured 66,694 ms run");
    }

    [Fact]
    public void A_run_ended_by_the_ceiling_is_written_down_as_a_failure_with_its_reason()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-ceiling-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var history = new SkillHistory(root);
            var skill = new Skill { Id = "save-a-note-1", Name = "save a note" };

            var result = RunCeiling.Run(() => { Thread.Sleep(5_000); return new RunResult(); }, 150,
                lastStep: () => "step 1 (type the note)");
            history.Append(skill, result, DateTimeOffset.UtcNow, "a Windows PC", trigger: "hotkey");

            var read = Assert.Single(history.Read(skill.Id));
            Assert.Equal("failed", read.Status);
            Assert.True(read.TimedOut);
            Assert.Equal("hotkey", read.Trigger);
            Assert.Contains("stopped responding", read.Reason);
            Assert.Contains("step 1 (type the note)", read.Reason);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
