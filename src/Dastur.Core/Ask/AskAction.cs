using System.Text.Json.Serialization;
using Dastur.Core.Capture;
using Dastur.Core.Model;

namespace Dastur.Core.Ask;

public enum AskActionKind
{
    Launch,
    Click,
    SetText,
    Keys,
    Wait,
    Done,
    /// <summary>The model could not find the thing it needs, and says so instead of guessing.</summary>
    Lost,
}

/// <summary>One thing to do next, as the model saw it. Never more than one per turn.</summary>
public sealed class AskAction
{
    public AskActionKind Kind { get; set; }
    public ElementTarget? Target { get; set; }
    public string? Text { get; set; }
    public List<string>? Keys { get; set; }
    public string? Process { get; set; }
    public int WaitMs { get; set; }
    /// <summary>What the model thinks this does, in its own words, so a person can read the trail afterwards.</summary>
    public string Why { get; set; } = "";
    /// <summary>Set by the model when the control itself is one that changes or destroys something.</summary>
    public bool Destructive { get; set; }
}

public sealed class AskContext
{
    public string Goal { get; set; } = "";
    public byte[]? Screenshot { get; set; }
    public List<string> AlreadyDone { get; set; } = new();
    public int Step { get; set; }
}

public enum AskStatus
{
    Running,
    Done,
    /// <summary>Stopped on a step that changes or destroys something, and is waiting for the person.</summary>
    NeedsApproval,
    /// <summary>Stopped because it no longer knows where it is. Says so, and does nothing else.</summary>
    Lost,
    /// <summary>Stopped because the step budget ran out.</summary>
    GaveUp,
    /// <summary>Stopped because the same action was taken again and again without anything changing.</summary>
    Stuck,
    Failed,
}

public sealed class AskStep
{
    public int Index { get; set; }
    public AskAction Action { get; set; } = new();
    public bool Executed { get; set; }
    public string? Detail { get; set; }
}

public sealed class AskResult
{
    public AskStatus Status { get; set; }
    public List<AskStep> Steps { get; set; } = new();
    public string? Message { get; set; }
    /// <summary>What was actually done, ready to be compiled into a skill. Only present when the task finished.</summary>
    public Recording? Recording { get; set; }
    public AskStep? Pending { get; set; }
}
