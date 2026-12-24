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

    /// <summary>
    /// The days of the week for a weekly schedule, as a set: "every Monday and Thursday at 09:00". A set rather than
    /// "the first Monday of the month", because that is what people mean by a weekday and the two are different controls;
    /// a month-shaped schedule would be its own kind rather than a mode on this one.
    /// </summary>
    public List<string> Days { get; set; } = new();

    /// <summary>The three-letter names Windows' scheduler uses, in the order a week runs.</summary>
    public static readonly string[] Week = { "mon", "tue", "wed", "thu", "fri", "sat", "sun" };

    public static string DayName(string day) => day.ToLowerInvariant() switch
    {
        "mon" or "monday" => "mon",
        "tue" or "tues" or "tuesday" => "tue",
        "wed" or "wednesday" => "wed",
        "thu" or "thur" or "thurs" or "thursday" => "thu",
        "fri" or "friday" => "fri",
        "sat" or "saturday" => "sat",
        "sun" or "sunday" => "sun",
        _ => throw new ArgumentException($"\"{day}\" is not a day of the week"),
    };

    public static ScheduleSpec Parse(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
            throw new ArgumentException("a schedule looks like \"daily 09:00\", \"weekly mon,thu 09:00\" or \"every 60\"");

        switch (parts[0].ToLowerInvariant())
        {
            case "daily":
            {
                if (parts.Length != 2) throw new ArgumentException("a daily schedule looks like \"daily 09:00\"");
                var at = parts[1];
                var pieces = at.Split(':');
                if (pieces.Length != 2 || !int.TryParse(pieces[0], out var h) || !int.TryParse(pieces[1], out var m) ||
                    h is < 0 or > 23 || m is < 0 or > 59)
                    throw new ArgumentException($"\"{at}\" is not a time of day");
                return new ScheduleSpec { Kind = "daily", At = $"{h:00}:{m:00}" };
            }
            case "weekly":
            {
                if (parts.Length != 3) throw new ArgumentException("a weekly schedule looks like \"weekly mon,thu 09:00\"");
                var days = parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(DayName).Distinct().OrderBy(d => Array.IndexOf(Week, d)).ToList();
                if (days.Count == 0) throw new ArgumentException("a weekly schedule needs at least one day");
                var pieces = parts[2].Split(':');
                if (pieces.Length != 2 || !int.TryParse(pieces[0], out var hh) || !int.TryParse(pieces[1], out var mm) ||
                    hh is < 0 or > 23 || mm is < 0 or > 59)
                    throw new ArgumentException($"\"{parts[2]}\" is not a time of day");
                return new ScheduleSpec { Kind = "weekly", Days = days, At = $"{hh:00}:{mm:00}" };
            }
            case "every":
            {
                if (parts.Length != 2) throw new ArgumentException("an interval looks like \"every 60\"");
                if (!int.TryParse(parts[1], out var minutes) || minutes < 5 || minutes > 1440)
                    throw new ArgumentException("an interval is between 5 and 1440 minutes");
                return new ScheduleSpec { Kind = "every", EveryMinutes = minutes };
            }
            default:
                throw new ArgumentException($"unknown schedule \"{parts[0]}\"; use daily or every");
        }
    }

    public string Describe() => Kind switch
    {
        "daily" => $"every day at {At}",
        "weekly" => $"every {SayDays()} at {At}",
        _ => $"every {EveryMinutes} minutes",
    };

    /// <summary>
    /// The same schedule in the words the command line reads back - "daily 09:00", "weekly mon,thu 09:00", "every 60" -
    /// so a timetable can be put back by copying a line out of the program rather than remembering its shape. The index
    /// keeps the prose a person reads; this is the form a person types.
    /// </summary>
    public string ToInput() => Kind switch
    {
        "daily" => $"daily {At}",
        "weekly" => $"weekly {string.Join(",", Days)} {At}",
        _ => $"every {EveryMinutes}",
    };

    /// <summary>
    /// A schedule from either form: the short one the command line reads ("daily 09:00") or the sentence the index keeps
    /// and a card shows ("every day at 09:00"). The index holds the sentence, so anything that wants to put a timetable
    /// back - an import onto a machine that has never had it - has to read the sentence.
    /// </summary>
    public static ScheduleSpec FromProse(string text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("there is no schedule to read");

        // The short form first: it parses as itself.
        try { return Parse(t); } catch (ArgumentException) { }

        if (t.StartsWith("every day at ", StringComparison.OrdinalIgnoreCase)) return Parse("daily " + t["every day at ".Length..]);
        if (t.StartsWith("every ", StringComparison.OrdinalIgnoreCase) && t.EndsWith(" minutes", StringComparison.OrdinalIgnoreCase))
            return Parse("every " + t["every ".Length..^" minutes".Length]);

        if (t.StartsWith("every ", StringComparison.OrdinalIgnoreCase))
        {
            var rest = t["every ".Length..];
            var at = rest.LastIndexOf(" at ", StringComparison.OrdinalIgnoreCase);
            if (at > 0)
            {
                var days = rest[..at]
                    .Replace(" and ", ",", StringComparison.OrdinalIgnoreCase)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(DayName);
                return Parse($"weekly {string.Join(",", days)} {rest[(at + " at ".Length)..]}");
            }
        }

        throw new ArgumentException($"\"{text}\" is not a schedule this can read");
    }

    /// <summary>"Monday", "Monday and Thursday", "Monday, Wednesday and Friday": how a person says a set of days.</summary>
    private string SayDays()
    {
        var full = new Dictionary<string, string>
        {
            ["mon"] = "Monday", ["tue"] = "Tuesday", ["wed"] = "Wednesday", ["thu"] = "Thursday",
            ["fri"] = "Friday", ["sat"] = "Saturday", ["sun"] = "Sunday",
        };
        var names = Days.Select(d => full.TryGetValue(d, out var name) ? name : d).ToList();
        return names.Count switch
        {
            0 => "day",
            1 => names[0],
            2 => names[0] + " and " + names[1],
            _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
        };
    }
}
