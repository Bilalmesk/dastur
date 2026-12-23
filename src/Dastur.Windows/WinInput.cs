using System.Runtime.InteropServices;
using Dastur.Core.Input;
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

    public void Click(int x, int y) => Click(x, y, 0);

    /// <summary>
    /// A click that stays down for <paramref name="holdMs"/> before coming up.
    ///
    /// A zero-length press is not what a hand does, and anything that watches the button by asking whether it is down -
    /// the "point at the control" picker asks every 40 ms - can miss it entirely. A person's press lasts something like
    /// a tenth of a second; a check that wants to be seen by the same code a person is seen by has to press for about
    /// as long.
    /// </summary>
    public void Click(int x, int y, int holdMs)
    {
        SetCursorPos(x, y);
        if (holdMs <= 0)
        {
            var inputs = new[]
            {
                MouseInput(MOUSEEVENTF_LEFTDOWN),
                MouseInput(MOUSEEVENTF_LEFTUP),
            };
            Send(inputs);
            return;
        }

        Send(new[] { MouseInput(MOUSEEVENTF_LEFTDOWN) });
        Thread.Sleep(holdMs);
        Send(new[] { MouseInput(MOUSEEVENTF_LEFTUP) });
    }

    private static (List<ushort> Mods, ushort Key) Parse(IReadOnlyList<string> keys) => KeyChord.Parse(keys);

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
