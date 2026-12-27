using System.Text.RegularExpressions;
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
    /// <summary>
    /// Why nothing was kept, as a token the window's own table has a sentence for: promotion-unfinished,
    /// promotion-nothing-replayed, promotion-cannot-check. The sentence above stays as the record of what this layer
    /// said and as the fallback for a window whose table has no word for the code, so an Arabic window does not print
    /// this layer's English at a person.
    /// </summary>
    public string ReasonCode { get; init; } = "";
    /// <summary>
    /// What the skill was missing, in this layer's own words. They are the run's account of itself rather than a
    /// sentence the window wrote, so they are shown beside the sentence and not inside it.
    /// </summary>
    public IReadOnlyList<string> Problems { get; init; } = Array.Empty<string>();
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
    public const int MaxNameLength = 56;

    public static PromotionResult Promote(AskResult result, string goal, SkillLibrary library, string? name = null)
    {
        if (result.Status != AskStatus.Done)
            return new PromotionResult
            {
                ReasonCode = "promotion-unfinished",
                Reason = $"the run did not finish ({result.Status}), so nothing was kept",
            };

        if (result.Recording is null)
            return new PromotionResult
            {
                ReasonCode = "promotion-nothing-replayed",
                Reason = "the run finished but kept no record of what it did, so there is nothing to replay",
            };

        var skill = new SkillCompiler().Compile(result.Recording, new CompileOptions
        {
            Name = NameFor(string.IsNullOrWhiteSpace(name) ? goal : name!, library.List()),
        });
        skill.Origin = "asked";
        skill.Asked = goal;
        skill.Provenance = result.Provenance.ToList();

        var problems = SkillStore.Validate(skill);
        if (problems.Count > 0)
            return new PromotionResult
            {
                ReasonCode = "promotion-cannot-check",
                Problems = problems,
                Reason = "what it did cannot check itself, so it was not kept: " + string.Join("; ", problems),
            };

        library.Save(skill);
        return new PromotionResult { Skill = skill, Reason = $"kept as \"{skill.Name}\" ({skill.Id})" };
    }

    /// <summary>
    /// A name a person would recognise, taken from what they asked for, and made unique in the library so two
    /// tasks that start the same way do not overwrite each other.
    ///
    /// The name is a phrase, not the front of a sentence: it stops at the first clause, cuts on a word boundary,
    /// and never ends on an article or a preposition, because "Put the words hello from a model into the" is what
    /// a name looks like when nobody read it. The words a person quoted are their content, not the name of the
    /// task, so they become "your text".
    /// </summary>
    public static string NameFor(string goal, IReadOnlyList<Skill> existing)
    {
        var name = Phrase(goal);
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

    private static readonly string[] StopWords =
    {
        "a", "an", "the", "into", "in", "on", "onto", "to", "from", "of", "with", "for", "at", "by", "and",
        "then", "that", "which", "so", "my", "your",
    };

    /// <summary>The phrase itself: one clause, at most eight words, no trailing filler.</summary>
    public static string Phrase(string goal)
    {
        var text = goal ?? "";

        // What a person quoted is their content, not the name of the task.
        text = Regex.Replace(text, "\\bthe (?:words|text)\\s+\"[^\"]*\"", "your text", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "\"([^\"]*)\"", "$1");

        // The first clause only: a name that runs into "then click Save" is two tasks in one name.
        // A dash is how people separate the task from the evidence: "press Save note - you will know it worked when
        // the status line says it saved". It is a clause break like a comma, and without it the name ended in " -".
        var cut = Regex.Split(text, @"\s*(?:,\s*then\b|,|;|\.(?:\s|$)|\s+[-\u2013\u2014]\s+|\bthen\b)",
            RegexOptions.IgnoreCase)[0];

        var cleaned = new string(cut.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' ? c : ' ').ToArray());
        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        // Twelve, not eight: a person's ask often names the field and the button in one breath - "put your text into
        // the body field and press Save note" - and cutting at eight kept the field and dropped the button, which is
        // the half that says what the task is.
        if (words.Count > 12) words = words.Take(12).ToList();
        while (words.Count > 1 && StopWords.Contains(words[^1].ToLowerInvariant())) words.RemoveAt(words.Count - 1);

        var phrase = string.Join(" ", words);
        if (phrase.Length > MaxNameLength)
        {
            phrase = phrase[..MaxNameLength];
            var lastSpace = phrase.LastIndexOf(' ');
            if (lastSpace > 0) phrase = phrase[..lastSpace];
            phrase = phrase.TrimEnd(' ', ',', '-', '\'');
        }
        return phrase;
    }
}
