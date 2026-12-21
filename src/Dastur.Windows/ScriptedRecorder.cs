using System.Diagnostics;
using Dastur.Core.Capture;
using Dastur.Core.Model;
using Dastur.Core.Targeting;

namespace Dastur.Windows;

/// <summary>
/// Records a task without a human at the keyboard, by performing the actions for real and observing the
/// same way the hook recorder does. Used by the end-to-end test so the recording in CI goes through the
/// same compiler as a recording made by hand.
/// </summary>
public sealed class ScriptedRecorder : IDisposable
{
    private readonly UiaObserver _observer = new();
    private readonly UiaResolver _resolver = new();
    private readonly WinInput _input = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Recording _recording = new();

    public ScriptedRecorder(string label)
    {
        _recording.Machine = Environment.MachineName;
        _recording.Windows = Environment.OSVersion.VersionString;
        _recording.StartedAt = DateTimeOffset.UtcNow;
        _recording.Screen = label;
        var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
        _recording.ScreenWidth = bounds.Width;
        _recording.ScreenHeight = bounds.Height;
        _recording.DpiScale = DpiOf();
    }

    public Recording Recording => _recording;

    /// <summary>The scale Windows is drawing at, which is what makes a recorded position mean something.</summary>
    internal static double DpiOf()
    {
        try
        {
            using var graphics = System.Drawing.Graphics.FromHwnd(IntPtr.Zero);
            return graphics.DpiX / 96.0;
        }
        catch
        {
            return 1.0;
        }
    }

    /// <summary>Starts a process, waits for its window, brings it forward and records that as the first event.</summary>
    public WindowInfo Launch(string exe, string windowTitleContains, int timeoutMs = 20000)
    {
        var exeName = Path.GetFileNameWithoutExtension(exe);
        _recording.Events.Add(new RecordedEvent
        {
            Kind = EventKind.Launch,
            Process = exe,
            TsMs = _clock.ElapsedMilliseconds,
        });

        using var started = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });

        var start = _clock.ElapsedMilliseconds;
        while (_clock.ElapsedMilliseconds - start < timeoutMs)
        {
            // The process that was just started, not any process with that name: a leftover instance on its way out
            // still answers to the name for a moment, and its window is not the one to click in.
            var found = started is not null
                ? _observer.FindWindow(started.Id, windowTitleContains)
                : _observer.FindWindow(exeName, windowTitleContains);
            if (found is not null)
            {
                var (_, info) = found.Value;
                // Windows itself, and then check it worked: a window that is not in front takes no clicks, and a
                // recording of a click that went to another program is worse than a recording that failed.
                Win32Windows.BringToFront(Win32Windows.Find(started?.Id ?? 0, windowTitleContains));
                Thread.Sleep(150);
                _recording.Events.Add(new RecordedEvent
                {
                    Kind = EventKind.WindowFocus,
                    Window = info,
                    TsMs = _clock.ElapsedMilliseconds,
                });
                return info;
            }
            Thread.Sleep(50);
        }
        var seen = string.Join("; ", _observer.TopLevelTitles().Take(12));
        throw new TimeoutException(
            $"{exe} did not show a window containing \"{windowTitleContains}\" within {timeoutMs} ms. " +
            $"Windows on screen were: {seen}");
    }

    /// <summary>Focuses a control and types into it with real keystrokes, then records the text as one run.</summary>
    public void TypeInto(ElementTarget target, string text)
    {
        BringForward();
        var found = Find(target);
        _resolver.Focus(found, out _);
        Thread.Sleep(80);
        _input.TypeText(text);
        Thread.Sleep(120);

        var focused = _observer.FocusedElement() ?? found.Target;
        _recording.Events.Add(new RecordedEvent
        {
            Kind = EventKind.ElementFocus,
            Element = focused,
            Window = _observer.ForegroundWindow(),
            TsMs = _clock.ElapsedMilliseconds,
        });
        _recording.Events.Add(new RecordedEvent
        {
            Kind = EventKind.KeyText,
            Element = focused,
            Text = text,
            Window = _observer.ForegroundWindow(),
            TsMs = _clock.ElapsedMilliseconds,
        });
    }

    /// <summary>
    /// Clicks a control at its centre with real mouse input, then records what was under the cursor.
    ///
    /// A window that has only just appeared is still laying itself out, so a click sent at the control's position can
    /// land on the form behind it - and the compiler then records a focus on a pane where the person pressed a button.
    /// A person clicks what they see and tries again if nothing happens, so this does too: it looks at what the click
    /// actually landed on, clicks again if it was not the control, and says what it found if it never gets there.
    /// </summary>
    public void Click(ElementTarget target)
    {
        BringForward();
        var found = Find(target);
        ElementTarget? under = null;

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var bounds = found.Target.LastBounds ?? throw new InvalidOperationException($"{target.Describe()} has no bounds");
            _input.Click(bounds.CenterX, bounds.CenterY);
            Thread.Sleep(150);

            under = _observer.ElementAt(bounds.CenterX, bounds.CenterY);
            if (under is not null && LandedOn(under, found.Target)) break;

            // It moved while it was being clicked, or something came in front of it: bring it forward, find it again
            // and try once more. A person would do the same rather than click into a window that is not on top.
            under = null;
            Thread.Sleep(200);
            BringForward();
            found = Find(target);
        }

        if (under is null || !LandedOn(under, found.Target))
        {
            var bounds = found.Target.LastBounds;
            var where = bounds is null ? "no known position" : $"{bounds.CenterX},{bounds.CenterY} on a {_recording.ScreenWidth}x{_recording.ScreenHeight} screen";
            var front = _observer.ForegroundWindow();
            throw new InvalidOperationException(
                $"the click on {target.Describe()} at {where} landed on {under?.Describe() ?? "nothing"}, " +
                $"so it was not recorded; the window in front was \"{front?.Title ?? "none"}\"");
        }

        // A click on a button's own words is a click on the button: what gets recorded is the control, not the text
        // inside it, or the skill would be taught to click a label.
        var recorded = string.Equals(under.ControlType, found.Target.ControlType, StringComparison.OrdinalIgnoreCase)
                       && (SameId(under, found.Target) || SameName(under, found.Target))
            ? under
            : found.Target;

        _recording.Events.Add(new RecordedEvent
        {
            Kind = EventKind.Click,
            Element = recorded,
            Window = _observer.ForegroundWindow(),
            TsMs = _clock.ElapsedMilliseconds,
        });
    }

    /// <summary>Whether a click at this point landed on the control that was meant, or on something inside it.</summary>
    private static bool LandedOn(ElementTarget under, ElementTarget wanted)
    {
        if (Same(under, wanted)) return true;
        foreach (var ancestor in under.Path)
        {
            if (!string.Equals(ancestor.ControlType, wanted.ControlType, StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrEmpty(wanted.Name) && string.Equals(ancestor.Name, wanted.Name, StringComparison.Ordinal)) return true;
            if (!string.IsNullOrEmpty(wanted.AutomationId)
                && string.Equals(ancestor.AutomationId, wanted.AutomationId, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static bool Same(ElementTarget a, ElementTarget b) =>
        string.Equals(a.ControlType, b.ControlType, StringComparison.OrdinalIgnoreCase)
        && (SameId(a, b) || SameName(a, b));

    private static bool SameId(ElementTarget a, ElementTarget b) =>
        !string.IsNullOrEmpty(a.AutomationId) && !string.IsNullOrEmpty(b.AutomationId)
        && string.Equals(a.AutomationId, b.AutomationId, StringComparison.OrdinalIgnoreCase);

    private static bool SameName(ElementTarget a, ElementTarget b) =>
        !string.IsNullOrEmpty(a.Name) && !string.IsNullOrEmpty(b.Name)
        && string.Equals(a.Name, b.Name, StringComparison.Ordinal);

    /// <summary>
    /// Puts the window this recording is about in front before touching it. A click and a keystroke go wherever the
    /// desktop is at that moment, and something coming to the front mid-recording turns a click on a button into a
    /// click on whatever covered it.
    /// </summary>
    private void BringForward()
    {
        var wanted = _recording.Events.LastOrDefault(e => e.Window is not null)?.Window?.Title;
        if (string.IsNullOrEmpty(wanted)) return;

        for (var attempt = 0; attempt < 6; attempt++)
        {
            if (Win32Windows.ForegroundTitle().Contains(wanted, StringComparison.OrdinalIgnoreCase)) return;
            foreach (var window in Win32Windows.Visible())
            {
                if (!window.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)) continue;
                Win32Windows.BringToFront(window.Handle);
                break;
            }
            Thread.Sleep(120);
        }
    }

    private FoundElement Find(ElementTarget target)
    {
        var match = ElementMatcher.Choose(target, _resolver.Find(target));
        if (match.Status != MatchStatus.Unique || match.Element is null)
            throw new InvalidOperationException($"cannot find {target.Describe()}: {match.Detail}");
        return match.Element;
    }

    public void Dispose()
    {
        _observer.Dispose();
        _resolver.Dispose();
    }
}
