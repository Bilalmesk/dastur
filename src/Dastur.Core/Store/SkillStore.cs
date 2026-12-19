using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dastur.Core.Model;
using Dastur.Core.Replay;

namespace Dastur.Core.Store;

public static class SkillStore
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // A skill file is meant to be read and edited by a person, including in Arabic.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static string ToJson(Skill skill) => JsonSerializer.Serialize(skill, Options);

    public static Skill FromJson(string json) =>
        JsonSerializer.Deserialize<Skill>(json, Options) ?? throw new InvalidDataException("empty skill");

    public static void Save(Skill skill, string path)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, ToJson(skill));
    }

    public static Skill Load(string path) => FromJson(File.ReadAllText(path));

    /// <summary>Refuses a skill that cannot replay, before it wastes a run.</summary>
    public static IReadOnlyList<string> Validate(Skill skill)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(skill.Name)) problems.Add("skill has no name");
        if (skill.Steps.Count == 0) problems.Add("skill has no steps");
        if (skill.Assertions.Count == 0)
            problems.Add("skill has no assertions, so a run could not tell success from a blank screen");

        var declared = skill.Parameters.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var slot in ParamBinder.SlotsIn(skill))
            if (!declared.Contains(slot)) problems.Add($"placeholder {{{{{slot}}}}} has no parameter");

        for (var i = 0; i < skill.Steps.Count; i++)
        {
            var step = skill.Steps[i];
            if (step.Index != i) problems.Add($"step {i} is numbered {step.Index}");
            if ((step.Kind is StepKind.Invoke or StepKind.Focus or StepKind.SetText) && step.Target is null)
                problems.Add($"step {i} ({step.Kind}) has no target");
            if (step.Kind == StepKind.SetText && step.Text is null)
                problems.Add($"step {i} types nothing");
        }
        return problems;
    }
}
