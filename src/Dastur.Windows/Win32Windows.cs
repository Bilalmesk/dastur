using System.Runtime.InteropServices;
using System.Text;

namespace Dastur.Windows;

/// <summary>
/// Which windows are on screen, answered by Windows itself.
///
/// UI Automation can answer this too, and it is the wrong tool for it: every call walks every top-level window and
/// asks each one's provider for its children, which on a fresh process can stall for tens of seconds behind a single
/// busy program. A skill that waits for a window asks this question every 25 ms, so that stall lands in the run and
/// reads as the app being slow. Enumerating window handles is a few microseconds and cannot block on another program.
/// UI Automation is still what finds a control; this only answers "is that window up yet".
/// </summary>
internal static class Win32Windows
{
    private delegate bool EnumProc(nint hwnd, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumProc callback, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hwnd, StringBuilder text, int max);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hwnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint hwnd, int cmd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint hwnd);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint attachTo, bool on);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    private const int SwRestore = 9;

    /// <summary>Every visible top-level window: its handle, its title as Windows holds it, and the process that owns it.</summary>
    public static IReadOnlyList<(nint Handle, string Title, int Pid)> Visible()
    {
        var found = new List<(nint, string, int)>();
        try
        {
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;

                var title = "";
                var length = GetWindowTextLength(hwnd);
                if (length > 0)
                {
                    var text = new StringBuilder(length + 1);
                    if (GetWindowText(hwnd, text, text.Capacity) > 0) title = text.ToString();
                }

                GetWindowThreadProcessId(hwnd, out var pid);
                found.Add((hwnd, title, (int)pid));
                return true;
            }, nint.Zero);
        }
        catch
        {
            // A window that goes away while the list is being taken is not an error: the caller asks again in 25 ms.
        }
        return found;
    }

    /// <summary>The handle of a window of this process whose title contains the text, or zero when there is none.</summary>
    public static nint Find(int pid, string titleContains)
    {
        foreach (var window in Visible())
        {
            if (window.Pid != pid) continue;
            if (!window.Title.Contains(titleContains, StringComparison.OrdinalIgnoreCase)) continue;
            return window.Handle;
        }
        return nint.Zero;
    }

    /// <summary>The title of the window in front, which is the one a click would land on.</summary>
    public static string ForegroundTitle()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == nint.Zero) return "";
            var length = GetWindowTextLength(hwnd);
            if (length <= 0) return "";
            var text = new StringBuilder(length + 1);
            return GetWindowText(hwnd, text, text.Capacity) > 0 ? text.ToString() : "";
        }
        catch
        {
            return "";
        }
    }

    /// <summary>
    /// Puts a window in front. Windows only lets the thread that owns the foreground window hand focus on, so when the
    /// plain call is refused this joins that thread for the length of the call - which is what a person's click
    /// effectively does, and without it a window that is behind stays behind and takes the click meant for another.
    /// </summary>
    public static bool BringToFront(nint hwnd)
    {
        if (hwnd == nint.Zero) return false;
        try
        {
            if (IsIconic(hwnd)) ShowWindow(hwnd, SwRestore);
            if (GetForegroundWindow() == hwnd) return true;
            if (SetForegroundWindow(hwnd) && GetForegroundWindow() == hwnd) return true;

            var front = GetForegroundWindow();
            var frontThread = front == nint.Zero ? 0 : GetWindowThreadProcessId(front, out _);
            var thisThread = GetCurrentThreadId();
            if (frontThread != 0 && frontThread != thisThread && AttachThreadInput(thisThread, frontThread, true))
            {
                try { SetForegroundWindow(hwnd); }
                finally { AttachThreadInput(thisThread, frontThread, false); }
            }
            return GetForegroundWindow() == hwnd;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>The program behind a window, without its extension, or empty when the process has already gone.</summary>
    public static string ProcessNameOf(int pid)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(pid);
            return process.ProcessName;
        }
        catch
        {
            return "";
        }
    }
}
