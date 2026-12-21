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
