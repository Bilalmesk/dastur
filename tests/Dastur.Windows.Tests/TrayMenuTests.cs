using System.Linq;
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

    /// <summary>
    /// The tray is not the window, and a program that is half in one language is a program a person has to translate for
    /// themselves. The three words the menu adds to the skills' own names follow the window.
    /// </summary>
    [Fact]
    public void The_tray_speaks_the_language_the_window_is_in()
    {
        var labels = TrayMenu.Labels(Array.Empty<Skill>(), _ => null, arabic: true, startWithWindows: true);

        Assert.Equal(new[] { "[x] التشغيل مع ويندوز", "-", "افتح دستور", "إغلاق دستور" }, labels);
    }

    /// <summary>
    /// An item that cannot show its own state is a switch a person has to guess at, and one that cannot change the
    /// thing it shows is a switch that lies.
    /// </summary>
    [Fact]
    public void The_startup_switch_shows_its_state_and_toggles_it()
    {
        var toggles = 0;
        using var menu = TrayMenu.Build(Array.Empty<Skill>(), _ => null, _ => { }, () => { }, () => { },
            arabic: false, startWithWindows: false, toggleStartup: () => toggles++);

        var item = menu.Items.OfType<ToolStripMenuItem>().First(i => i.Text == "Start with Windows");
        Assert.False(item.Checked);
        item.PerformClick();
        Assert.Equal(1, toggles);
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
