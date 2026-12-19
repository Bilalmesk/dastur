using Dastur.Core.Targeting;
using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>Everything the engine needs from the desktop. The Windows build implements this with UI Automation.</summary>
public interface IElementResolver
{
    IReadOnlyList<FoundElement> Find(ElementTarget want);
    bool Invoke(FoundElement element, out string detail);
    bool SetValue(FoundElement element, string text, out string detail);
    bool Focus(FoundElement element, out string detail);
    bool IsPresent(ElementTarget target);
    string? ValueOf(FoundElement element);
    string? TextOf(FoundElement element);
    bool WindowPresent(string titleOrProcess);
    IReadOnlyList<string> WindowTitles();
}

public interface IInputSink
{
    void TypeText(string text);
    void PressKeys(IReadOnlyList<string> keys);
    void Click(int x, int y);
}

public interface IDesktop
{
    void Launch(string process);
    bool FileExists(string path);
    bool ProcessRunning(string process);
    string MachineName { get; }
    string WindowsVersion { get; }
}

/// <summary>Gives the engine a picture of the screen for a healing request and for run evidence.</summary>
public interface IScreenSource
{
    byte[]? Capture();
}

/// <summary>Anything that wants to watch a run as it happens: the library saves screenshots and history through this.</summary>
public interface IRunRecorder
{
    void OnStep(Step step, StepOutcome outcome, byte[]? screenshotPng);
    void OnHealing(Healing.HealRecord record);
    void OnFinished(Skill skill, RunResult result);
}

public enum StepStatus
{
    Ok,
    Failed,
    /// <summary>Stopped on purpose, with the window handed back to the person.</summary>
    Paused,
}

public interface IClock
{
    long NowMs { get; }
    void Sleep(int ms);
}

public sealed class SystemClock : IClock
{
    private readonly System.Diagnostics.Stopwatch _sw = System.Diagnostics.Stopwatch.StartNew();
    public long NowMs => _sw.ElapsedMilliseconds;
    public void Sleep(int ms) { if (ms > 0) Thread.Sleep(ms); }
}

public sealed class RunOptions
{
    public int PollMs { get; set; } = 25;
    /// <summary>
    /// Off by default. A click at the last known coordinates is how a run touches the wrong thing and
    /// still says it worked, so it has to be asked for.
    /// </summary>
    public bool AllowCoordinateFallback { get; set; }
    public int DefaultTimeoutMs { get; set; } = 5000;
    /// <summary>How long an assertion may keep failing before it is reported, because a save or a render lands after the click.</summary>
    public int AssertionTimeoutMs { get; set; } = 2000;
    /// <summary>Capture a screenshot per step for the run history. Off by default because it costs time.</summary>
    public bool CaptureEvidence { get; set; }
}

public sealed class StepOutcome
{
    public int Index { get; set; }
    public string Step { get; set; } = "";
    public bool Ok { get; set; }
    public long ElapsedMs { get; set; }
    public string? Detail { get; set; }
}

public sealed class RunResult
{
    public bool Verified { get; init; }
    /// <summary>Stopped on purpose rather than failing: the person has the window back.</summary>
    public bool Paused { get; init; }
    /// <summary>True when a step was rewritten by the healer during this run.</summary>
    public bool Healed { get; init; }
    public List<Healing.HealRecord> Healing { get; init; } = new();
    public string Status => Verified ? (Healed ? "verified-healed" : "verified") : (Paused ? "paused" : "failed");
    public int? FailedStep { get; init; }
    public string? FailedAt { get; init; }
    public string? Reason { get; init; }
    public long TotalMs { get; init; }
    public List<StepOutcome> Steps { get; init; } = new();
    public List<AssertionOutcome> Assertions { get; init; } = new();
}

public sealed class AssertionOutcome
{
    public string Assertion { get; set; } = "";
    public bool Ok { get; set; }
    public string? Detail { get; set; }
}
