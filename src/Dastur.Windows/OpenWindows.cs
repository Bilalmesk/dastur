using System.Runtime.InteropServices;
using System.Text;

namespace Dastur.Windows;

/// <summary>
/// The titles of the windows a person has open. Read with a timeout on every window, because this is asked when a
/// run has stopped responding and is meant to name what was on the screen: one stuck window must not hang the answer.
/// </summary>
public static class OpenWindows
{
    private const int Max = 40;
    private const uint WmGetText = 0x000D;
    private const uint SmtoAbortIfHung = 0x0002;

    public static IReadOnlyList<string> Titles()
    {
        var titles = new List<string>();
        try
        {
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                var text = new StringBuilder(512);
                var got = SendMessageTimeout(hwnd, WmGetText, (IntPtr)text.Capacity, text, SmtoAbortIfHung, 150, out _);
                if (got != IntPtr.Zero)
                {
                    var title = text.ToString().Trim();
                    if (title.Length > 0 && !titles.Contains(title, StringComparer.OrdinalIgnoreCase)) titles.Add(title);
                }
                return titles.Count < Max;
            }, IntPtr.Zero);
        }
        catch
        {
            // A list of windows that cannot be read is not a reason to lose the sentence about the run.
        }
        return titles;
    }

    private delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumProc proc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr wParam, StringBuilder lParam,
        uint flags, uint timeout, out IntPtr result);
}
