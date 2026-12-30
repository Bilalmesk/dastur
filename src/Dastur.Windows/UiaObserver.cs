using System.Diagnostics;
using System.IO;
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
    /// The window behind this program: the first titled window of another program, in the order Windows keeps them.
    ///
    /// It is the window the person was working in before they opened Dastur, and it is the one the ask has to work on.
    /// Taking this program's own window instead - which is what is in front when they press Do it - made the ask fall
    /// back to whatever came forward when the app stepped aside, and on a machine with a terminal open that was the
    /// terminal: two models were shown a terminal's controls for a task about a note, and typed into the terminal.
    /// </summary>
    public WindowInfo? WindowBehind()
    {
        var myPid = Environment.ProcessId;
        foreach (var window in Win32Windows.Visible())
        {
            if (string.IsNullOrWhiteSpace(window.Title)) continue;
            if (window.Pid == myPid) continue;
            var owner = Uia.Safe(() => System.Diagnostics.Process.GetProcessById(window.Pid).ProcessName) ?? "";
            if (IsTheInstaller(owner)) continue;
            return new WindowInfo { Process = owner, Title = window.Title };
        }
        return null;
    }

    /// <summary>
    /// Whether a window belongs to the thing that installed this program.
    ///
    /// The ask works on the window the person was looking at before they opened Dastur. When Dastur is in front, that
    /// window is the one behind it - and on a machine where the app has just been installed, the window behind it is the
    /// installer's own wizard, still open, titled in the language it was installed in. The ask then worked on the
    /// installer instead of on the person's program: it asked a model about a setup page, and a proof that a model types
    /// into a control on the screen found no such control, twice, in one evening.
    ///
    /// Two exclusions and no more. This program is excluded by its own process id, which cannot be confused with another
    /// program's window however that window is titled. The installer is excluded by the name its executable carries -
    /// "Dastur-Setup-0.1.0.tmp" and whatever the next version calls itself - and not by the word "Dastur" appearing in a
    /// title or a name, because that would refuse a person's own window for containing a word, and a silent refusal is
    /// the same fault as a silent wrong choice.
    /// </summary>
    private static bool IsTheInstaller(string owner) =>
        owner.StartsWith("Dastur-Setup", StringComparison.OrdinalIgnoreCase) ||
        owner.StartsWith("Dastur.Setup", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether a window belongs to this program or to the thing that installed it.
    ///
    /// The ask works on the window the person was looking at before they opened Dastur. When Dastur is in front, that
    /// window is the one behind it - and on a machine where the app has just been installed, the window behind it is the
    /// installer's own wizard, still open, titled in the language it was installed in. The ask then worked on the
    /// installer instead of on the person's program: it asked a model about a setup page, and a proof that a model types
    /// into a control on the screen found no such control, twice, in one evening. A program cannot work on itself, and
    /// its installer is itself one step removed - neither is the window the person meant.
    /// </summary>
    private static bool OwnProduct(string owner, string mine) =>
        string.Equals(owner, mine, StringComparison.OrdinalIgnoreCase) ||
        owner.StartsWith("Dastur", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The controls in the window in front, as a list a model can choose from by number. Only things a person
    /// could name are offered: a control with no name and no automation id is not something a model should pick.
    /// </summary>
    public IReadOnlyList<ElementTarget> Controls(int max = 400) => ControlsOf(GetForegroundWindow(), max);

    /// <summary>
    /// The controls of the window this program has in front, rather than of whatever window happens to be in front.
    ///
    /// The ask works on one program, and the app gets out of the way while it does. Reading "the window in front" then
    /// depends on which window Windows picked - the terminal, the app coming back, anything - and a run that judged the
    /// wrong screen said a task had failed while its file held the words. The program is the stable thing; the window in
    /// front is not.
    /// </summary>
    public IReadOnlyList<ElementTarget> ControlsFor(string process, string? title = null, int max = 400)
    {
        if (string.IsNullOrWhiteSpace(process)) return Controls(max);

        // The name as it is, without a trailing .exe - and nothing else removed. GetFileNameWithoutExtension turns
        // "Dastur.TestTarget" into "Dastur", which matched this app's own process, so every judgement was made about
        // Dastur's own window while the target's window was the one being worked on.
        var wanted = process.Trim();
        if (wanted.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) wanted = wanted[..^4];

        var mine = new List<(nint Handle, string Title, int Pid)>();
        foreach (var window in Win32Windows.Visible())
        {
            if (string.IsNullOrWhiteSpace(window.Title)) continue;
            var owner = Uia.Safe(() => Process.GetProcessById(window.Pid).ProcessName) ?? "";
            if (string.Equals(owner, wanted, StringComparison.OrdinalIgnoreCase)) mine.Add(window);
        }

        // A program can have several top-level windows, and not all of them hold anything: a WinForms program has
        // windows that are visible to Windows and empty to UI Automation. So the window with the right title is tried
        // first, then every other window of the program, and the first one that actually has controls is the answer.
        // Returning the first window found - empty - made the run judge nothing at all.
        if (!string.IsNullOrWhiteSpace(title))
        {
            foreach (var window in mine)
                if (string.Equals(window.Title, title!.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    var titled = ControlsOf(window.Handle, max);
                    if (titled.Count > 0) return titled;
                }
        }

        foreach (var window in mine)
        {
            var list = ControlsOf(window.Handle, max);
            if (list.Count > 0) return list;
        }

        return Controls(max);
    }

    private IReadOnlyList<ElementTarget> ControlsOf(IntPtr hwnd, int max)
    {
        var list = new List<ElementTarget>();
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
            // A Document is left out on purpose in a browser, where it is the whole page and one entry covering
            // everything is noise. But in an editor the Document is the note: Notepad, WordPad and Word all present their
            // text area as a Document, so leaving it out meant the Ask view never offered the one control a task like
            // "put the words hello into the note" needs - and the app's own rescue, which reads this same list, could
            // never find it either. The list on the Windows runner had 23 entries for Notepad and the note was not one
            // of them: the title bar, the menu items, the status bar and both scrollbars were.
            if (target.ControlType is "Pane" or "Group" or "Custom") continue;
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
