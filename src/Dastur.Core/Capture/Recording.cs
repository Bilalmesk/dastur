using Dastur.Core.Model;

namespace Dastur.Core.Capture;

public enum EventKind
{
    Launch,
    WindowFocus,
    ElementFocus,
    Click,
    KeyText,
    KeyChord,
}

/// <summary>One thing that happened while the user did the task, as the recorder saw it.</summary>
public sealed class RecordedEvent
{
    public long TsMs { get; set; }
    public EventKind Kind { get; set; }
    public WindowInfo? Window { get; set; }
    public ElementTarget? Element { get; set; }
    public string? Text { get; set; }
    public List<string>? Keys { get; set; }
    public string? Process { get; set; }
}

public sealed class Recording
{
    public string Machine { get; set; } = "";
    public string Windows { get; set; } = "";
    public string? Screen { get; set; }
    /// <summary>The screen the recording was made on, so a replay knows whether geometry can be trusted.</summary>
    public int ScreenWidth { get; set; }
    public int ScreenHeight { get; set; }
    public double DpiScale { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public List<RecordedEvent> Events { get; set; } = new();
}
