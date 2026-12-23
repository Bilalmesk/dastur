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
    public void On_an_Arabic_machine_the_first_card_is_named_and_written_in_Arabic()
    {
        var editor = new SampleEditor("notepad", "Document", "Text Editor", "15");
        var arabic = SampleSkill.For(editor, Now, "ar");
        var english = SampleSkill.For(editor, Now, "en");
        var none = SampleSkill.For(editor, Now);

        Assert.Equal("مذكرة في المفكرة", arabic.Name);
        Assert.Equal("ملاحظة بتاريخ {{today}}", arabic.Steps.Single(s => s.Kind == StepKind.SetText).Text);
        Assert.Contains(arabic.Assertions, a => a.Kind == AssertionKind.TextPresent && a.Value == "ملاحظة بتاريخ {{today}}");
        // The same skill in every language, so anything that looks it up does it by id and never by the words.
        Assert.Equal(SampleSkill.Id, arabic.Id);
        Assert.Equal(SampleSkill.Id, english.Id);
        Assert.Equal(SampleSkill.Id, none.Id);
        Assert.Equal("notepad note", english.Name);
        Assert.Equal(SampleSkill.Note, english.Steps.Single(s => s.Kind == StepKind.SetText).Text);
        // A machine that says nothing about its language gets the words this repository has always used.
        Assert.Equal("notepad note", none.Name);
        // And what it types is not the same sentence with a different name on the card: it is Arabic.
        Assert.NotEqual(english.Name, arabic.Name);
        Assert.Empty(SkillStore.Validate(arabic));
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

/// <summary>
/// A step and an assertion as fields, so a window that is not in English can say them in its own language. The engine's
/// sentences stay English - that is what a log should be - but a card a person reads in Arabic must not carry them.
/// </summary>
public class ShapeTests
{
    private static ElementTarget Editor => new()
    {
        Process = "notepad", ControlType = "Document", Name = "Text Editor", AutomationId = "15",
    };

    [Fact]
    public void A_launch_names_the_program_and_nothing_else()
    {
        var shape = new Step { Kind = StepKind.Launch, Text = "notepad.exe" }.Shape();

        Assert.Equal("Launch", shape.Kind);
        Assert.Equal("notepad", shape.Program);
        Assert.Equal("", shape.Control);
    }

    [Fact]
    public void Typing_names_the_control_it_types_into_and_the_program_it_is_in()
    {
        var shape = new Step { Kind = StepKind.SetText, Target = Editor, Text = "hello" }.Shape();

        Assert.Equal("SetText", shape.Kind);
        Assert.Equal("notepad", shape.Program);
        // The control's own name, as it was found: on an Arabic Windows that is the Arabic name, and it is the one word
        // here that must not be translated.
        Assert.Equal("Text Editor", shape.Control);
    }

    [Fact]
    public void A_control_with_no_name_is_named_by_its_automation_id()
    {
        var shape = new Step
        {
            Kind = StepKind.Invoke,
            Target = new ElementTarget { Process = "notepad", ControlType = "Button", AutomationId = "save" },
        }.Shape();

        Assert.Equal("save", shape.Control);
    }

    [Fact]
    public void A_key_chord_is_the_keys_themselves()
    {
        var shape = new Step { Kind = StepKind.Keys, Keys = new List<string> { "ctrl", "s" } }.Shape();

        Assert.Equal("ctrl+s", shape.Keys);
    }

    [Theory]
    [InlineData(WaitKind.WindowPresent, "window")]
    [InlineData(WaitKind.ElementPresent, "element")]
    [InlineData(WaitKind.ElementGone, "gone")]
    [InlineData(WaitKind.Delay, "moment")]
    public void A_wait_says_which_kind_it_is(WaitKind kind, string expected)
    {
        var shape = new Step
        {
            Kind = StepKind.Wait,
            Wait = new WaitFor { Kind = kind, Value = "notepad", Target = Editor },
        }.Shape();

        Assert.Equal(expected, shape.Wait);
    }

    [Fact]
    public void A_wait_for_a_window_names_the_program_and_a_wait_for_a_control_names_the_control()
    {
        var window = new Step { Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "notepad.exe" } }.Shape();
        var element = new Step { Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.ElementPresent, Target = Editor } }.Shape();

        Assert.Equal("notepad", window.WaitOn);
        Assert.Equal("Text Editor", element.WaitOn);
    }

    [Theory]
    [InlineData(AssertionKind.ProcessRunning, "notepad")]
    [InlineData(AssertionKind.WindowPresent, "Untitled - Notepad")]
    [InlineData(AssertionKind.FileExists, "C:\\notes.txt")]
    public void An_assertion_is_fields_rather_than_a_function_call(AssertionKind kind, string value)
    {
        var shape = new Assertion { Kind = kind, Value = value }.Shape();

        Assert.Equal(kind.ToString(), shape.Kind);
        Assert.Equal(value, shape.Value);
    }

    [Fact]
    public void An_assertion_about_a_control_carries_that_control()
    {
        var shape = new Assertion { Kind = AssertionKind.TextPresent, Value = "hello", Target = Editor }.Shape();

        Assert.Equal("Text Editor", shape.Control);
        Assert.Equal("notepad", shape.Program);
    }
}
