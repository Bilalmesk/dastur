using System.Runtime.InteropServices;
using System.Windows.Forms;
using Dastur.Core.Input;

namespace Dastur.Windows;

/// <summary>
/// Registers the library's chords with Windows and calls back when one is pressed.
///
/// Two things it is careful about, because a global hotkey is easy to get wrong: only one copy of Dastur may
/// hold the hotkeys (a named mutex, so a second instance says so instead of stealing them), and the listener
/// can be suspended while a chord is being captured, so typing the chord into a field does not run a skill.
/// </summary>
public sealed class GlobalHotkeys : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int WM_CLOSE = 0x0010;
    private const uint MOD_NOREPEAT = 0x4000;

    private readonly Dictionary<int, (HotkeyChord Chord, Action OnPress)> _handlers = new();
    private readonly object _gate = new();
    private readonly Mutex _mutex;
    private Thread? _thread;
    private HotkeyWindow? _window;
    private readonly ManualResetEventSlim _ready = new(false);
    private int _nextId = 1;
    private volatile bool _suspended;
    private volatile bool _disposed;

    public GlobalHotkeys(string mutexName = @"Global\Dastur.Hotkeys")
    {
        _mutex = new Mutex(false, mutexName);
        try
        {
            IsPrimary = _mutex.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            IsPrimary = true;
        }
    }

    /// <summary>False when another copy of Dastur already owns the hotkeys.</summary>
    public bool IsPrimary { get; }

    public IReadOnlyList<string> Registered
    {
        get { lock (_gate) return _handlers.Values.Select(h => h.Chord.ToString()).ToList(); }
    }

    /// <summary>
    /// Stops firing while a chord is being captured for the library, so pressing ctrl+alt+1 to record it does
    /// not also run the skill that is already on ctrl+alt+1.
    /// </summary>
    public bool Suspended
    {
        get => _suspended;
        set => _suspended = value;
    }

    public void Start()
    {
        if (_thread is not null) return;
        _thread = new Thread(Loop) { IsBackground = true, Name = "dastur-hotkeys" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _ready.Wait(TimeSpan.FromSeconds(5));
    }

    /// <summary>Adds a chord. Returns false when Windows refused it because another program already owns it.</summary>
    public bool Register(string chord, Action onPress)
    {
        if (!IsPrimary) return false;
        var parsed = HotkeyChord.Parse(chord);
        Start();

        lock (_gate)
        {
            var id = _nextId++;
            var ok = RegisterHotKey(_window!.Handle, id, (uint)(parsed.Modifiers | (HotkeyModifiers)MOD_NOREPEAT), parsed.VirtualKey);
            if (!ok) return false;
            _handlers[id] = (parsed, onPress);
            return true;
        }
    }

    private void Loop()
    {
        _window = new HotkeyWindow();
        _window.CreateHandle(new CreateParams { Caption = "dastur-hotkeys" });
        _window.Hotkey += OnHotkey;
        _ready.Set();
        Application.Run();
        _window.DestroyHandle();
    }

    private void OnHotkey(int id)
    {
        if (_suspended) return;

        (HotkeyChord Chord, Action OnPress) handler;
        lock (_gate)
        {
            if (!_handlers.TryGetValue(id, out handler)) return;
        }

        // Off the message thread, so a run cannot block the next hotkey.
        Task.Run(handler.OnPress);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        lock (_gate)
        {
            if (_window is not null)
                foreach (var id in _handlers.Keys.ToList())
                    UnregisterHotKey(_window.Handle, id);
            _handlers.Clear();
        }

        if (_window?.Handle is { } handle && handle != IntPtr.Zero)
            PostMessage(handle, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

        _thread?.Join(TimeSpan.FromSeconds(2));
        if (IsPrimary) { try { _mutex.ReleaseMutex(); } catch { } }
        _mutex.Dispose();
    }

    private sealed class HotkeyWindow : NativeWindow
    {
        public event Action<int>? Hotkey;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY) Hotkey?.Invoke(m.WParam.ToInt32());
            if (m.Msg == WM_CLOSE) { Application.ExitThread(); return; }
            base.WndProc(ref m);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

}
