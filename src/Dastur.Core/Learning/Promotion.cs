using Dastur.Core.Ask;
using Dastur.Core.Compile;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Store;

namespace Dastur.Core.Learning;

/// <summary>What happened when a finished run was offered to the shelf.</summary>
public sealed class PromotionResult
{
    public Skill? Skill { get; init; }
    public string Reason { get; init; } = "";
    public bool Promoted => Skill is not null;
}

/// <summary>
/// The last step of the loop: work a model figured out once becomes a skill on the shelf, so the next run of the
/// same task costs nothing and needs no model at all.
///
/// Promotion is not a reward for trying. It needs a run that finished and a skill that can check itself; anything
/// less is refused with the reason, because a half-understood task kept on the shelf is worse than no skill.
/// </summary>
public static class SkillPromoter
{
    public const int MaxNameLength = 48;

    public static PromotionResult Promote(AskResult result, string goal, SkillLibrary library, string? name = null)
    {
        if (result.Status != AskStatus.Done)
            return new PromotionResult { Reason = $"the run did not finish ({result.Status}), so nothing was kept" };

        if (result.Recording is null)
            return new PromotionResult { Reason = "the run finished but kept no record of what it did, so there is nothing to replay" };

        var skill = new SkillCompiler().Compile(result.Recording, new CompileOptions
        {
            Name = NameFor(string.IsNullOrWhiteSpace(name) ? goal : name!, library.List()),
        });
        skill.Origin = "asked";
        skill.Asked = goal;

        var problems = SkillStore.Validate(skill);
        if (problems.Count > 0)
            return new PromotionResult { Reason = "what it did cannot check itself, so it was not kept: " + string.Join("; ", problems) };

        library.Save(skill);
        return new PromotionResult { Skill = skill, Reason = $"kept as \"{skill.Name}\" ({skill.Id})" };
    }

    /// <summary>
    /// A name a person would recognise, taken from what they asked for, and made unique in the library so two
    /// tasks that start the same way do not overwrite each other.
    /// </summary>
    public static string NameFor(string goal, IReadOnlyList<Skill> existing)
    {
        var cleaned = new string(goal.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' ? c : ' ').ToArray());
        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var name = string.Join(" ", words.Take(9));
        if (name.Length > MaxNameLength) name = name[..MaxNameLength].TrimEnd(' ', ',', '-');
        if (name.Length == 0) name = "a task I asked for";
        name = char.ToUpperInvariant(name[0]) + name[1..];

        var taken = existing.Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!taken.Contains(name)) return name;

        for (var n = 2; ; n++)
        {
            var candidate = $"{name} ({n})";
            if (!taken.Contains(candidate)) return candidate;
        }
    }
}
