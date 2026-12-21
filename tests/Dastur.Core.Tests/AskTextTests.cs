using Dastur.Core.Ask;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The step list in Ask is the same list a person reads in Skills, so it follows the same rule: the control by the
/// name on it, the program by the name people call it, and never an automation id, a class name or a path. The first
/// real run of Ask printed "click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in
/// Dastur.TestTarget" into the window, which is a machine talking to itself.
/// </summary>
public class AskTextTests
{
    private static ElementTarget Save() => new()
    {
        Process = "Dastur.TestTarget.exe",
        ControlType = "Button",
        Name = "Save note",
        AutomationId = "save",
        ClassName = "WindowsForms10.Button.app.0.2042806_r3_ad1",
    };

    private static void NoMachineWords(string said)
    {
        Assert.DoesNotContain("#", said);
        Assert.DoesNotContain("WindowsForms10", said);
        Assert.DoesNotContain(".exe", said);
        Assert.DoesNotContain("app.0.", said);
    }

    [Fact]
    public void A_click_is_the_name_on_the_button_and_the_name_of_the_program()
    {
        var said = AskText.Plainly(new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal("click \"Save note\" in Dastur.TestTarget", said);
        NoMachineWords(said);
    }

    [Fact]
    public void Typing_says_the_words_it_types()
    {
        var said = AskText.Plainly(new AskAction
        {
            Kind = AskActionKind.SetText,
            Text = "hello from the window",
            Target = new ElementTarget { Process = "notepad", ControlType = "Edit", Name = "Body" },
        });

        Assert.Equal("type \"hello from the window\" into \"Body\" in notepad", said);
    }

    [Fact]
    public void A_long_text_is_shortened_to_one_line()
    {
        var said = AskText.Words(new string('a', 200));

        Assert.EndsWith("...\"", said);
        Assert.True(said.Length < 60, said);
    }

    [Fact]
    public void A_field_with_no_name_is_called_a_field()
    {
        var said = AskText.Control(new ElementTarget { Process = "notepad", ControlType = "Edit" });

        Assert.Equal("\"field\" in notepad", said);
    }

    [Fact]
    public void A_path_is_never_part_of_the_program_name()
    {
        Assert.Equal("notepad", AskText.Program(@"C:\Windows\System32\notepad.exe"));
        Assert.Equal("it", AskText.Program(null));
    }

    [Fact]
    public void The_sentence_a_stuck_run_shows_carries_no_machine_description()
    {
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(Save());
        var session = new AskSession(resolver, new FakeDesktop(), new AskOptions { MaxSteps = 6 },
            () => new WindowInfo { Process = "notepad", Title = "Untitled - Notepad" });

        var result = session.Run("press save", _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.Stuck, result.Status);
        Assert.Contains("Save note", result.Message);
        NoMachineWords(result.Message!);
    }
}
