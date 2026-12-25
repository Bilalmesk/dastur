using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

public class CompilerTests
{
    [Fact]
    public void A_recorded_control_keeps_its_place_inside_its_window_so_a_moved_window_still_lands()
    {
        var window = new WindowInfo { Process = "app", Title = "Note", Bounds = new Bounds { X = 1100, Y = 40, Width = 560, Height = 320 } };
        var button = Build.Button("Save", "save");
        button.LastBounds = new Bounds { X = 1146, Y = 128, Width = 140, Height = 32 };

        var recording = new Recording
        {
            Machine = "test",
            StartedAt = DateTimeOffset.UtcNow,
            Events =
            {
                new RecordedEvent { TsMs = 0, Kind = EventKind.WindowFocus, Window = window },
                new RecordedEvent { TsMs = 10, Kind = EventKind.Click, Element = button, Window = window },
            },
        };

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "save a note" });
        var step = skill.Steps.First(s => s.Kind == StepKind.Invoke);

        Assert.Equal(46, step.Target!.AnchorX);
        Assert.Equal(88, step.Target.AnchorY);
        Assert.Equal(1146, step.Target.LastBounds!.X);
    }

    /// <summary>
    /// A control Windows can tell nothing about: no automation id, no name, no class. The compiler says so on the step,
    /// twice - the sentence a log and an old reader want, and the token the window says in the window's language. The
    /// token is the one that matters here: without it the Arabic panel had no way to say this in Arabic and showed the
    /// engine's English sentence instead.
    /// </summary>
    [Fact]
    public void A_control_with_nothing_to_find_it_by_carries_a_token_the_window_can_say()
    {
        var window = new WindowInfo { Process = "app", Title = "Note", Bounds = new Bounds { X = 0, Y = 0, Width = 800, Height = 600 } };
        var anonymous = new ElementTarget { ControlType = "Pane", Process = "app" };
        anonymous.LastBounds = new Bounds { X = 40, Y = 40, Width = 100, Height = 30 };

        var skill = new SkillCompiler().Compile(Rec(
            new RecordedEvent { TsMs = 0, Kind = EventKind.WindowFocus, Window = window },
            new RecordedEvent { TsMs = 10, Kind = EventKind.Click, Element = anonymous, Window = window }),
            new CompileOptions { Name = "click the anonymous pane" });

        var step = skill.Steps.First(s => s.Target is not null && s.Kind != StepKind.Launch && s.Kind != StepKind.Wait);
        Assert.Equal("no-identity", step.NoteCode);
        Assert.Contains("no automation id", step.Note ?? "");
    }

    private static Recording Rec(params RecordedEvent[] events) => new()
    {
        Machine = "m",
        Windows = "w",
        StartedAt = DateTimeOffset.UnixEpoch,
        Events = events.ToList(),
    };

    private static RecordedEvent Click(long ts, ElementTarget el, string window = "Notepad") => new()
    {
        TsMs = ts,
        Kind = EventKind.Click,
        Element = el,
        Window = new WindowInfo { Process = "app", Title = window },
    };

    private static RecordedEvent Focus(long ts, ElementTarget? el, string window = "Notepad") => new()
    {
        TsMs = ts,
        Kind = el is null ? EventKind.WindowFocus : EventKind.ElementFocus,
        Element = el,
        Window = new WindowInfo { Process = "app", Title = window },
    };

    private static RecordedEvent Text(long ts, ElementTarget el, string text, string window = "Notepad") => new()
    {
        TsMs = ts,
        Kind = EventKind.KeyText,
        Element = el,
        Text = text,
        Window = new WindowInfo { Process = "app", Title = window },
    };

    [Fact]
    public void Keystrokes_on_one_control_become_a_single_type_step()
    {
        var edit = Build.Edit("Body", "body");
        var recording = Rec(
            Text(100, edit, "h"),
            Text(180, edit, "e"),
            Text(260, edit, "llo"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "typing" });

        var typed = Assert.Single(skill.Steps, s => s.Kind == StepKind.SetText);
        Assert.Equal("hello", typed.Text);
        Assert.Single(skill.Steps);
    }

    [Fact]
    public void A_pause_in_typing_does_not_split_one_field_into_two_steps()
    {
        // The same recording compiled on a fast machine and a slow one has to come out the same. Splitting here was
        // worse than untidy: a set-text step sets the field's whole value, so two fragments replayed leave only the
        // second one in the field, and the skill saves the tail of what the person typed.
        var edit = Build.Edit("Body", "body");
        var recording = Rec(
            Text(100, edit, "first"),
            Text(5000, edit, "second"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "paused" });

        var typed = Assert.Single(skill.Steps, s => s.Kind == StepKind.SetText);
        Assert.Equal("firstsecond", typed.Text);
    }

    [Fact]
    public void A_focus_event_in_the_middle_of_typing_does_not_split_the_sentence()
    {
        // The runner recorded exactly this: three characters, a window focus with no control in it, another character,
        // the same field focused again, and the rest of the sentence. One field, one run of typing, one step.
        var edit = Build.Edit("Body", "body");
        var recording = Rec(
            Text(100, edit, "hel"),
            Focus(200, null),
            Text(300, edit, "lo "),
            Focus(400, edit),
            Text(500, edit, "there"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "focus" });

        var typed = Assert.Single(skill.Steps, s => s.Kind == StepKind.SetText);
        Assert.Equal("hello there", typed.Text);
    }

    [Fact]
    public void A_click_on_a_button_is_an_invoke_and_a_click_on_a_field_is_not()
    {
        var button = Build.Button("Save", "save");
        var field = Build.Edit("Body", "body");
        var recording = Rec(
            Click(100, field),
            Text(200, field, "note"),
            Click(300, button));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "mixed" });

        Assert.DoesNotContain(skill.Steps, s => s.Kind == StepKind.Focus);
        Assert.Single(skill.Steps, s => s.Kind == StepKind.SetText);
        Assert.Single(skill.Steps, s => s.Kind == StepKind.Invoke && s.Target!.AutomationId == "save");
    }

    [Fact]
    public void A_window_change_inserts_a_wait_for_that_window()
    {
        var a = Build.Button("Open", "open");
        var b = Build.Button("Confirm", "confirm");
        var recording = Rec(
            Click(100, a, "Main"),
            Click(2000, b, "Dialog"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "two windows" });

        var wait = skill.Steps.FirstOrDefault(s => s.Kind == StepKind.Wait);
        Assert.NotNull(wait);
        Assert.Equal(WaitKind.WindowPresent, wait!.Wait!.Kind);
        Assert.Equal("Dialog", wait.Wait.Value);
        Assert.True(wait.Index < skill.Steps.First(s => s.Target?.AutomationId == "confirm").Index);
    }

    [Fact]
    public void A_typed_path_is_lifted_into_a_parameter()
    {
        var edit = Build.Edit("File name", "1001");
        var recording = Rec(Text(100, edit, @"C:\Users\me\notes.txt"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "save as" });

        var step = Assert.Single(skill.Steps);
        Assert.Equal("{{path}}", step.Text);
        var parameter = Assert.Single(skill.Parameters);
        Assert.Equal("path", parameter.Name);
        Assert.Equal(@"C:\Users\me\notes.txt", parameter.Sample);
    }

    [Fact]
    public void A_named_parameter_replaces_its_sample_value()
    {
        var edit = Build.Edit("Search", "search");
        var recording = Rec(Text(100, edit, "invoice-2026-12"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions
        {
            Name = "search",
            Parameters = { new Parameter { Name = "query", Sample = "invoice-2026-12" } },
        });

        Assert.Equal("{{query}}", Assert.Single(skill.Steps).Text);
        Assert.Equal("query", Assert.Single(skill.Parameters).Name);
    }

    [Fact]
    public void Assertions_describe_the_end_state()
    {
        var button = Build.Button("Save", "save");
        var edit = Build.Edit("Body", "body");
        var recording = Rec(
            Text(100, edit, "hello", "Notes"),
            Click(200, button, "Notes"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "notes" });

        Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.WindowPresent && a.Value == "Notes");
        Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.TextPresent && a.Value == "hello");
    }

    [Fact]
    public void Compiling_the_same_recording_twice_gives_the_same_steps()
    {
        var edit = Build.Edit("Body", "body");
        var button = Build.Button("Save", "save");
        var recording = Rec(
            Click(100, edit),
            Text(200, edit, "abc"),
            Click(300, button));

        var first = new SkillCompiler().Compile(recording, new CompileOptions { Name = "same" });
        var second = new SkillCompiler().Compile(recording, new CompileOptions { Name = "same" });

        Assert.Equal(first.Steps.Count, second.Steps.Count);
        for (var i = 0; i < first.Steps.Count; i++)
        {
            Assert.Equal(first.Steps[i].Kind, second.Steps[i].Kind);
            Assert.Equal(first.Steps[i].Text, second.Steps[i].Text);
            Assert.Equal(first.Steps[i].Target?.AutomationId, second.Steps[i].Target?.AutomationId);
        }
    }

    [Fact]
    public void No_text_assertion_when_the_task_moves_to_another_window_after_typing()
    {
        var edit = Build.Edit("Body", "body");
        var button = Build.Button("Save", "save");
        var recording = Rec(
            Text(100, edit, "hello", "Notes"),
            Click(200, button, "Notes"),
            Click(300, Build.Button("OK", "ok"), "Saved"));

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "closed dialog" });

        Assert.DoesNotContain(skill.Assertions, a => a.Kind == AssertionKind.TextPresent);
        Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.WindowPresent && a.Value == "Saved");
    }
}
