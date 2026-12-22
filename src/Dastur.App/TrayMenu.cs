using Dastur.Core.Model;

namespace Dastur.App;

/// <summary>
/// The tray menu: the program's other surface, the one that is there when the window is not.
///
/// It used to hold two items, open and quit. A person with skills on hotkeys had no way to see what they had, and a
/// person who had not memorised a key had no way to run a skill at all without opening the window. The menu now lists
/// the skills by name, each with its key beside it, and one click runs it - which is what "always available" means for
/// a program that is meant to save a person's time rather than add a window to their day.
///
/// It is a separate, plain function so a test can read what a person would see without driving a tray icon.
/// </summary>
public static class TrayMenu
{
    /// <summary>What the menu says, in order: the labels a person reads.</summary>
    /// <summary>The three words the menu needs beyond the skills' own names, in the language the window is in.</summary>
    private static (string Open, string Quit, string Startup) Words(bool arabic) =>
        arabic
            ? ($"افتح {Brand.Name(true)}", $"إغلاق {Brand.Name(true)}", "التشغيل مع ويندوز")
            : ($"Open {Brand.Name(false)}", $"Quit {Brand.Name(false)}", "Start with Windows");

    public static IReadOnlyList<string> Labels(IReadOnlyList<Skill> skills, Func<Skill, string?> keyOf,
        bool arabic = false, bool? startWithWindows = null)
    {
        var labels = new List<string>();
        foreach (var skill in skills)
        {
            var key = keyOf(skill) ?? "";
            labels.Add(key.Length > 0 ? $"{skill.Name}    {key}" : skill.Name);
        }
        var words = Words(arabic);
        if (skills.Count > 0) labels.Add("-");
        // A tick beside it when the app starts with Windows, because an item that cannot show its own state is a
        // switch a person has to guess at.
        if (startWithWindows is { } on) labels.Add((on ? "[x] " : "[ ] ") + words.Startup);
        if (startWithWindows is not null) labels.Add("-");
        labels.Add(words.Open);
        labels.Add(words.Quit);
        return labels;
    }

    /// <summary>The menu itself. A skill whose file cannot be read is left out rather than shown as a dead item.</summary>
    public static ContextMenuStrip Build(IReadOnlyList<Skill> skills, Func<Skill, string?> keyOf, Action<Skill> run,
        Action open, Action quit, bool arabic = false, bool? startWithWindows = null, Action? toggleStartup = null)
    {
        var menu = new ContextMenuStrip();

        foreach (var skill in skills)
        {
            var item = new ToolStripMenuItem(skill.Name) { Tag = skill.Id };
            var key = keyOf(skill) ?? "";
            if (key.Length > 0) item.ShortcutKeyDisplayString = key;
            item.Click += (_, _) => run(skill);
            menu.Items.Add(item);
        }

        var words = Words(arabic);
        if (skills.Count > 0) menu.Items.Add(new ToolStripSeparator());
        if (startWithWindows is { } on)
        {
            var startup = new ToolStripMenuItem(words.Startup) { Checked = on, CheckOnClick = false };
            startup.Click += (_, _) => toggleStartup?.Invoke();
            menu.Items.Add(startup);
            menu.Items.Add(new ToolStripSeparator());
        }
        menu.Items.Add(new ToolStripMenuItem(words.Open, null, (_, _) => open()));
        menu.Items.Add(new ToolStripMenuItem(words.Quit, null, (_, _) => quit()));
        return menu;
    }
}
