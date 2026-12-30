using Dastur.Core.Model;

namespace Dastur.Core.Targeting;

public enum MatchStatus { Unique, None, Ambiguous }

public sealed record FoundElement(ElementTarget Target, object? Handle = null)
{
    /// <summary>
    /// Whether the platform says this field masks what is typed into it. Read from UI Automation by the Windows resolver,
    /// carried here so the engine and the run record can treat the value as a secret without knowing what UI Automation is.
    /// </summary>
    public bool IsPassword { get; init; }
}

public sealed record Candidate(FoundElement Element, double Score, string Reason);

public sealed record MatchResult(MatchStatus Status, Candidate? Best, IReadOnlyList<Candidate> Candidates, string Detail)
{
    public FoundElement? Element => Status == MatchStatus.Unique ? Best?.Element : null;
}

/// <summary>
/// Scores what is on screen against what the recording described. Two rules matter more than the
/// weights: a candidate that contradicts a recorded identity field is rejected outright, and a tie
/// is reported as ambiguous instead of picking one. Guessing here is how an automation clicks the
/// wrong window and then reports success.
/// </summary>
public static class ElementMatcher
{
    public const double AcceptThreshold = 60;
    public const double UniqueMargin = 15;

    public static MatchResult Choose(ElementTarget want, IReadOnlyList<FoundElement> candidates)
    {
        var scored = new List<Candidate>();
        foreach (var c in candidates)
        {
            var (score, reason, rejected) = Score(want, c.Target);
            if (rejected) continue;
            scored.Add(new Candidate(c, score, reason));
        }

        scored = scored.Where(c => c.Score > 0).OrderByDescending(c => c.Score).ToList();
        if (scored.Count == 0)
            return new MatchResult(MatchStatus.None, null, scored, $"nothing matched {want.Describe()}");

        var best = scored[0];
        if (best.Score < AcceptThreshold)
            // The best candidate comes back with the failure. It is not a match - Element is null unless the status is
            // Unique, so nothing can be clicked by mistake - but the caller can say what nearly matched. Without it, a
            // person whose control was one word off was told that nothing on the screen looked like it, which is a worse
            // answer than the truth and the sentence for it could never appear at all.
            return new MatchResult(MatchStatus.None, best, scored,
                $"closest was {best.Element.Target.Describe()} at {best.Score:0} (needs {AcceptThreshold:0})");

        if (scored.Count > 1 && best.Score - scored[1].Score < UniqueMargin)
            return new MatchResult(MatchStatus.Ambiguous, null, scored,
                $"{scored.Count} controls match {want.Describe()} within {UniqueMargin:0} points: " +
                string.Join("; ", scored.Take(3).Select(s => $"{s.Element.Target.Describe()} {s.Score:0}")));

        return new MatchResult(MatchStatus.Unique, best, scored, best.Reason);
    }

    public static (double Score, string Reason, bool Rejected) Score(ElementTarget want, ElementTarget have)
    {
        if (!string.IsNullOrEmpty(want.Process) && !string.IsNullOrEmpty(have.Process) &&
            !string.Equals(want.Process, have.Process, StringComparison.OrdinalIgnoreCase))
            return (0, "different process", true);

        if (!string.IsNullOrEmpty(want.ControlType) && !string.IsNullOrEmpty(have.ControlType) &&
            !string.Equals(want.ControlType, have.ControlType, StringComparison.OrdinalIgnoreCase))
            return (0, "different control type", true);

        if (!string.IsNullOrEmpty(want.AutomationId) &&
            !string.Equals(want.AutomationId, have.AutomationId, StringComparison.Ordinal))
            return (0, "different automation id", true);

        double score = 0;
        var reasons = new List<string>();

        if (!string.IsNullOrEmpty(want.AutomationId))
        {
            score += 100;
            reasons.Add("automation id");
        }

        if (!string.IsNullOrEmpty(want.Name))
        {
            if (string.Equals(want.Name, have.Name, StringComparison.Ordinal)) { score += 45; reasons.Add("name"); }
            else if (have.Name is not null && have.Name.Contains(want.Name!, StringComparison.OrdinalIgnoreCase)) { score += 20; reasons.Add("name contains"); }
        }

        if (!string.IsNullOrEmpty(want.ControlType) &&
            string.Equals(want.ControlType, have.ControlType, StringComparison.OrdinalIgnoreCase))
        {
            score += 15;
            reasons.Add("control type");
        }

        if (!string.IsNullOrEmpty(want.ClassName) &&
            string.Equals(want.ClassName, have.ClassName, StringComparison.OrdinalIgnoreCase))
        {
            score += 10;
            reasons.Add("class");
        }

        if (want.Path.Count > 0 && have.Path.Count > 0)
        {
            var matched = want.Path.Count(a => have.Path.Any(b => AncestorMatches(a, b)));
            if (matched > 0)
            {
                score += Math.Min(40, matched * 20);
                reasons.Add($"{matched} ancestor(s)");
            }
        }

        return (score, reasons.Count == 0 ? "no identity fields matched" : string.Join(", ", reasons), false);
    }

    private static bool AncestorMatches(Ancestor want, Ancestor have)
    {
        var idOk = !string.IsNullOrEmpty(want.AutomationId)
            ? string.Equals(want.AutomationId, have.AutomationId, StringComparison.Ordinal)
            : string.Equals(want.Name, have.Name, StringComparison.Ordinal);
        var typeOk = string.IsNullOrEmpty(want.ControlType) ||
                     string.Equals(want.ControlType, have.ControlType, StringComparison.OrdinalIgnoreCase);
        return idOk && typeOk;
    }
}
