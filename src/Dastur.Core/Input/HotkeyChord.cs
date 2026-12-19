namespace Dastur.Core.Input;

/// <summary>Win32 modifier flags, so a chord can go straight to RegisterHotKey.</summary>
[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008,
}

/// <summary>
/// A global hotkey: the modifiers and the key, parsed once in the engine so a wrong chord is a test failure
/// rather than a hotkey that quietly never fires.
/// </summary>
public sealed record HotkeyChord(HotkeyModifiers Modifiers, ushort VirtualKey)
{
    public static HotkeyChord Parse(string chord)
    {
        if (string.IsNullOrWhiteSpace(chord)) throw new ArgumentException("a hotkey needs at least one key");

        var parts = chord.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) throw new ArgumentException("a hotkey needs at least one key");

        var modifiers = HotkeyModifiers.None;
        ushort key = 0;

        foreach (var part in parts)
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl" or "control": modifiers |= HotkeyModifiers.Control; break;
                case "alt": modifiers |= HotkeyModifiers.Alt; break;
                case "shift": modifiers |= HotkeyModifiers.Shift; break;
                case "win" or "windows" or "meta": modifiers |= HotkeyModifiers.Win; break;
                default: key = KeyChord.VirtualKey(part); break;
            }
        }

        if (key == 0) throw new ArgumentException($"no key in \"{chord}\"");
        if (modifiers == HotkeyModifiers.None)
            throw new ArgumentException($"\"{chord}\" has no modifier, so it would swallow a plain key press");

        return new HotkeyChord(modifiers, key);
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("win");
        parts.Add(((char)VirtualKey).ToString().ToLowerInvariant());
        return string.Join("+", parts);
    }
}

/// <summary>When a skill runs on its own. Kept as a small value so it can live in a file a person reads.</summary>
public sealed class ScheduleSpec
{
    public string Kind { get; set; } = "daily";
    public string At { get; set; } = "09:00";
    public int EveryMinutes { get; set; } = 60;

    public static ScheduleSpec Parse(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2) throw new ArgumentException("a schedule looks like \"daily 09:00\" or \"every 60\"");

        switch (parts[0].ToLowerInvariant())
        {
            case "daily":
            {
                var at = parts[1];
                var pieces = at.Split(':');
                if (pieces.Length != 2 || !int.TryParse(pieces[0], out var h) || !int.TryParse(pieces[1], out var m) ||
                    h is < 0 or > 23 || m is < 0 or > 59)
                    throw new ArgumentException($"\"{at}\" is not a time of day");
                return new ScheduleSpec { Kind = "daily", At = $"{h:00}:{m:00}" };
            }
            case "every":
            {
                if (!int.TryParse(parts[1], out var minutes) || minutes < 5 || minutes > 1440)
                    throw new ArgumentException("an interval is between 5 and 1440 minutes");
                return new ScheduleSpec { Kind = "every", EveryMinutes = minutes };
            }
            default:
                throw new ArgumentException($"unknown schedule \"{parts[0]}\"; use daily or every");
        }
    }

    public string Describe() => Kind == "daily" ? $"every day at {At}" : $"every {EveryMinutes} minutes";
}
