using System.Runtime.InteropServices;

namespace Dastur.Windows;

/// <summary>
/// Waits for the person to press the left mouse button, and says where they pressed.
///
/// This is how a person points at the control a step should have used: the window gets out of the way, they click the
/// thing they meant, and what they clicked is read from the accessibility tree at that point. A picker that asked them to
/// describe the control instead would be asking them to do the work the app exists to do.
///
/// Polled rather than hooked on purpose: a hook would have to be installed and removed around a single click, and the
/// recorder's hook is for capturing a whole task. A press that is already down when this starts is ignored, so the click
/// that opened the picker does not count as the answer to it.
/// </summary>
public static class ClickPicker
{
    private const int VK_LBUTTON = 0x01;

    /// <summary>
    /// Blocks until the left button goes down, or the time runs out. Returns the screen point, or null on timeout.
    /// Call it off the UI thread.
    /// </summary>
    public static (int X, int Y)? WaitForClick(TimeSpan timeout, int pollMs = 40)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();

        // Let go of a press that is already happening: the click that started this must not be its own answer.
        while (Down() && clock.Elapsed < timeout) Thread.Sleep(pollMs);

        while (clock.Elapsed < timeout)
        {
            if (Down() && GetCursorPos(out var point)) return (point.X, point.Y);
            Thread.Sleep(pollMs);
        }
        return null;
    }

    private static bool Down() => (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;

    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT point);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }
}
