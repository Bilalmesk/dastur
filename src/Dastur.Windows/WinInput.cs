using System.Runtime.InteropServices;
using Dastur.Core.Replay;

namespace Dastur.Windows;

/// <summary>Sends real keyboard and mouse input through SendInput, the same way a person's hardware arrives.</summary>
public sealed class WinInput : IInputSink
{
    public void TypeText(string text)
    {
        foreach (var ch in text)
        {
            var inputs = new[]
            {
                UnicodeInput(ch, down: true),
                UnicodeInput(ch, down: false),
            };
            Send(inputs);
        }
    }

    public void PressKeys(IReadOnlyList<string> keys)
    {
        var (mods, key) = Parse(keys);
        var inputs = new List<INPUT>();
        foreach (var m in mods) inputs.Add(Vk(m, down: true));
        inputs.Add(Vk(key, down: true));
        inputs.Add(Vk(key, down: false));
        for (var i = mods.Count - 1; i >= 0; i--) inputs.Add(Vk(mods[i], down: false));
        Send(inputs.ToArray());
    }

    public void Click(int x, int y)
    {
        SetCursorPos(x, y);
        var inputs = new[]
        {
            MouseInput(MOUSEEVENTF_LEFTDOWN),
            MouseInput(MOUSEEVENTF_LEFTUP),
        };
        Send(inputs);
    }

    private static (List<ushort> Mods, ushort Key) Parse(IReadOnlyList<string> keys)
    {
        var mods = new List<ushort>();
        ushort key = 0;
        foreach (var raw in keys)
        {
            var k = raw.Trim().ToLowerInvariant();
            switch (k)
            {
                case "ctrl" or "control": mods.Add(VK_CONTROL); break;
                case "shift": mods.Add(VK_SHIFT); break;
                case "alt": mods.Add(VK_MENU); break;
                case "win" or "windows" or "meta": mods.Add(VK_LWIN); break;
                default: key = VkFor(k); break;
            }
        }
        if (key == 0) throw new ArgumentException($"no key in {string.Join("+", keys)}");
        return (mods, key);
    }

    internal static ushort VkFor(string k)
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
            "pageup" => 0x21,
            "pagedown" => 0x22,
            "up" => 0x26,
            "down" => 0x28,
            "left" => 0x25,
            "right" => 0x27,
            _ when k.StartsWith('f') && int.TryParse(k[1..], out var n) && n is >= 1 and <= 24 => (ushort)(0x70 + n - 1),
            _ => throw new ArgumentException($"unknown key {k}"),
        };
    }

    private const ushort VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_LWIN = 0x5B;
    private const uint INPUT_KEYBOARD = 1, INPUT_MOUSE = 0, KEYEVENTF_KEYUP = 0x0002, KEYEVENTF_UNICODE = 0x0004;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002, MOUSEEVENTF_LEFTUP = 0x0004;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT { public uint type; public InputUnion U; }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    private static INPUT Vk(ushort vk, bool down) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = down ? 0u : KEYEVENTF_KEYUP } },
    };

    private static INPUT UnicodeInput(char ch, bool down) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion
        {
            ki = new KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = KEYEVENTF_UNICODE | (down ? 0u : KEYEVENTF_KEYUP) },
        },
    };

    private static INPUT MouseInput(uint flags) => new()
    {
        type = INPUT_MOUSE,
        U = new InputUnion { mi = new MOUSEINPUT { dwFlags = flags } },
    };

    private static void Send(INPUT[] inputs)
    {
        var size = Marshal.SizeOf<INPUT>();
        var sent = SendInput((uint)inputs.Length, inputs, size);
        if (sent != inputs.Length) throw new InvalidOperationException($"SendInput sent {sent} of {inputs.Length} events");
    }
}
