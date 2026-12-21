using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The line a person reads in the window. "type into Document "Text Editor" #15 .Edit in notepad" is exactly right for
/// the engine and unreadable for the person whose skill it is, so the window shows the plain sentence first and keeps
/// the exact one underneath.
/// </summary>
public class PlainStepTests
{
    [Fact]
    public void Opening_a_program_names_it_without_its_extension_or_path()
    {
        Assert.Equal("open notepad", new Step { Kind = StepKind.Launch, Text = "notepad.exe" }.Plainly());
        Assert.Equal("open Dastur.TestTarget",
            new Step { Kind = StepKind.Launch, Text = @"C:\build\Dastur.TestTarget.exe" }.Plainly());
    }

    [Fact]
    public void Typing_and_pressing_name_the_control_and_the_program()
    {
        var note = new ElementTarget { Process = "notepad", ControlType = "Document", Name = "Text Editor", AutomationId = "15" };
        var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" };

        Assert.Equal("type into \"Text Editor\" in notepad", new Step { Kind = StepKind.SetText, Target = note }.Plainly());
        Assert.Equal("press \"Save note\" in Dastur.TestTarget", new Step { Kind = StepKind.Invoke, Target = save }.Plainly());
        Assert.Equal("click \"Save note\" in Dastur.TestTarget", new Step { Kind = StepKind.Click, Target = save }.Plainly());
    }

    [Fact]
    public void Keys_and_waits_read_as_sentences()
    {
        Assert.Equal("press ctrl+s",
            new Step { Kind = StepKind.Keys, Keys = new List<string> { "ctrl", "s" } }.Plainly());
        Assert.Equal("wait for notepad to open",
            new Step { Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "notepad" } }.Plainly());
        Assert.Equal("wait a moment",
            new Step { Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.Delay, Value = "900" } }.Plainly());
    }

    [Fact]
    public void A_control_with_no_name_still_reads_as_a_sentence()
    {
        var anonymous = new ElementTarget { Process = "notepad", ControlType = "Edit" };

        Assert.Equal("type into it in notepad", new Step { Kind = StepKind.SetText, Target = anonymous }.Plainly());
    }
}
