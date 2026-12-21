using Dastur.Core.Model;

namespace Dastur.Core.Ask;

/// <summary>
/// What an ask step is, in the words a person reads in the window. The step list in Ask is the same list a person
/// reads in Skills, so it follows the same rules: the control by the name on it, the program by the name people call
/// it, and never an automation id, a class name, an extension or a path. A first real run of Ask printed
/// "click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget" into the window,
/// which is a machine talking to itself.
/// </summary>
public static class AskText
{
    /// <summary>How much of a typed text is worth showing. A step is a line, not a paragraph.</summary>
    private const int WordsShown = 40;

    public static string Plainly(AskAction action) => action.Kind switch
    {
        AskActionKind.Launch => "open " + Program(action.Process ?? action.Text),
        AskActionKind.Click => "click " + Control(action.Target),
        AskActionKind.SetText => string.IsNullOrWhiteSpace(action.Text)
            ? "type into " + Control(action.Target)
            : "type " + Words(action.Text) + " into " + Control(action.Target),
        AskActionKind.Keys => "press " + string.Join("+", action.Keys ?? new List<string>()),
        // A number of milliseconds is a machine's unit, not a person's. The list says what it did, and the time is
        // beside it for the steps that were measured.
        AskActionKind.Wait => "wait a moment",
        AskActionKind.Done => "done",
        AskActionKind.Lost => "stop and say where it got to",
        _ => action.Kind.ToString().ToLowerInvariant(),
    };

    /// <summary>A control as a person would point at it: the words on it, or what kind of thing it is.</summary>
    public static string Control(ElementTarget? target)
    {
        if (target is null) return "it";
        var what = target.Name;
        if (string.IsNullOrWhiteSpace(what)) what = target.AutomationId;
        if (string.IsNullOrWhiteSpace(what)) what = Kind(target.ControlType);
        var where = target.Process is { Length: > 0 } process ? " in " + Program(process) : "";
        return string.IsNullOrWhiteSpace(what) ? "it" + where : $"\"{what!.Trim()}\"{where}";
    }

    /// <summary>The words a step types, quoted and shortened, so a long paragraph does not become the whole line.</summary>
    public static string Words(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "the words";
        var said = text.Trim().Replace("\r", " ").Replace("\n", " ");
        if (said.Length > WordsShown) said = said[..WordsShown].TrimEnd() + "...";
        return $"\"{said}\"";
    }

    /// <summary>A program as a person writes it: no folder, no extension.</summary>
    public static string Program(string? process)
    {
        if (string.IsNullOrWhiteSpace(process)) return "it";
        var name = process.Trim();
        var slash = name.LastIndexOfAny(new[] { '\\', '/' });
        if (slash >= 0 && slash < name.Length - 1) name = name[(slash + 1)..];
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        return string.IsNullOrWhiteSpace(name) ? "it" : name;
    }

    /// <summary>"Button" as "button": the kind of control, lowercase, or nothing when the screen did not say.</summary>
    private static string Kind(string? controlType)
    {
        if (string.IsNullOrWhiteSpace(controlType)) return "";
        var kind = controlType.Trim().ToLowerInvariant();
        return kind is "edit" or "document" ? "field" : kind;
    }
}
