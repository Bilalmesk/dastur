using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Dastur.Core.Capture;
using Dastur.Core.Model;

namespace Dastur.Windows;

/// <summary>
/// Watches what the user actually does: keystrokes, clicks and window changes, each observed through UI
/// Automation at the moment it happens. Everything it produces goes into the same RecordedEvent stream the
/// compiler reads, so a recording made here and one made by a script are the same kind of object.
/// </summary>
public sealed class HookRecorder : IDisposable
{
    private readonly UiaObserver _observer = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>
    /// The clock the events are stamped with. A caller that wants to know whether the person has gone quiet has to ask
    /// the same clock, or it compares its own uptime against a stopwatch that started when recording did and reads every
    /// pause as the beginning of time.
    /// </summary>
    public long ElapsedMs => _clock.ElapsedMilliseconds;
    private readonly Recording _recording = new();
    private readonly object _gate = new();
    private readonly List<ushort> _mods = new();
    private IntPtr _keyboardHook, _mouseHook;
    // The hooks call back into managed code, so the delegates have to stay reachable for as long as the
    // hooks are installed. Without these fields the GC is free to collect them mid-recording.
    private readonly HookProc _keyProc;
    private readonly HookProc _mouseProc;
    private Thread? _poll;
    private volatile bool _running;
    private string _lastWindow = "";
    private string _lastFocus = "";

    private const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    private const int WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104, WM_LBUTTONUP = 0x0202;

    public HookRecorder()
    {
        _keyProc = KeyProc;
        _mouseProc = MouseProc;
    }

    public Recording Recording => _recording;

    /// <summary>
    /// Each event as it happens, for a watcher that cuts the day into tasks rather than recording one. The recording is
    /// still filled in as before, so a person who watches and then teaches gets both from the same hook.
    /// </summary>
    public event Action<RecordedEvent>? Recorded;
    public bool IsRecording => _running;

    public IReadOnlyList<RecordedEvent> Events
    {
        get { lock (_gate) return _recording.Events.ToList(); }
    }

    public void Start()
    {
        _recording.Machine = Environment.MachineName;
        _recording.Windows = Environment.OSVersion.VersionString;
        _recording.StartedAt = DateTimeOffset.UtcNow;
        _running = true;

        _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc, GetModuleHandle(null), 0);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, GetModuleHandle(null), 0);
        if (_keyboardHook == IntPtr.Zero || _mouseHook == IntPtr.Zero)
            throw new InvalidOperationException($"could not install hooks (keyboard {_keyboardHook}, mouse {_mouseHook})");

        ObserveWindow();
        _poll = new Thread(PollLoop) { IsBackground = true, Name = "dastur-observer" };
        _poll.Start();
    }

    public void Stop()
    {
        _running = false;
        if (_keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHook);
        if (_mouseHook != IntPtr.Zero) UnhookWindowsHookEx(_mouseHook);
        _keyboardHook = _mouseHook = IntPtr.Zero;
    }

    private void PollLoop()
    {
        while (_running)
        {
            try
            {
                ObserveWindow();
                ObserveFocus();
            }
            catch
            {
                // The desktop can change under us mid-read; the next tick catches up.
            }
            Thread.Sleep(120);
        }
    }

    private void ObserveWindow()
    {
        var window = _observer.ForegroundWindow();
        if (window is null) return;
        var key = window.Process + "|" + window.Title;
        if (key == _lastWindow) return;
        _lastWindow = key;
        Add(new RecordedEvent { Kind = EventKind.WindowFocus, Window = window });
    }

    private void ObserveFocus()
    {
        var focused = _observer.FocusedElement();
        if (focused is null) return;
        var key = (focused.AutomationId ?? "") + "|" + (focused.Name ?? "") + "|" + (focused.ControlType ?? "");
        if (key == _lastFocus) return;
        _lastFocus = key;
        Add(new RecordedEvent
        {
            Kind = EventKind.ElementFocus,
            Element = focused,
            Window = _observer.ForegroundWindow(),
        });
    }

    private IntPtr KeyProc(int code, IntPtr wParam, IntPtr lParam)
    {
        // Nothing typed into Dastur's own window is part of the task. The name of the skill is typed in the bar while
        // the lesson is running, and without this those keystrokes became a step: replaying the skill would type its own
        // name into the window instead of doing the work. The same for a click on the Stop button.
        if (code >= 0 && _running && !InOurOwnWindow())
        {
            var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            var isDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
            TrackModifier(info.vkCode, isDown);
            if (isDown) RecordKey(info);
        }
        return CallNextHookEx(_keyboardHook, code, wParam, lParam);
    }

    private void TrackModifier(uint vk, bool down)
    {
        var isMod = vk is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5;
        if (!isMod) return;
        var normalized = vk switch
        {
            0xA0 or 0xA1 => (ushort)0x10,
            0xA2 or 0xA3 => (ushort)0x11,
            0xA4 or 0xA5 => (ushort)0x12,
            _ => (ushort)vk,
        };
        if (down)
        {
            if (!_mods.Contains(normalized)) _mods.Add(normalized);
        }
        else
        {
            _mods.Remove(normalized);
        }
    }

    private void RecordKey(KBDLLHOOKSTRUCT info)
    {
        if (info.vkCode is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5) return;

        // A character that arrives without a virtual key carries itself in the scan code: that is how injected
        // Unicode input arrives, and how an input method hands over Arabic. Without this branch a person typing
        // Arabic would be recorded as typing nothing at all.
        if (info.vkCode is 0 or 0xE7 && info.scanCode is > 0 and <= 0xFFFF)
        {
            var typed = (char)info.scanCode;
            if (!char.IsControl(typed))
            {
                Add(new RecordedEvent
                {
                    Kind = EventKind.KeyText,
                    Text = typed.ToString(),
                    Element = _observer.FocusedElement(),
                    Window = _observer.ForegroundWindow(),
                });
            }
            return;
        }

        // Ctrl+Alt+Q ends the recording and is not itself recorded.
        if (_mods.Contains(0x11) && _mods.Contains(0x12) && info.vkCode == 0x51)
        {
            _running = false;
            return;
        }

        var window = _observer.ForegroundWindow();
        var focused = _observer.FocusedElement();
        var chord = ChordName(info.vkCode);

        if (_mods.Count > 0 || chord is not null)
        {
            var keys = _mods.Select(ModName).ToList();
            keys.Add(chord ?? ((char)info.vkCode).ToString().ToLowerInvariant());
            Add(new RecordedEvent { Kind = EventKind.KeyChord, Keys = keys, Element = focused, Window = window });
            return;
        }

        var text = ToText(info.vkCode, info.scanCode);
        if (string.IsNullOrEmpty(text)) return;
        Add(new RecordedEvent { Kind = EventKind.KeyText, Text = text, Element = focused, Window = window });
    }

    private static string ModName(ushort vk) => vk switch
    {
        0x10 => "shift",
        0x11 => "ctrl",
        0x12 => "alt",
        0x5B or 0x5C => "win",
        _ => "ctrl",
    };

    private static string? ChordName(uint vk) => vk switch
    {
        0x0D => "enter",
        0x09 => "tab",
        0x1B => "esc",
        0x08 => "backspace",
        0x2E => "delete",
        0x25 => "left",
        0x26 => "up",
        0x27 => "right",
        0x28 => "down",
        0x24 => "home",
        0x23 => "end",
        0x21 => "pageup",
        0x22 => "pagedown",
        >= 0x70 and <= 0x87 => "f" + (vk - 0x70 + 1),
        _ => null,
    };

    private static string ToText(uint vk, uint scan)
    {
        var state = new byte[256];
        if (!GetKeyboardState(state)) return "";
        var sb = new StringBuilder(8);
        var n = ToUnicode(vk, scan, state, sb, sb.Capacity, 0);
        if (n <= 0) return "";
        var s = sb.ToString();
        if (s.Length == 1 && char.IsControl(s[0])) return "";
        return s;
    }

    private IntPtr MouseProc(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && _running && wParam == (IntPtr)WM_LBUTTONUP && !InOurOwnWindow())
        {
            if (GetCursorPos(out var pt))
            {
                var element = _observer.ElementAt(pt.X, pt.Y);
                if (element is not null)
                {
                    Add(new RecordedEvent
                    {
                        Kind = EventKind.Click,
                        Element = element,
                        Window = _observer.ForegroundWindow(),
                    });
                }
            }
        }
        return CallNextHookEx(_mouseHook, code, wParam, lParam);
    }

    /// <summary>
    /// Whether the window in front is Dastur's own. The lesson runs while the person types the skill's name into the bar
    /// and presses Stop, and both of those are input the hook sees; recording them puts the window's own controls into
    /// the skill.
    /// </summary>
    private static bool InOurOwnWindow()
    {
        try
        {
            var handle = GetForegroundWindow();
            if (handle == IntPtr.Zero) return false;
            GetWindowThreadProcessId(handle, out var pid);
            return pid == Environment.ProcessId;
        }
        catch
        {
            // A hook that cannot tell must not swallow the person's input: recording it is the smaller fault.
            return false;
        }
    }

    private void Add(RecordedEvent e)
    {
        lock (_gate)
        {
            e.TsMs = _clock.ElapsedMilliseconds;
            _recording.Events.Add(e);
        }

        // Outside the lock: a listener that posts to the window must never be able to stall the hook, which is the
        // thread Windows calls for every keystroke on the machine.
        try { Recorded?.Invoke(e); }
        catch { /* a watcher that throws must not break typing */ }
    }

    public void Dispose()
    {
        Stop();
        _observer.Dispose();
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")] private static extern bool GetKeyboardState(byte[] state);
    [DllImport("user32.dll")] private static extern int ToUnicode(uint vk, uint scan, byte[] state, StringBuilder buf, int cc, uint flags);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT pt);
}
