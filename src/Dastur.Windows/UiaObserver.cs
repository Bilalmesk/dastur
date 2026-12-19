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

    public IReadOnlyList<string> TopLevelTitles()
    {
        var titles = new List<string>();
        var roots = Uia.Safe(() => _automation.GetDesktop().FindAllChildren());
        if (roots is null) return titles;
        foreach (var w in roots)
        {
            var name = Uia.Safe(() => w.Properties.Name.ValueOrDefault);
            if (!string.IsNullOrWhiteSpace(name)) titles.Add(name);
        }
        return titles;
    }


    /// <summary>Finds a top-level window of a process whose title contains the given text.</summary>
    public (FlaUI.Core.AutomationElements.AutomationElement Element, WindowInfo Info)? FindWindow(string process, string titleContains)
    {
        var roots = Uia.Safe(() => _automation.GetDesktop().FindAllChildren());
        if (roots is null) return null;
        foreach (var w in roots)
        {
            var pid = Uia.Safe(() => w.Properties.ProcessId.ValueOrDefault);
            if (!string.Equals(Uia.ProcessName(pid), process, StringComparison.OrdinalIgnoreCase)) continue;
            var title = Uia.Safe(() => w.Properties.Name.ValueOrDefault) ?? "";
            if (!title.Contains(titleContains, StringComparison.OrdinalIgnoreCase)) continue;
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
