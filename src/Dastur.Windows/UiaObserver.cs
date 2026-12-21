using System.Runtime.InteropServices;
using FlaUI.UIA3;
using Dastur.Core.Model;

namespace Dastur.Windows;

/// <summary>Reads what is on screen right now: the element under a point, the focused element, the foreground window.</summary>
public sealed class UiaObserver : IDisposable
{
    private readonly UIA3Automation _automation = new();

    public ElementTarget? ElementAt(int x, int y)
    {
        var el = Uia.Safe(() => _automation.FromPoint(new System.Drawing.Point(x, y)));
        return el is null ? null : Uia.ToTarget(el);
    }

    public ElementTarget? FocusedElement()
    {
        var el = Uia.Safe(() => _automation.FocusedElement());
        return el is null ? null : Uia.ToTarget(el);
    }

    public WindowInfo? ForegroundWindow()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return null;
        var el = Uia.Safe(() => _automation.FromHandle(hwnd));
        if (el is null) return null;
        var pid = Uia.Safe(() => el.Properties.ProcessId.ValueOrDefault);
        var bounds = Uia.Safe(() => el.Properties.BoundingRectangle.ValueOrDefault);
        return new WindowInfo
        {
            Process = Uia.ProcessName(pid),
            Title = Uia.Safe(() => el.Properties.Name.ValueOrDefault) ?? "",
            ClassName = Uia.Safe(() => el.Properties.ClassName.ValueOrDefault) ?? "",
            Bounds = bounds.Width > 0
                ? new Bounds { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height }
                : null,
        };
    }

    /// <summary>
    /// The controls in the window in front, as a list a model can choose from by number. Only things a person
    /// could name are offered: a control with no name and no automation id is not something a model should pick.
    /// </summary>
    public IReadOnlyList<ElementTarget> Controls(int max = 400)
    {
        var list = new List<ElementTarget>();
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return list;

        var root = Uia.Safe(() => _automation.FromHandle(hwnd));
        if (root is null) return list;

        var all = Uia.Safe(() => root.FindAllDescendants());
        if (all is null) return list;

        foreach (var element in all)
        {
            var target = Uia.Safe(() => Uia.ToTarget(element));
            if (target is null) continue;
            if (string.IsNullOrEmpty(target.Name) && string.IsNullOrEmpty(target.AutomationId)) continue;
            if (target.ControlType is "Pane" or "Group" or "Custom" or "Document") continue;
            list.Add(target);
            if (list.Count >= max) break;
        }
        return list;
    }

    public IReadOnlyList<string> TopLevelTitles() =>
        Win32Windows.Visible()
            .Select(w => w.Title)
            .Where(title => !string.IsNullOrWhiteSpace(title))
            .ToList();


    /// <summary>
    /// Finds the window of the process that was just started, by its id rather than by its name. A process that is on
    /// its way out still has windows for a moment, and matching by name can hand back the one that is closing instead
    /// of the one that was just opened - a click at its coordinates then lands on nothing.
    /// </summary>
    public (FlaUI.Core.AutomationElements.AutomationElement Element, WindowInfo Info)? FindWindow(int pid, string titleContains)
    {
        foreach (var found in Win32Windows.Visible())
        {
            if (found.Pid != pid) continue;
            var title = found.Title;
            if (!title.Contains(titleContains, StringComparison.OrdinalIgnoreCase)) continue;

            var w = Uia.Safe(() => _automation.FromHandle(found.Handle));
            if (w is null) continue;
            var bounds = Uia.Safe(() => w.Properties.BoundingRectangle.ValueOrDefault);
            return (w, new WindowInfo
            {
                Process = Win32Windows.ProcessNameOf(pid),
                Title = title,
                ClassName = Uia.Safe(() => w.Properties.ClassName.ValueOrDefault) ?? "",
                Bounds = bounds.Width > 0 ? new Bounds { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height } : null,
            });
        }
        return null;
    }

    /// <summary>Finds a top-level window of a process whose title contains the given text.</summary>
    public (FlaUI.Core.AutomationElements.AutomationElement Element, WindowInfo Info)? FindWindow(string process, string titleContains)
    {
        foreach (var found in Win32Windows.Visible())
        {
            if (!string.Equals(Win32Windows.ProcessNameOf(found.Pid), process, StringComparison.OrdinalIgnoreCase)) continue;
            var title = found.Title;
            if (!title.Contains(titleContains, StringComparison.OrdinalIgnoreCase)) continue;

            var w = Uia.Safe(() => _automation.FromHandle(found.Handle));
            if (w is null) continue;
            var pid = found.Pid;
            var bounds = Uia.Safe(() => w.Properties.BoundingRectangle.ValueOrDefault);
            return (w, new WindowInfo
            {
                Process = process,
                Title = title,
                ClassName = Uia.Safe(() => w.Properties.ClassName.ValueOrDefault) ?? "",
                Bounds = bounds.Width > 0 ? new Bounds { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height } : null,
            });
        }
        return null;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    public void Dispose() => _automation.Dispose();
}
