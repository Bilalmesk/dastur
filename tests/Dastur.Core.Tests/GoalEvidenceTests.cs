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
        Assert.Equal(new[] { "status", "saved" }, evidence.Words);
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
}
