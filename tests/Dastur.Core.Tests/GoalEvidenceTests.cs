using Dastur.Core.Ask;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The ask usually says how a person will know it worked. That sentence is the app's own finish line, and these
/// tests pin what it reads out of it, what it refuses to invent, and that a control's name is never evidence.
/// </summary>
public class GoalEvidenceTests
{
    private const string RealGoal =
        "Put the words \"hello from a model\" into the body field, then click Save note. " +
        "When it has worked, the status line under the button says it saved.";

    private static ElementTarget Status(string? holds) => new()
    {
        Name = "Status", AutomationId = "status", ControlType = "Text", Value = holds
    };

    [Fact]
    public void The_ask_says_what_success_looks_like_and_the_app_reads_it()
    {
        var evidence = GoalEvidence.From(RealGoal);

        Assert.True(evidence.Named);
        Assert.Equal("the status line under the button says it saved", evidence.Clause);
        Assert.Equal(new[] { "saved" }, evidence.Words);
        Assert.Contains("the app looks for", evidence.Why);
    }

    [Fact]
    public void An_ask_that_does_not_say_how_to_tell_is_not_given_an_invented_check()
    {
        var evidence = GoalEvidence.From("Save the note");

        Assert.False(evidence.Named);
        Assert.Empty(evidence.Words);
        Assert.Contains("does not say how to tell it worked", evidence.Why);
        Assert.False(evidence.Holds(new[] { Status("Saved to C:\\notes.txt") }, out _));
    }

    [Fact]
    public void What_a_control_holds_is_evidence_and_its_name_is_not()
    {
        var evidence = GoalEvidence.From(RealGoal);

        // The status control is on screen from the start; it is what it says that counts.
        Assert.False(evidence.Holds(new[] { Status(null), Status2("") }, out _));

        Assert.True(evidence.Holds(new[] { Status("Saved to C:\\notes.txt") }, out var matched));
        Assert.Contains("\"saved\"", matched);
        Assert.Contains("Saved to", matched);
    }

    [Fact]
    public void A_word_inside_a_longer_word_is_not_a_match()
    {
        var evidence = GoalEvidence.From("When it has worked, the status line says saved.");

        Assert.False(evidence.Holds(new[] { Status("unsaved changes") }, out _));
        Assert.True(evidence.Holds(new[] { Status("Saved.") }, out _));
    }

    private static ElementTarget Status2(string holds) => new()
    {
        Name = "Status", AutomationId = "status2", ControlType = "Text", Value = holds
    };

    [Fact]
    public void A_file_the_ask_names_is_checked_on_disk_and_nothing_else()
    {
        var path = Path.Combine(Path.GetTempPath(), "dastur-evidence-" + Guid.NewGuid().ToString("N") + ".txt");
        var evidence = GoalEvidence.From($"Save the note and put it in {path} when it is done");

        Assert.Equal(GoalEvidence.Kind.File, evidence.Of);
        Assert.Equal(path, evidence.Path);
        Assert.Contains("checks the filesystem", evidence.Why);

        Assert.False(evidence.HoldsOnDisk(out _));

        File.WriteAllText(path, "hello");
        try
        {
            Assert.True(evidence.HoldsOnDisk(out var matched));
            Assert.Contains(path, matched);
            Assert.Contains("bytes", matched);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void A_path_is_only_a_path_when_it_looks_like_one()
    {
        Assert.Null(GoalEvidence.FilePathIn("Save the note"));
        Assert.Null(GoalEvidence.FilePathIn("type hello there"));
        Assert.Equal(@"C:\notes\today.txt", GoalEvidence.FilePathIn(@"Put it in C:\notes\today.txt, then stop."));
    }
    [Fact]
    public void A_word_behind_a_negation_is_not_evidence_that_it_worked()
    {
        var evidence = GoalEvidence.From(RealGoal);

        Assert.False(evidence.Holds(new[] { Status("not saved yet") }, out _));
        Assert.False(evidence.Holds(new[] { Status("no changes saved") }, out _));
        Assert.True(evidence.Holds(new[] { Status("saved 2 files") }, out _));
    }

    [Fact]
    public void The_run_says_in_one_line_which_of_the_four_it_decided_the_ask_was()
    {
        Assert.StartsWith("on screen: the ask says to look for", GoalEvidence.From(RealGoal).Summary);

        var path = Path.Combine(Path.GetTempPath(), "dastur-line.txt");
        Assert.StartsWith("a file: the ask names the file", GoalEvidence.From($"Save it to {path}").Summary);

        var state = GoalEvidence.From("Send the message and make sure the button is disabled afterwards");
        Assert.Equal(GoalEvidence.Kind.State, state.Of);
        Assert.StartsWith("a state: the ask describes a state", state.Summary);
        Assert.Contains("cannot check a state yet", state.Summary);

        Assert.StartsWith("nothing the app can check:", GoalEvidence.From("Save the note").Summary);
    }

    [Fact]
    public void A_state_the_app_cannot_check_never_ends_a_run()
    {
        var state = GoalEvidence.From("Type the note and the button becomes disabled when it has been sent");

        Assert.False(state.Named);
        Assert.False(state.Holds(new[] { Status("disabled") }, out _));
        Assert.False(state.HoldsOnDisk(out _));
    }

    [Fact]
    public void A_label_that_now_reads_the_words_counts_and_one_that_always_did_does_not()
    {
        var evidence = GoalEvidence.From(RealGoal);
        var atStart = new[] { Status(null) };
        var before = ScreenBefore.Of(atStart);

        // The label says "Saved to ..." only after the save: it changed, so it is evidence.
        Assert.True(evidence.Holds(new[] { Status("Saved to C:\\notes.txt") }, before, out var matched));
        Assert.Contains("shows", matched);

        // The same label, unchanged since the run began, is not evidence of anything this run did.
        var unchanged = new[] { Status("Saved earlier today") };
        var beforeThat = ScreenBefore.Of(unchanged);
        Assert.False(evidence.Holds(unchanged, beforeThat, out _));
    }

    [Fact]
    public void A_word_the_ask_calls_a_label_is_not_a_word_to_look_for()
    {
        // "status" and "line" name parts of a screen, not something the screen will say.
        var evidence = GoalEvidence.From(RealGoal);
        Assert.Equal(new[] { "saved" }, evidence.Words);
    }
}
