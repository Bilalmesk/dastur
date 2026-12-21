using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;

namespace Dastur.Windows;

/// <summary>UI Automation is the only way a step finds its control. Coordinates are carried for evidence, not for clicking.</summary>
public sealed class UiaResolver : IElementResolver, IDisposable
{
    private readonly UIA3Automation _automation = new();
    private bool _disposed;

    public IReadOnlyList<FoundElement> Find(ElementTarget want)
    {
        var results = new List<FoundElement>();
        foreach (var window in CandidateWindows(want))
        {
            AutomationElement[] descendants;
            try { descendants = window.FindAllDescendants(); }
            catch { continue; }

            var count = 0;
            foreach (var el in descendants)
            {
                if (count++ > Uia.MaxNodes) break;
                if (Uia.Safe(() => el.Properties.IsOffscreen.ValueOrDefault)) continue;
                results.Add(new FoundElement(Uia.ToTarget(el), el));
            }
            if (results.Count > 0) break;
        }
        return results;
    }

    private IEnumerable<AutomationElement> CandidateWindows(ElementTarget want)
    {
        AutomationElement[] roots;
        try { roots = _automation.GetDesktop().FindAllChildren(); }
        catch { roots = Array.Empty<AutomationElement>(); }

        foreach (var w in roots)
        {
            if (!string.IsNullOrEmpty(want.Process))
            {
                var pid = Uia.Safe(() => w.Properties.ProcessId.ValueOrDefault);
                if (!string.Equals(Uia.ProcessName(pid), want.Process, StringComparison.OrdinalIgnoreCase)) continue;
            }
            yield return w;
        }
    }

    /// <summary>Walks up from a control to its window and reads that window's rectangle.</summary>
    public Bounds? WindowBoundsOf(FoundElement element)
    {
        if (element.Handle is not AutomationElement node) return null;

        for (var i = 0; i < 12; i++)
        {
            var type = Uia.Safe(() => node.Properties.ControlType.ValueOrDefault);
            if (type == ControlType.Window)
            {
                var b = Uia.Safe(() => node.Properties.BoundingRectangle.ValueOrDefault);
                return b.Width > 0 && b.Height > 0
                    ? new Bounds { X = b.X, Y = b.Y, Width = b.Width, Height = b.Height }
                    : null;
            }

            var parent = Uia.Safe(() => node.Parent);
            if (parent is null) return null;
            node = parent;
        }

        return null;
    }

    /// <summary>
    /// Brings the window matching a title or a process to the front. Rule 3 of the policy means this: the window is
    /// there, so make it the one in front and look again, rather than waiting for a control nobody can see.
    /// </summary>
    public bool FocusWindow(string titleOrProcess)
    {
        AutomationElement[] windows;
        try { windows = _automation.GetDesktop().FindAllChildren(); }
        catch { return false; }

        foreach (var window in windows)
        {
            if (Uia.Safe(() => window.Properties.ControlType.ValueOrDefault) != ControlType.Window) continue;

            var title = Uia.Safe(() => window.Properties.Name.ValueOrDefault) ?? "";
            var process = Uia.ProcessName(Uia.Safe(() => window.Properties.ProcessId.ValueOrDefault));
            var matches = title.Contains(titleOrProcess, StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(process, titleOrProcess, StringComparison.OrdinalIgnoreCase);
            if (!matches) continue;

            try { window.Focus(); return true; } catch { }
            try { window.SetForeground(); return true; } catch { }
        }

        return false;
    }

    public bool Invoke(FoundElement element, out string detail)
    {
        if (element.Handle is not AutomationElement el) { detail = "no live element"; return false; }
        var invoke = Uia.Safe(() => el.Patterns.Invoke.PatternOrDefault);
        if (invoke is not null)
        {
            try { invoke.Invoke(); detail = "invoked"; return true; }
            catch (Exception ex) { detail = $"invoke failed: {ex.Message}"; return false; }
        }
        var legacy = Uia.Safe(() => el.Patterns.LegacyIAccessible.PatternOrDefault);
        if (legacy is not null)
        {
            try { legacy.DoDefaultAction(); detail = "default action"; return true; }
            catch (Exception ex) { detail = $"default action failed: {ex.Message}"; return false; }
        }
        detail = $"{element.Target.Describe()} has no invoke pattern";
        return false;
    }

    public bool SetValue(FoundElement element, string text, out string detail)
    {
        if (element.Handle is not AutomationElement el) { detail = "no live element"; return false; }
        var value = Uia.Safe(() => el.Patterns.Value.PatternOrDefault);
        if (value is null) { detail = "no value pattern"; return false; }
        try { value.SetValue(text); detail = "set value"; return true; }
        catch (Exception ex) { detail = $"set value failed: {ex.Message}"; return false; }
    }

    public bool Focus(FoundElement element, out string detail)
    {
        if (element.Handle is not AutomationElement el) { detail = "no live element"; return false; }
        try { el.Focus(); detail = "focused"; return true; }
        catch (Exception ex) { detail = $"focus failed: {ex.Message}"; return false; }
    }

    public bool IsPresent(ElementTarget target)
    {
        var match = ElementMatcher.Choose(target, Find(target));
        return match.Status == MatchStatus.Unique;
    }

    public string? ValueOf(FoundElement element)
    {
        if (element.Handle is not AutomationElement el) return null;
        var value = Uia.Safe(() => el.Patterns.Value.PatternOrDefault);
        return value is null ? null : Uia.Safe(() => value.Value.ValueOrDefault);
    }

    public string? TextOf(FoundElement element)
    {
        if (element.Handle is not AutomationElement el) return null;
        var text = Uia.Safe(() => el.Patterns.Text.PatternOrDefault);
        if (text is not null)
        {
            var s = Uia.Safe(() => text.DocumentRange.GetText(-1));
            if (!string.IsNullOrEmpty(s)) return s;
        }
        return Uia.Safe(() => el.Properties.Name.ValueOrDefault);
    }

    /// <summary>
    /// Whether a window matching this title or program is on screen. Windows answers this, not UI Automation: the wait
    /// for a window asks it every 25 ms, and a UI Automation walk of the whole desktop on each ask is both slow and
    /// able to block behind another program, which turned a half-second skill into a twenty-second one.
    /// </summary>
    public bool WindowPresent(string titleOrProcess)
    {
        if (string.IsNullOrEmpty(titleOrProcess)) return false;
        foreach (var window in Win32Windows.Visible())
        {
            if (window.Title.Length > 0 && window.Title.Contains(titleOrProcess, StringComparison.OrdinalIgnoreCase))
                return true;
            if (SameProgram(titleOrProcess, window.Pid)) return true;
        }
        return false;
    }

    /// <summary>A title or program written with or without its extension still names the same program.</summary>
    private static bool SameProgram(string wanted, int pid)
    {
        var name = Win32Windows.ProcessNameOf(pid);
        if (name.Length == 0) return false;
        return string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase)
               || string.Equals(name + ".exe", wanted, StringComparison.OrdinalIgnoreCase);
    }

    public IReadOnlyList<string> WindowTitles() =>
        Win32Windows.Visible()
            .Select(w => w.Title)
            .Where(title => !string.IsNullOrWhiteSpace(title))
            .ToList();

    /// <summary>
    /// Every control in a window, as the automation tree sees it: control type, name, automation id and class. This is
    /// what a person needs when a step does not find its control - the difference between "the app changed" and "the
    /// step was written for a different version of it" is on this list.
    /// </summary>
    public IReadOnlyList<string> Describe(string processOrTitle, int maxNodes = 400)
    {
        var lines = new List<string>();
        AutomationElement[] roots;
        try { roots = _automation.GetDesktop().FindAllChildren(); }
        catch { return lines; }

        foreach (var window in roots)
        {
            var pid = Uia.Safe(() => window.Properties.ProcessId.ValueOrDefault);
            var process = Uia.ProcessName(pid);
            var title = Uia.Safe(() => window.Properties.Name.ValueOrDefault) ?? "";
            var matches = string.Equals(process, processOrTitle, StringComparison.OrdinalIgnoreCase) ||
                          title.Contains(processOrTitle, StringComparison.OrdinalIgnoreCase);
            if (!matches) continue;

            lines.Add($"window \"{title}\" ({process}, {pid})");
            AutomationElement[] descendants;
            try { descendants = window.FindAllDescendants(); }
            catch { continue; }

            var count = 0;
            foreach (var el in descendants)
            {
                if (count++ > maxNodes) break;
                var type = Uia.Safe(() => el.Properties.ControlType.ValueOrDefault.ToString()) ?? "?";
                var name = Uia.Safe(() => el.Properties.Name.ValueOrDefault) ?? "";
                var id = Uia.Safe(() => el.Properties.AutomationId.ValueOrDefault) ?? "";
                var cls = Uia.Safe(() => el.Properties.ClassName.ValueOrDefault) ?? "";
                var offscreen = Uia.Safe(() => el.Properties.IsOffscreen.ValueOrDefault);
                if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(id) && string.IsNullOrEmpty(cls)) continue;
                lines.Add($"  {type} name=\"{name}\" id=\"{id}\" class=\"{cls}\"{(offscreen ? " offscreen" : "")}");
            }
        }

        return lines;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _automation.Dispose();
    }
}
