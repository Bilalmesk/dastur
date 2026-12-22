using System.Runtime.InteropServices;
using System.Windows.Forms;
using Dastur.Core.Input;

namespace Dastur.Windows;

/// <summary>
/// Registers the library's chords with Windows and calls back when one is pressed.
///
/// Three things it is careful about, because a global hotkey is easy to get wrong:
/// RegisterHotKey must run on the thread that owns the window it registers against (Windows answers 1408
/// otherwise), so every registration is marshalled onto the listener thread; only one copy of Dastur may hold
/// the chords, so a named semaphore says which copy that is; and the listener can be suspended while a chord
/// is being captured, so pressing the chord to record it does not also run the skill already on it.
/// </summary>
public sealed class GlobalHotkeys : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;

    private readonly Dictionary<int, (HotkeyChord Chord, Action OnPress)> _handlers = new();
    private readonly object _gate = new();
    private readonly Semaphore _instance;
    private readonly ManualResetEventSlim _ready = new(false);
    private Thread? _thread;
    private HotkeyControl? _control;
    private int _nextId = 1;
    private volatile bool _suspended;
    private volatile bool _disposed;

    public GlobalHotkeys(string name = @"Global\Dastur.Hotkeys")
    {
        // A named semaphore rather than a mutex: ownership of a mutex belongs to the thread that took it, so
        // releasing it from another thread throws, and a second copy in the same process could take it again.
        // A semaphore is just a count, and the kernel drops it when the last handle closes.
        _instance = new Semaphore(1, 1, name, out var createdNew);
        IsPrimary = createdNew;
    }

    /// <summary>False when another copy of Dastur already owns the hotkeys.</summary>
    public bool IsPrimary { get; }

    /// <summary>Why the last Register failed, as Windows reported it.</summary>
    public string? LastError { get; private set; }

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
        if (!_ready.Wait(TimeSpan.FromSeconds(10)))
            throw new InvalidOperationException("the hotkey listener thread did not start");
    }

    /// <summary>Adds a chord. Returns false when Windows refused it, and says why in <see cref="LastError"/>.</summary>
    public bool Register(string chord, Action onPress)
    {
        if (!IsPrimary)
        {
            LastError = "another Dastur holds the hotkeys";
            return false;
        }

        var parsed = HotkeyChord.Parse(chord);
        Start();

        var control = _control ?? throw new InvalidOperationException("the listener has no window");
        var id = 0;
        var ok = false;
        var error = 0;

        // On the listener's own thread: RegisterHotKey rejects a window that belongs to another thread.
        control.Invoke(new Action(() =>
        {
            lock (_gate) id = _nextId++;
            ok = RegisterHotKey(control.Handle, id, (uint)(parsed.Modifiers | (HotkeyModifiers)MOD_NOREPEAT), parsed.VirtualKey);
            if (!ok) error = Marshal.GetLastWin32Error();
        }));

        if (!ok)
        {
            LastError = $"RegisterHotKey refused {parsed} with {error} ({Marshal.GetPInvokeErrorMessage(error)})";
            return false;
        }

        lock (_gate) _handlers[id] = (parsed, onPress);
        return true;
    }

    /// <summary>
    /// Takes a chord back. Teaching registers a key only while a lesson is being recorded, and a key that outlived the
    /// lesson would be a key that stops nothing and cannot be used for anything else.
    /// </summary>
    public bool Unregister(string chord)
    {
        var parsed = HotkeyChord.Parse(chord);
        var control = _control;
        if (control is null || control.IsDisposed) return false;

        int id = 0;
        lock (_gate)
        {
            foreach (var pair in _handlers)
                if (pair.Value.Chord.Equals(parsed)) { id = pair.Key; break; }
        }
        if (id == 0) return false;

        try
        {
            control.Invoke(new Action(() => UnregisterHotKey(control.Handle, id)));
        }
        catch
        {
            // The listener has gone; the chord went with it.
        }
        lock (_gate) _handlers.Remove(id);
        return true;
    }

    private void Loop()
    {
        _control = new HotkeyControl();
        _ = _control.Handle;                  // forces the handle to be created on this thread
        _control.Hotkey += OnHotkey;

        Application.Idle += Ready;
        Application.Run();

        Application.Idle -= Ready;
        _control.Dispose();
        _control = null;
    }

    private void Ready(object? sender, EventArgs e)
    {
        if (!_ready.IsSet) _ready.Set();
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

        var control = _control;
        if (control is not null && !control.IsDisposed)
        {
            try
            {
                control.Invoke(new Action(() =>
                {
                    lock (_gate)
                    {
                        foreach (var id in _handlers.Keys.ToList())
                            UnregisterHotKey(control.Handle, id);
                        _handlers.Clear();
                    }
                    Application.ExitThread();
                }));
            }
            catch
            {
                // The listener is already gone; nothing left to unregister.
            }
        }

        _thread?.Join(TimeSpan.FromSeconds(3));
        if (IsPrimary) { try { _instance.Release(); } catch { } }
        _instance.Dispose();
    }

    private sealed class HotkeyControl : Control
    {
        public event Action<int>? Hotkey;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY) Hotkey?.Invoke(m.WParam.ToInt32());
            base.WndProc(ref m);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
