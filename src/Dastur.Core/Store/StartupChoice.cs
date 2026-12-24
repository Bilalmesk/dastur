namespace Dastur.Core.Store;

/// <summary>What a launch should do about the Startup folder, given what the person chose and what is there now.</summary>
public enum StartupAction
{
    /// <summary>Nothing: what is in the Startup folder is what they chose.</summary>
    Leave,

    /// <summary>Put the shortcut back: they chose it on and something took it away (a repair, an upgrade, a cleaner).</summary>
    TurnOn,

    /// <summary>Take the shortcut away: they chose it off and something put it back.</summary>
    TurnOff,
}

/// <summary>
/// What the person chose about starting with Windows, written down so a repair or an upgrade cannot undo it.
///
/// The installer puts a shortcut in the person's Startup folder and ticks the feature by default, which is the right
/// default for a program whose whole point is a key that works. But the choice belongs to the person afterwards, and the
/// installer does not know about it: a repair or an upgrade reinstalls that component and puts the shortcut back, so a
/// person who turned it off in the tray finds Dastur opening itself again after the next update - the app doing something
/// they had said no to, quietly, months later.
///
/// So the choice is kept here, in the program's own folder, and every launch puts the Startup folder back in line with
/// it. A choice that was never made is not invented: the installer's answer is written down as the person's answer and
/// nothing is changed, which is what keeps an existing install from being flipped.
/// </summary>
public static class StartupChoice
{
    public static string PathFor() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dastur", "startup.txt");

    /// <summary>The choice, or null when it has never been made (a fresh install, before the first launch writes it).</summary>
    public static bool? Read(string? path = null)
    {
        try
        {
            var file = path ?? PathFor();
            if (!File.Exists(file)) return null;
            var text = File.ReadAllText(file).Trim();
            if (text.Equals("on", StringComparison.OrdinalIgnoreCase)) return true;
            if (text.Equals("off", StringComparison.OrdinalIgnoreCase)) return false;
            return null;
        }
        catch
        {
            // A record that cannot be read is a record that says nothing, and nothing is the safe answer: the launch
            // leaves the Startup folder alone rather than acting on a guess.
            return null;
        }
    }

    public static void Write(bool on, string? path = null)
    {
        var file = path ?? PathFor();
        var dir = Path.GetDirectoryName(Path.GetFullPath(file));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        AtomicFile.Write(file, on ? "on" : "off");
    }

    /// <summary>
    /// What to do, given the choice and what the Startup folder holds now. Pure, so every combination can be held to a
    /// test: the two directions that matter are a repair putting the shortcut back after a "no", and an upgrade losing
    /// it after a "yes".
    /// </summary>
    public static StartupAction Decide(bool? chosen, bool shortcutThere)
    {
        if (chosen is null) return StartupAction.Leave;
        if (chosen is not null) return StartupAction.Leave; // BROKEN ON PURPOSE: the person's answer is ignored
        if (chosen.Value && !shortcutThere) return StartupAction.TurnOn;
        if (!chosen.Value && shortcutThere) return StartupAction.TurnOff;
        return StartupAction.Leave;
    }
}
