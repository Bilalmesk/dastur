using Dastur.Core.Model;

namespace Dastur.Core.Ask;

/// <summary>
/// What changed on screen between two looks, in one sentence a model can read. A model that is only given the
/// current screen has no way to tell that its own action worked, which is why it does the same thing again; this is
/// the smallest honest answer to that, and it is computed from the screen rather than assumed.
/// </summary>
public static class ScreenDiff
{
    public static string Between(IReadOnlyList<ElementTarget> before, IReadOnlyList<ElementTarget> after)
    {
        var old = Index(before);
        var changes = new List<string>();

        foreach (var element in after)
        {
            var key = Key(element);
            if (!old.TryGetValue(key, out var was))
            {
                if (!string.IsNullOrWhiteSpace(element.Value))
                    changes.Add($"{Label(element)} appeared, holding \"{Short(element.Value!)}\"");
                else
                    changes.Add($"{Label(element)} appeared");
                continue;
            }

            if (!string.Equals(was.Value ?? "", element.Value ?? "", StringComparison.Ordinal))
                changes.Add($"{Label(element)} now holds \"{Short(element.Value ?? "")}\"");
            else if (!string.Equals(was.Name ?? "", element.Name ?? "", StringComparison.Ordinal))
                changes.Add($"{Label(element)} now reads \"{Short(element.Name ?? "")}\"");
        }

        foreach (var element in before)
        {
            if (!after.Any(a => Key(a) == Key(element)))
                changes.Add($"{Label(element)} went away");
        }

        return changes.Count == 0 ? "nothing visible changed" : string.Join("; ", changes.Take(4));
    }

    private static Dictionary<string, ElementTarget> Index(IReadOnlyList<ElementTarget> controls)
    {
        var map = new Dictionary<string, ElementTarget>(StringComparer.Ordinal);
        foreach (var control in controls) map[Key(control)] = control;
        return map;
    }

    private static string Key(ElementTarget target) =>
        !string.IsNullOrEmpty(target.AutomationId)
            ? $"{target.ControlType}|{target.AutomationId}"
            : $"{target.ControlType}|{target.Name}";

    private static string Label(ElementTarget target) =>
        !string.IsNullOrEmpty(target.Name) ? $"\"{target.Name}\"" : target.ControlType ?? "a control";

    private static string Short(string text) => text.Length <= 80 ? text : text[..80] + "...";
}
