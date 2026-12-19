using Dastur.Core.Model;

namespace Dastur.Core.Ask;

/// <summary>
/// The screen as it was when the run began, so the app can tell what this run changed from what was already there.
///
/// Without it, an ask whose evidence is "the status line says it saved" would be satisfied by a control that was
/// already called "Status" before anything happened. A word only counts as evidence when the control showing it has
/// changed, or appeared, since the run started.
/// </summary>
public sealed class ScreenBefore
{
    private readonly Dictionary<string, (string Holds, string Reads)> _before;

    private ScreenBefore(Dictionary<string, (string, string)> before) => _before = before;

    public static ScreenBefore Of(IEnumerable<ElementTarget> controls)
    {
        var map = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        foreach (var control in controls) map[Key(control)] = (control.Value ?? "", control.Name ?? "");
        return new ScreenBefore(map);
    }

    /// <summary>Whether this control is new, or the words it shows are not the words it showed before the run.</summary>
    public bool HasChanged(ElementTarget control, string text)
    {
        if (!_before.TryGetValue(Key(control), out var was)) return true;

        var isHeld = string.Equals(text, control.Value, StringComparison.Ordinal);
        return isHeld
            ? !string.Equals(was.Holds, text, StringComparison.Ordinal)
            : !string.Equals(was.Reads, text, StringComparison.Ordinal);
    }

    private static string Key(ElementTarget target) =>
        !string.IsNullOrEmpty(target.AutomationId)
            ? $"{target.ControlType}|{target.AutomationId}"
            : $"{target.ControlType}|{target.Name}";
}
