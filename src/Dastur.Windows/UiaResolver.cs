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
                results.Add(new FoundElement(Uia.ToTarget(el), el) { IsPassword = IsPasswordField(el) });
            }
            if (results.Count > 0) break;
        }
        return results;
    }

    /// <summary>
    /// Whether this field masks what is typed into it, from the platform rather than from its name. A password box called
    /// "field2" is still a password box, and this is the only signal that knows it.
    /// </summary>
    private static bool IsPasswordField(AutomationElement el)
    {
        try { return Uia.Safe(() => el.Properties.IsPassword.ValueOrDefault); }
        catch { return false; }
    }

    /// <summary>
    /// The top-level windows as automation elements, taken one handle at a time from Windows. This is the same reason
    /// the window question left UI Automation: asking the desktop for all its children asks every window on the machine
    /// for its children, and one busy program can hold that call for twenty seconds. A handle costs nothing.
    /// </summary>
    private IEnumerable<AutomationElement> Windows(string? process = null)
    {
        foreach (var window in Win32Windows.Visible())
        {
            if (!string.IsNullOrEmpty(process) && !SameProgram(process, window.Pid)) continue;
            AutomationElement? element = null;
            try { element = _automation.FromHandle(window.Handle); }
            catch { element = null; }
            if (element is not null) yield return element;
        }
    }

    private IEnumerable<AutomationElement> CandidateWindows(ElementTarget want) => Windows(want.Process);

    /// <summary>Walks up from a control to its window and reads that window's rectangle.</summary>
    /// <summary>
    /// Moves the window a control lives in, so a check can drive the case where the control is not where the skill put
    /// it. It says whether it moved anything: a check that silently did nothing would go on to assert about a window that
    /// never moved.
    /// </summary>
    public bool MoveWindowOf(FoundElement element, int dx, int dy)
    {
        if (element.Handle is not AutomationElement node) return false;

        for (var i = 0; i < 12; i++)
        {
            var type = Uia.Safe(() => node.Properties.ControlType.ValueOrDefault);
            if (type == ControlType.Window)
            {
                var b = Uia.Safe(() => node.Properties.BoundingRectangle.ValueOrDefault);
                if (b.Width <= 0 || b.Height <= 0) return false;
                var pattern = Uia.Safe(() => node.Patterns.Transform.PatternOrDefault);
                if (pattern is null) return false;
                if (!Uia.Safe(() => pattern.CanMove.ValueOrDefault)) return false;
                try { pattern.Move(b.X + dx, b.Y + dy); } catch { return false; }
                return true;
            }

            var parent = Uia.Safe(() => node.Parent);
            if (parent is null) return false;
            node = parent;
        }

        return false;
    }

    /// <summary>
    /// The title of the first visible window a program owns. This is the same list the engine reads when it asks whether a
    /// step's window is on screen, so a check that asks this question sees what the run will see.
    /// </summary>
    /// <summary>
    /// The title of the visible window one particular process owns. A check that opens its own window has to name that
    /// window rather than the first window of its program: with several open, "the first one" is whichever Windows lists
    /// first, and the step would be given a window the run is not looking at.
    /// </summary>
    public string? WindowTitleOfProcess(int pid) =>
        Win32Windows.Visible()
            .Where(w => w.Pid == pid)
            .Select(w => w.Title)
            .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

    public string? WindowTitleOf(string process) =>
        Win32Windows.Visible()
            .Where(w => string.Equals(Win32Windows.ProcessNameOf(w.Pid), process, StringComparison.OrdinalIgnoreCase))
            .Select(w => w.Title)
            .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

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
        foreach (var window in Win32Windows.Visible())
        {
            var matches = window.Title.Contains(titleOrProcess, StringComparison.OrdinalIgnoreCase)
                          || SameProgram(titleOrProcess, window.Pid);
            if (!matches) continue;

            // Windows puts it in front. Going through the automation element's Focus() asks the other program to do
            // it and can be refused or silently ignored, and a window that is not in front takes no clicks.
            if (Win32Windows.BringToFront(window.Handle)) return true;

            AutomationElement? element = null;
            try { element = _automation.FromHandle(window.Handle); }
            catch { element = null; }
            if (element is null) continue;

            try { element.SetForeground(); return true; } catch { }
        }

        return false;
    }

    public bool Invoke(FoundElement element, out string detail)
    {
        if (element.Handle is not AutomationElement el) { detail = "no live element"; return false; }

        // A field is not a button. Invoking a text field does nothing to the keyboard - it is not what a person does and
        // it does not put the caret anywhere - so a click on one is a real click at its middle, and then the app checks
        // that the keyboard really went there. The check on the runner found this the hard way: clicking the Body field
        // left the keyboard in the Title field, in the same window, and a keystroke after that click would have gone into
        // Title. A model was being blamed for stopping after that click; the click itself had done nothing.
        var isField = string.Equals(element.Target.ControlType, "Edit", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(element.Target.ControlType, "Document", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(element.Target.ControlType, "ComboBox", StringComparison.OrdinalIgnoreCase);
        if (isField)
        {
            var bounds = Uia.Safe(() => el.BoundingRectangle);
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                new WinInput().Click(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
                System.Threading.Thread.Sleep(120);
                var now = Uia.Safe(() => _automation.FocusedElement());
                var name = now is null ? "(nothing)" : Uia.Safe(() => now.Properties.Name.ValueOrDefault) ?? "";
                var same = now is not null && string.Equals(name, element.Target.Name ?? "", StringComparison.OrdinalIgnoreCase);
                detail = same
                    ? "clicked at its middle and the keyboard is there"
                    : $"clicked at its middle and the keyboard is in \"{name}\" instead";
                return same;
            }
        }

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
        foreach (var found in Win32Windows.Visible())
        {
            var matches = SameProgram(processOrTitle, found.Pid)
                          || found.Title.Contains(processOrTitle, StringComparison.OrdinalIgnoreCase);
            if (!matches) continue;

            AutomationElement? window = null;
            try { window = _automation.FromHandle(found.Handle); }
            catch { window = null; }
            if (window is null) continue;

            var process = Win32Windows.ProcessNameOf(found.Pid);
            var title = found.Title;
            var pid = found.Pid;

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
