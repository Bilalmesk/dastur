using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A run that cannot reach its first control says so before it touches anything.
///
/// The case: a skill that acts on Notepad, taught on a machine where Notepad was open, replayed on a machine where it
/// is not. Before this, the run started, found nothing at its first acting step, and failed there - after the step's
/// timeout, with a sentence about a control. The window was the condition, and the run knew it before step one.
/// </summary>
public class PreflightTests
{
    private static Skill NoteSkill(params Step[] steps)
    {
        var skill = new Skill { Id = "note", Name = "a note" };
        foreach (var step in steps) skill.Steps.Add(step);
        return skill;
    }

    private static Step Typing() => new()
    {
        Index = 0,
        Kind = StepKind.SetText,
        Text = "hello",
        WindowTitle = "Untitled - Notepad",
        Target = new ElementTarget { Process = "notepad", ControlType = "Document", Name = "Text Editor" },
    };

    [Fact]
    public void A_run_whose_window_is_not_open_stops_before_its_first_step_and_says_which_window()
    {
        var resolver = new FakeResolver();                 // no windows at all
        var desktop = new FakeDesktop();
        var input = new FakeInput();
        var skill = NoteSkill(Typing());

        var result = Preflight.Stop(skill, resolver, desktop);

        Assert.NotNull(result);
        Assert.False(result!.Verified);
        Assert.Equal(FailureCodes.WindowNotPresent, result.ReasonCode);
        Assert.Contains("Untitled - Notepad", result.Reason);
        // A skill of typing steps holds nothing that could open a window by another route, so the refusal is certain.
        Assert.Contains("nothing in it opens that window", result.Reason);
        Assert.Equal("the window this skill needs", result.FailedAt);
        // And nothing ran: no step outcome, and nothing typed anywhere.
        Assert.Empty(result.Steps);
        Assert.Empty(input.Typed);
    }

    [Fact]
    public void The_same_skill_runs_when_its_window_is_open()
    {
        var resolver = new FakeResolver();
        resolver.Windows.Add("Untitled - Notepad");
        resolver.Elements.Add(new ElementTarget
        {
            Process = "notepad", ControlType = "Document", Name = "Text Editor", AutomationId = "15",
        });
        var desktop = new FakeDesktop();
        desktop.Processes.Add("notepad");
        var skill = NoteSkill(Typing());
        skill.Assertions.Add(new Assertion { Kind = AssertionKind.FileExists, Value = "note.txt" });
        desktop.Files.Add("note.txt");

        var refusal = Preflight.Stop(skill, resolver, desktop);

        // Nothing to say: the window the first acting step needs is on the screen, so the run is the run's business.
        Assert.Null(refusal);
        var result = new ReplayEngine(resolver, new FakeInput(), desktop).Run(skill);
        Assert.Single(result.Steps);
        Assert.True(result.Steps[0].Ok);
    }

    [Fact]
    public void A_skill_that_starts_the_program_itself_is_not_held_back_by_the_window_being_closed()
    {
        var resolver = new FakeResolver();
        resolver.Windows.Add("Untitled - Notepad");         // the window arrives once the launch step runs
        resolver.Elements.Add(new ElementTarget
        {
            Process = "notepad", ControlType = "Document", Name = "Text Editor", AutomationId = "15",
        });
        var desktop = new FakeDesktop();
        var launch = new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad", WindowTitle = "Untitled - Notepad" };
        var type = Typing();
        type.Index = 1;
        var skill = NoteSkill(launch, type);

        Assert.Null(Preflight.Stop(skill, resolver, desktop));
        var result = new ReplayEngine(resolver, new FakeInput(), desktop).Run(skill);
        Assert.Single(desktop.Launched);
        Assert.Equal(2, result.Steps.Count);
        Assert.True(result.Steps.All(s => s.Ok));
    }

    [Fact]
    public void A_skill_holding_a_click_or_a_chord_says_appears_to_open_rather_than_opens()
    {
        // The same note skill, recorded with Notepad already open: no launch step, but a ctrl+s at the end. A chord can
        // open a shell and a click can open a program, so the engine cannot say no step in this skill opens the window -
        // it can only say none of them appears to. Being wrong here would teach a person to ignore the check.
        var resolver = new FakeResolver();
        var desktop = new FakeDesktop();
        var type = Typing();
        var save = new Step { Index = 1, Kind = StepKind.Keys, Keys = new List<string> { "ctrl", "s" } };

        var refusal = Preflight.Stop(NoteSkill(type, save), resolver, desktop);

        Assert.NotNull(refusal);
        Assert.Equal(FailureCodes.WindowNotPresent, refusal!.ReasonCode);
        Assert.Contains("nothing in it appears to open that window", refusal.Reason);
        Assert.DoesNotContain("nothing in it opens that window", refusal.Reason);
    }

    [Fact]
    public void A_first_step_with_no_window_and_no_program_is_left_to_the_run()
    {
        // A chord pressed at the desktop has no window to wait for, and the preflight has nothing to say about it.
        var resolver = new FakeResolver();
        var desktop = new FakeDesktop();
        var keys = new Step { Index = 0, Kind = StepKind.Keys, Keys = new List<string> { "ctrl", "alt", "n" } };
        var skill = NoteSkill(keys);

        var verdict = Preflight.Check(skill, resolver, desktop);

        Assert.True(verdict.Ok);
    }

    [Fact]
    public void A_wait_first_means_the_skill_expects_the_world_to_change_and_nothing_is_checked()
    {
        var resolver = new FakeResolver();
        var desktop = new FakeDesktop();
        var wait = new Step
        {
            Index = 0, Kind = StepKind.Wait,
            Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Untitled - Notepad" },
        };
        var type = Typing();
        type.Index = 1;

        var verdict = Preflight.Check(NoteSkill(wait, type), resolver, desktop);

        Assert.True(verdict.Ok);
    }

    [Fact]
    public void A_missing_program_is_named_when_the_step_knows_its_process_and_no_window_is_asked_for()
    {
        var resolver = new FakeResolver();
        var desktop = new FakeDesktop();
        var step = new Step
        {
            Index = 0,
            Kind = StepKind.Invoke,
            Target = new ElementTarget { Process = "notepad", ControlType = "Button", Name = "Save" },
        };

        var verdict = Preflight.Check(NoteSkill(step), resolver, desktop);

        Assert.False(verdict.Ok);
        Assert.Equal(FailureCodes.ProgramNotRunning, verdict.Code);
        Assert.Contains("notepad", verdict.Detail);
    }
}
