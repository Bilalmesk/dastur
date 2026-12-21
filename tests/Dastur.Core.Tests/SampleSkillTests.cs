using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The first skill a person sees has to be written for the Notepad on their machine. Windows 11's Notepad calls its
/// editor a Document with automation id 15; the classic one calls it an Edit with no automation id. A sample written
/// for one and shipped to the other is a card that fails the first time it is pressed.
/// </summary>
public class SampleSkillTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 22, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_sample_is_written_from_the_control_this_machine_has()
    {
        var skill = SampleSkill.For(new SampleEditor("notepad", "Edit", "Text Editor", null, "Edit"), Now);

        var typeStep = Assert.Single(skill.Steps.Where(s => s.Kind == StepKind.SetText));
        Assert.Equal("Edit", typeStep.Target!.ControlType);
        Assert.Null(typeStep.Target.AutomationId);
        Assert.Equal("Edit", typeStep.Target.ClassName);
        Assert.Equal(SampleSkill.Note, typeStep.Text);
    }

    [Fact]
    public void The_sample_can_verify_itself_on_either_notepad()
    {
        foreach (var editor in new[]
                 {
                     new SampleEditor("notepad", "Document", "Text Editor", "15"),
                     new SampleEditor("notepad", "Edit", "Text Editor", null, "Edit"),
                 })
        {
            var skill = SampleSkill.For(editor, Now);

            Assert.Empty(SkillStore.Validate(skill));
            Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.ProcessRunning && a.Value == "notepad");
            Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.TextPresent && a.Target?.ControlType == editor.ControlType);
            // The window is found by process, not by title: the title is the document's name and changes with the
            // Notepad that is installed.
            Assert.Contains(skill.Steps, s => s.Wait?.Kind == WaitKind.WindowPresent && s.Wait.Value == "notepad");
        }
    }

    [Fact]
    public void The_first_skill_does_not_leave_a_save_dialog_open_on_the_persons_screen()
    {
        // Saving with ctrl+s and no path opens Save As - a window the skill did not expect, sitting there after the run
        // says it worked. The first card types the note and leaves the saving to the person.
        var skill = SampleSkill.For(new SampleEditor("notepad", "Document", "Text Editor", "15"), Now);

        Assert.DoesNotContain(skill.Steps, s => s.Kind == StepKind.Keys);
        Assert.DoesNotContain(skill.Assertions, a => a.Kind == AssertionKind.FileExists);
        Assert.Equal(3, skill.Steps.Count);
    }

    [Fact]
    public void The_sample_has_one_stable_name_and_id_so_seeding_twice_does_not_make_two_cards()
    {
        var first = SampleSkill.For(new SampleEditor("notepad", "Document", "Text Editor", "15"), Now);
        var second = SampleSkill.For(new SampleEditor("notepad", "Edit", "Text Editor", null), Now.AddDays(3));

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Name, second.Name);
        Assert.Equal("2026-12-20", first.Parameters.Single(p => p.Name == "today").Sample);
        Assert.Equal("2026-12-23", second.Parameters.Single(p => p.Name == "today").Sample);
    }

    [Fact]
    public void The_sample_round_trips_through_the_file_a_person_can_edit()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-sample-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var library = new SkillLibrary(root);
            var skill = SampleSkill.For(new SampleEditor("notepad", "Document", "Text Editor", "15"), Now);
            library.Save(skill);

            var read = Assert.Single(library.List());
            Assert.Equal(SampleSkill.Id, read.Id);
            Assert.Equal(skill.Steps.Count, read.Steps.Count);
            Assert.Equal("15", read.Steps.Single(s => s.Kind == StepKind.SetText).Target!.AutomationId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}

/// <summary>Where the shelf is when nobody says. A desktop program keeps it in the person's profile, not in whatever
/// directory it happened to be started from.</summary>
public class LibraryRootTests
{
    [Fact]
    public void The_default_shelf_is_in_the_persons_own_profile()
    {
        var had = Environment.GetEnvironmentVariable("DASTUR_LIBRARY");
        try
        {
            Environment.SetEnvironmentVariable("DASTUR_LIBRARY", null);

            var root = Dastur.Core.Library.SkillLibrary.DefaultRoot();

            Assert.EndsWith(Path.Combine("Dastur", "skills"), root);
            Assert.True(Path.IsPathRooted(root), $"the default shelf is relative: {root}");
        }
        finally
        {
            Environment.SetEnvironmentVariable("DASTUR_LIBRARY", had);
        }
    }

    [Fact]
    public void What_the_environment_says_wins()
    {
        var had = Environment.GetEnvironmentVariable("DASTUR_LIBRARY");
        try
        {
            Environment.SetEnvironmentVariable("DASTUR_LIBRARY", "/tmp/a-shelf-of-my-own");

            Assert.Equal("/tmp/a-shelf-of-my-own", Dastur.Core.Library.SkillLibrary.DefaultRoot());
        }
        finally
        {
            Environment.SetEnvironmentVariable("DASTUR_LIBRARY", had);
        }
    }
}
