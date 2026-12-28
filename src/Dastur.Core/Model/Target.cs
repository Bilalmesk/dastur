using System.Text.Json.Serialization;

namespace Dastur.Core.Model;

/// <summary>One level of the element's ancestry, used to disambiguate repeated controls.</summary>
public sealed class Ancestor
{
    public string? ControlType { get; set; }
    public string? Name { get; set; }
    public string? AutomationId { get; set; }
}

public sealed class Bounds
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    [JsonIgnore] public int CenterX => X + Width / 2;
    [JsonIgnore] public int CenterY => Y + Height / 2;
    public override string ToString() => $"{X},{Y} {Width}x{Height}";
}

/// <summary>
/// A control described the way UI Automation describes it. Deliberately no coordinates as the
/// primary identity: coordinates are the last resort, never the way a step finds its target.
/// </summary>
public sealed class ElementTarget
{
    public string? Process { get; set; }
    public string? ControlType { get; set; }
    public string? Name { get; set; }
    public string? AutomationId { get; set; }
    public string? ClassName { get; set; }
    public List<Ancestor> Path { get; set; } = new();
    public Bounds? LastBounds { get; set; }

    /// <summary>
    /// Where the control sits relative to its window's top-left corner. This is what still holds when the window
    /// has been moved or the screen has changed, and it is what lets a replay act without searching.
    /// </summary>
    public int? AnchorX { get; set; }
    public int? AnchorY { get; set; }

    /// <summary>
    /// What the control holds right now, when it holds anything: the text in a field, the words on a label. It is
    /// not part of the control's identity and never written into a skill; it exists so a model can see that what it
    /// just did actually landed, instead of doing it again.
    /// </summary>
    [JsonIgnore]
    public string? Value { get; set; }

    /// <summary>
    /// What Windows says the control is for, when it says anything at all: the tooltip text, the help string a screen
    /// reader reads out. An icon-only button often has no name and still says "Delete" here, which is the difference
    /// between the app reading a control and the app guessing at it. Not part of the control's identity: it is a
    /// reading, like <see cref="Value"/>, and never written into a skill.
    /// </summary>
    [JsonIgnore]
    public string? HelpText { get; set; }

    [JsonIgnore]
    public bool IsIdentifiable =>
        !string.IsNullOrEmpty(AutomationId) || !string.IsNullOrEmpty(Name) || !string.IsNullOrEmpty(ClassName);

    public string Describe()
    {
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(ControlType)) parts.Add(ControlType!);
        if (!string.IsNullOrEmpty(Name)) parts.Add($"\"{Name}\"");
        if (!string.IsNullOrEmpty(AutomationId)) parts.Add($"#{AutomationId}");
        if (!string.IsNullOrEmpty(ClassName)) parts.Add($".{ClassName}");
        if (!string.IsNullOrEmpty(Process)) parts.Add($"in {Process}");
        return parts.Count == 0 ? "unidentified element" : string.Join(" ", parts);
    }
}

public sealed class WindowInfo
{
    public string Process { get; set; } = "";
    public string Title { get; set; } = "";
    public string ClassName { get; set; } = "";
    public Bounds? Bounds { get; set; }
}
