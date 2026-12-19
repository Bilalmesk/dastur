namespace Dastur.Core.Model;

public enum StepKind
{
    Launch,
    Focus,
    Invoke,
    SetText,
    Keys,
    Click,
    Wait,
}

public enum WaitKind
{
    WindowPresent,
    ElementPresent,
    ElementGone,
    Delay,
}

public sealed class WaitFor
{
    public WaitKind Kind { get; set; }
    public string? Value { get; set; }
    public ElementTarget? Target { get; set; }
}

public sealed class Step
{
    public int Index { get; set; }
    public StepKind Kind { get; set; }
    public ElementTarget? Target { get; set; }
    /// <summary>Text to type. May contain {{parameter}} placeholders.</summary>
    public string? Text { get; set; }
    /// <summary>Key chords such as "ctrl+s", "enter", "tab".</summary>
    public List<string>? Keys { get; set; }
    public WaitFor? Wait { get; set; }
    public string? WindowTitle { get; set; }
    public int TimeoutMs { get; set; } = 5000;
    public string? Note { get; set; }

    public string Describe()
    {
        return Kind switch
        {
            StepKind.Launch => $"launch {Text}",
            StepKind.Invoke => $"invoke {Target?.Describe()}",
            StepKind.Focus => $"focus {Target?.Describe()}",
            StepKind.SetText => $"type into {Target?.Describe()}",
            StepKind.Keys => $"keys {string.Join("+", Keys ?? new List<string>())}",
            StepKind.Click => $"click {Target?.Describe()}",
            StepKind.Wait => $"wait {Wait?.Kind} {Wait?.Value ?? Wait?.Target?.Describe()}",
            _ => Kind.ToString(),
        };
    }
}

public enum AssertionKind
{
    WindowPresent,
    TextPresent,
    ElementPresent,
    ElementValue,
    FileExists,
    ProcessRunning,
}

public sealed class Assertion
{
    public AssertionKind Kind { get; set; }
    /// <summary>What the assertion looks for: a window title, a piece of text, a file path, a process name.</summary>
    public string Value { get; set; } = "";
    public ElementTarget? Target { get; set; }
    public string Describe() => Target is null ? $"{Kind}(\"{Value}\")" : $"{Kind}(\"{Value}\" on {Target.Describe()})";
}

public sealed class Parameter
{
    public string Name { get; set; } = "";
    public string Sample { get; set; } = "";
    public string Description { get; set; } = "";
}

public sealed class RecordedOn
{
    public string Machine { get; set; } = "";
    public string Windows { get; set; } = "";
    public string? Screen { get; set; }
    public double DpiScale { get; set; }
}

public sealed class Skill
{
    public string SchemaVersion { get; set; } = "1";
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTimeOffset RecordedAt { get; set; }
    public RecordedOn RecordedOn { get; set; } = new();
    public List<Parameter> Parameters { get; set; } = new();
    public List<Step> Steps { get; set; } = new();
    public List<Assertion> Assertions { get; set; } = new();
}
