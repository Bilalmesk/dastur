using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;

namespace Dastur.Core.Tests;

/// <summary>A desktop that exists only in memory, so the engine's logic can be tested without Windows.</summary>
public sealed class FakeResolver : IElementResolver
{
    public List<ElementTarget> Elements { get; } = new();
    public List<string> Windows { get; } = new();
    public List<string> Invoked { get; } = new();
    public List<string> Focused { get; } = new();
    public Dictionary<string, string> Values { get; } = new();
    public Dictionary<string, string> Texts { get; } = new();
    public bool InvokeWorks { get; set; } = true;
    public bool SetValueWorks { get; set; } = true;

    /// <summary>
    /// Fields the platform will not read back, by name - a field that masks what it holds. Windows refuses to return the
    /// content of one, so a fake that hands the value back makes every check about a secret prove the wrong thing.
    /// </summary>
    public HashSet<string> Unreadable { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Controls the platform reports as password fields, by name.</summary>
    public HashSet<string> PasswordFields { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The application filter is honoured, because the real resolver honours it and the healer's safety depends on it:
    /// a fake that hands back every control on the desktop makes a check about candidates prove nothing.
    /// </summary>
    public IReadOnlyList<FoundElement> Find(ElementTarget want) =>
        Elements.Where(e => string.IsNullOrEmpty(want.Process) ||
                            string.Equals(e.Process, want.Process, StringComparison.OrdinalIgnoreCase))
                .Select(e => new FoundElement(e, e) { IsPassword = PasswordFields.Contains(e.Name ?? "") }).ToList();

    /// <summary>What a control shows after it is pressed, so a fake Save can make a status line appear.</summary>
    public Dictionary<string, string> AfterInvoke { get; } = new();

    /// <summary>Whatever else pressing a control does - a Save that clears the field it saved, for one.</summary>
    public Action<string>? AfterInvokeHook { get; set; }

    public bool Invoke(FoundElement element, out string detail)
    {
        if (!InvokeWorks) { detail = "invoke not supported"; return false; }
        Invoked.Add(element.Target.Name ?? "");
        foreach (var (control, shows) in AfterInvoke) Texts[control] = shows;
        AfterInvokeHook?.Invoke(element.Target.Name ?? "");
        detail = "invoked";
        return true;
    }

    public bool SetValue(FoundElement element, string text, out string detail)
    {
        if (!SetValueWorks) { detail = "no value pattern"; return false; }
        Values[element.Target.Name ?? ""] = text;
        detail = "set value";
        return true;
    }

    public bool Focus(FoundElement element, out string detail)
    {
        Focused.Add(element.Target.Name ?? "");
        detail = "focused";
        return true;
    }

    public bool IsPresent(ElementTarget target) =>
        ElementMatcher.Choose(target, Find(target)).Status == MatchStatus.Unique;

    public string? ValueOf(FoundElement element) =>
        Unreadable.Contains(element.Target.Name ?? "") ? null
        : Values.TryGetValue(element.Target.Name ?? "", out var v) ? v : null;

    // A real text field reports what was typed into it, so the fake does too rather than needing both set.
    public string? TextOf(FoundElement element) =>
        Unreadable.Contains(element.Target.Name ?? "") ? null
        : Texts.TryGetValue(element.Target.Name ?? "", out var v) ? v
        : Values.TryGetValue(element.Target.Name ?? "", out var typed) ? typed
        : null;

    private int _windowChecks;

    /// <summary>How many times the engine asked whether a window was up, so a wait's own record can be tested.</summary>
    public int WindowChecks => _windowChecks;

    /// <summary>Pretend the window only shows up on this ask, so a wait that had to poll can be tested.</summary>
    public int WindowAppearsOnCheck { get; set; }

    public bool WindowPresent(string titleOrProcess)
    {
        _windowChecks++;
        if (WindowAppearsOnCheck > 0 && _windowChecks < WindowAppearsOnCheck) return false;
        return Windows.Any(w => w.Contains(titleOrProcess, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<string> WindowTitles() => Windows;

    /// <summary>Where the window is on the fake desktop, so a moved window can be tested.</summary>
    public Bounds? WindowBounds { get; set; }

    public Bounds? WindowBoundsOf(FoundElement element) => WindowBounds;

    /// <summary>Windows this fake has been asked to bring forward.</summary>
    public List<string> FocusedWindows { get; } = new();

    public bool FocusWindow(string titleOrProcess)
    {
        FocusedWindows.Add(titleOrProcess);
        return Windows.Any(w => w.Contains(titleOrProcess, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class FakeInput : IInputSink
{
    public List<string> Typed { get; } = new();
    public List<string> Keys { get; } = new();
    public List<(int X, int Y)> Clicks { get; } = new();

    public void TypeText(string text) => Typed.Add(text);
    public void PressKeys(IReadOnlyList<string> keys) => Keys.Add(string.Join("+", keys));
    public void Click(int x, int y) => Clicks.Add((x, y));
}

public sealed class FakeDesktop : IDesktop
{
    public List<string> Launched { get; } = new();
    public HashSet<string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Processes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string MachineName => "test-machine";
    public string WindowsVersion => "test-windows";
    public Dastur.Core.Policy.ScreenInfo Screen { get; set; } = new(1920, 1080, 1.0);

    /// <summary>Set to make the launch fail the way a missing program does.</summary>
    public Exception? LaunchThrows { get; set; }

    /// <summary>Set to make a program start and then go away again, so its window never comes.</summary>
    public bool LaunchQuitsImmediately { get; set; }

    public void Launch(string process)
    {
        if (LaunchThrows is not null) throw LaunchThrows;
        Launched.Add(process);
        if (!LaunchQuitsImmediately) Processes.Add(Path.GetFileNameWithoutExtension(process));
    }

    public bool FileExists(string path) => Files.Contains(path);
    public bool ProcessRunning(string process) => Processes.Contains(Path.GetFileNameWithoutExtension(process));
}

public sealed class FakeClock : IClock
{
    public long Now { get; private set; }
    public List<int> Sleeps { get; } = new();
    public long NowMs => Now;

    public void Sleep(int ms)
    {
        if (ms <= 0) return;
        Sleeps.Add(ms);
        Now += ms;
    }

    public void Advance(long ms) => Now += ms;
}

public static class Build
{
    public static ElementTarget Button(string name, string automationId = "", string process = "app") => new()
    {
        ControlType = "Button",
        Name = name,
        AutomationId = automationId,
        Process = process,
    };

    public static ElementTarget Edit(string name, string automationId = "", string process = "app") => new()
    {
        ControlType = "Edit",
        Name = name,
        AutomationId = automationId,
        Process = process,
    };

    public static Step Invoke(ElementTarget target) => new() { Kind = StepKind.Invoke, Target = target };
    public static Step Type(ElementTarget target, string text) => new() { Kind = StepKind.SetText, Target = target, Text = text };
}

/// <summary>A healer that answers from a queue of proposals, so the policy and the engine can be tested.</summary>
public sealed class FakeHealer : Dastur.Core.Healing.IHealer
{
    public Queue<Dastur.Core.Healing.HealProposal?> Answers { get; } = new();
    public List<Dastur.Core.Healing.HealRequest> Requests { get; } = new();
    public Exception? Throws { get; set; }

    public Dastur.Core.Healing.HealProposal? Propose(Dastur.Core.Healing.HealRequest request)
    {
        Requests.Add(request);
        if (Throws is not null) throw Throws;
        return Answers.Count > 0 ? Answers.Dequeue() : null;
    }

    public static Dastur.Core.Healing.HealProposal Propose(ElementTarget target, double confidence = 0.9) =>
        new() { Target = target, Confidence = confidence, Rationale = "looks like the same control", Model = "fake-model" };
}

/// <summary>Counts captures and hands back a tiny PNG-shaped blob.</summary>
public sealed class FakeScreen : Dastur.Core.Replay.IScreenSource
{
    public int Captures { get; private set; }
    public byte[]? Capture()
    {
        Captures++;
        return new byte[] { 0x89, 0x50, 0x4E, 0x47 };
    }
}
