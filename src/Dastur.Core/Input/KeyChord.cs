namespace Dastur.Core.Input;

/// <summary>
/// Turns a chord like "ctrl+shift+s" or "enter" into virtual key codes. Kept out of the Windows layer so the
/// parsing can be tested anywhere, since a wrong key code fails silently at run time.
/// </summary>
public static class KeyChord
{
    public const ushort VkShift = 0x10;
    public const ushort VkControl = 0x11;
    public const ushort VkAlt = 0x12;
    public const ushort VkLeftWin = 0x5B;

    public static (List<ushort> Modifiers, ushort Key) Parse(IReadOnlyList<string> keys)
    {
        if (keys.Count == 0) throw new ArgumentException("a key chord needs at least one key");

        var modifiers = new List<ushort>();
        ushort key = 0;
        foreach (var raw in keys)
        {
            var k = raw.Trim().ToLowerInvariant();
            switch (k)
            {
                case "ctrl" or "control": modifiers.Add(VkControl); break;
                case "shift": modifiers.Add(VkShift); break;
                case "alt": modifiers.Add(VkAlt); break;
                case "win" or "windows" or "meta": modifiers.Add(VkLeftWin); break;
                case "": break;
                default: key = VirtualKey(k); break;
            }
        }

        if (key == 0) throw new ArgumentException($"no key in \"{string.Join("+", keys)}\"");
        return (modifiers, key);
    }

    public static ushort VirtualKey(string k)
    {
        if (k.Length == 1)
        {
            var c = char.ToUpperInvariant(k[0]);
            if (c is >= 'A' and <= 'Z') return c;
            if (c is >= '0' and <= '9') return c;
        }

        return k switch
        {
            "enter" or "return" => 0x0D,
            "tab" => 0x09,
            "esc" or "escape" => 0x1B,
            "space" => 0x20,
            "backspace" => 0x08,
            "delete" or "del" => 0x2E,
            "insert" => 0x2D,
            "home" => 0x24,
            "end" => 0x23,
            "pageup" or "pgup" => 0x21,
            "pagedown" or "pgdn" => 0x22,
            "up" => 0x26,
            "down" => 0x28,
            "left" => 0x25,
            "right" => 0x27,
            _ when k.StartsWith('f') && int.TryParse(k[1..], out var n) && n is >= 1 and <= 24 => (ushort)(0x70 + n - 1),
            _ => throw new ArgumentException($"unknown key \"{k}\""),
        };
    }
}
