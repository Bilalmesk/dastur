using Dastur.App;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Windows.Tests;

/// <summary>
/// The tray is the program's other surface: what is there when the window is not. It used to hold "Open" and "Quit"
/// and nothing else, so a person with skills had no way to see them or run one without remembering a key.
/// </summary>
[Collection("desktop")]
public class TrayMenuTests
{
    private static Skill Skill(string id, string name) => new() { Id = id, Name = name };

    [Fact]
    public void The_tray_lists_every_skill_with_its_key_and_then_open_and_quit()
    {
        var skills = new[] { Skill("a", "Save a note"), Skill("b", "Open the reports folder") };
        var keys = new Dictionary<string, string> { ["a"] = "Ctrl+Alt+9" };

        var labels = TrayMenu.Labels(skills, s => keys.TryGetValue(s.Id, out var k) ? k : null);

        Assert.Equal(new[] { "Save a note    Ctrl+Alt+9", "Open the reports folder", "-", "Open Dastur", "Quit Dastur" },
            labels);
    }

    [Fact]
    public void With_no_skills_the_tray_is_still_open_and_quit()
    {
        var labels = TrayMenu.Labels(Array.Empty<Skill>(), _ => null);

        Assert.Equal(new[] { "Open Dastur", "Quit Dastur" }, labels);
    }

    [Fact]
    public void A_skill_in_the_tray_runs_that_skill()
    {
        var ran = new List<string>();
        var skills = new[] { Skill("a", "Save a note") };

        using var menu = TrayMenu.Build(skills, _ => "Ctrl+Alt+9", s => ran.Add(s.Id), () => { }, () => { });

        Assert.Equal("Save a note", menu.Items[0].Text);
        Assert.Equal("Ctrl+Alt+9", ((ToolStripMenuItem)menu.Items[0]).ShortcutKeyDisplayString);
        ((ToolStripMenuItem)menu.Items[0]).PerformClick();
        Assert.Equal(new[] { "a" }, ran);
    }
}
