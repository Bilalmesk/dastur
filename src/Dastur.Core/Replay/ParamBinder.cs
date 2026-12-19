using System.Text.RegularExpressions;
using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>Fills {{name}} placeholders from the values given at run time, and refuses to run on a missing one.</summary>
public static class ParamBinder
{
    private static readonly Regex Slot = new(@"\{\{\s*([A-Za-z0-9_\-]+)\s*\}\}", RegexOptions.Compiled);

    public static (string? Text, List<string> Missing) Bind(string? text, IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrEmpty(text)) return (text, new List<string>());
        var missing = new List<string>();
        var result = Slot.Replace(text!, m =>
        {
            var name = m.Groups[1].Value;
            if (values.TryGetValue(name, out var v)) return v;
            missing.Add(name);
            return m.Value;
        });
        return (result, missing);
    }

    public static IReadOnlyList<string> SlotsIn(Skill skill)
    {
        var names = new List<string>();
        foreach (var step in skill.Steps)
        {
            if (step.Text is null) continue;
            foreach (Match m in Slot.Matches(step.Text)) names.Add(m.Groups[1].Value);
        }
        foreach (var a in skill.Assertions)
            foreach (Match m in Slot.Matches(a.Value)) names.Add(m.Groups[1].Value);
        return names.Distinct().ToList();
    }
}
