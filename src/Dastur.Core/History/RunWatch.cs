using Dastur.Core.History;

namespace Dastur.Core.History;

/// <summary>
/// The runs a person has not seen yet, and should hear about.
///
/// A skill that runs on a key or a schedule runs when nobody is watching, which is the whole point - and that is
/// exactly when a failure goes unnoticed. The window keeps showing the last thing it drew, so a scheduled skill that
/// stopped working three days ago looks exactly like one that is fine. This is what makes the difference audible: the
/// failures that happened while the person was not looking, in the order they happened, each with the sentence the
/// run itself wrote.
/// </summary>
public static class RunWatch
{
    /// <summary>
    /// Failures at or after <paramref name="since"/> that nobody has been told about. A run the person started from the
    /// window is not news - they watched it happen - and a paused run is a decision they made, not a failure.
    /// </summary>
    public static IReadOnlyList<RunRecord> Unseen(IEnumerable<RunRecord> runs, DateTimeOffset since,
        IReadOnlyCollection<string>? alreadyTold = null)
    {
        var told = alreadyTold ?? Array.Empty<string>();
        return runs
            .Where(r => r.StartedAt >= since)
            .Where(r => !string.Equals(r.Status, "verified", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(r.Status, "verified-healed", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(r.Status, "paused", StringComparison.OrdinalIgnoreCase))
            .Where(r => !string.Equals(r.Trigger, "app", StringComparison.OrdinalIgnoreCase))
            .Where(r => !told.Contains(r.RunId))
            .OrderBy(r => r.StartedAt)
            .ToList();
    }

    /// <summary>One line a person can read in a notification: what failed, how it was started, and why.</summary>
    public static string Sentence(RunRecord run)
    {
        var name = string.IsNullOrWhiteSpace(run.SkillName) ? run.SkillId : run.SkillName;
        var how = run.Trigger switch
        {
            "hotkey" => "when you pressed its key",
            "schedule" => "on its schedule",
            "manual" => "when it was run",
            _ => "when it was run",
        };
        var why = string.IsNullOrWhiteSpace(run.Reason) ? "it did not finish" : run.Reason!.Trim();
        if (why.Length > 160) why = why[..160].TrimEnd() + "...";
        return $"{name} did not work {how}: {why}";
    }
}
