using System.Runtime.InteropServices;
using System.Text;

namespace Dastur.Windows;

/// <summary>
/// The programs a person has open, named the way they would name them.
///
/// Window titles are not that: the runner's own helper window is called
/// "C:\ProgramData\GitHub\HostedComputeAgent\hosted-compute-agent", and a sentence about a stuck run that contains a
/// path is a sentence a person cannot use - it names a folder, not the thing they were looking at. The process name is
/// short, stable and recognisable. Read with a timeout on every window, because this is asked when a run has stopped
/// responding: one stuck window must not hang the answer.
/// </summary>
public static class OpenWindows
{
    private const int Max = 40;
    private const uint WmGetText = 0x000D;
    private const uint SmtoAbortIfHung = 0x0002;

    public static IReadOnlyList<string> Names()
    {
        var names = new List<string>();
        try
        {
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                // A window with no text at all is not a window a person is looking at: hidden frames, tooltips and the
                // shell's own furniture all come through this list otherwise.
                var text = new StringBuilder(512);
                var got = SendMessageTimeout(hwnd, WmGetText, (IntPtr)text.Capacity, text, SmtoAbortIfHung, 150, out _);
                if (got == IntPtr.Zero || text.ToString().Trim().Length == 0) return true;

                var name = ProgramOf(hwnd);
                if (name.Length > 0 && !names.Contains(name, StringComparer.OrdinalIgnoreCase)) names.Add(name);
                return names.Count < Max;
            }, IntPtr.Zero);
        }
        catch
        {
            // A list of windows that cannot be read is not a reason to lose the sentence about the run.
        }
        return names;
    }

    /// <summary>The program behind a window, as a person would say it: "Notepad", not the document it has open.</summary>
    private static string ProgramOf(IntPtr hwnd)
    {
        try
        {
            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0) return "";
            using var process = System.Diagnostics.Process.GetProcessById((int)pid);
            return process.ProcessName;
        }
        catch
        {
            return "";
        }
    }

    private delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumProc proc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr wParam, StringBuilder lParam,
        uint flags, uint timeout, out IntPtr result);
}
