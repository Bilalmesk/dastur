using Dastur.Core.History;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// What the window tells a person about runs that happened while they were not looking. A skill on a schedule that
/// stopped working is invisible otherwise: the shelf keeps showing the last thing it drew.
/// </summary>
public class RunWatchTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 1, 0, 0, TimeSpan.Zero);

    private static RunRecord Run(string id, string status, string trigger, int minutesAfterStart, string? reason = null) => new()
    {
        RunId = id,
        SkillId = "notepad-note",
        SkillName = "notepad note",
        Status = status,
        Trigger = trigger,
        StartedAt = Start.AddMinutes(minutesAfterStart),
        Reason = reason,
    };

    [Fact]
    public void A_failure_on_a_schedule_while_the_window_was_idle_is_reported()
    {
        var runs = new[]
        {
            Run("a", "verified", "schedule", 1),
            Run("b", "failed", "schedule", 2, "it stopped responding after 5 minutes"),
        };

        var unseen = RunWatch.Unseen(runs, Start);

        var one = Assert.Single(unseen);
        Assert.Equal("b", one.RunId);
        Assert.Contains("did not work on its schedule", RunWatch.Sentence(one));
        Assert.Contains("it stopped responding after 5 minutes", RunWatch.Sentence(one));
    }

    [Fact]
    public void What_the_person_watched_happen_is_not_news()
    {
        var runs = new[]
        {
            Run("a", "failed", "app", 1, "a control was missing"),
            Run("b", "paused", "hotkey", 2, "you stopped it"),
            Run("c", "verified", "hotkey", 3),
        };

        Assert.Empty(RunWatch.Unseen(runs, Start));
    }

    [Fact]
    public void A_failure_from_before_the_window_opened_is_left_alone()
    {
        var runs = new[] { Run("a", "failed", "schedule", -30, "the window was closed") };

        Assert.Empty(RunWatch.Unseen(runs, Start));
    }

    [Fact]
    public void A_failure_is_reported_once()
    {
        var runs = new[] { Run("a", "failed", "schedule", 1, "the window went away") };

        Assert.Single(RunWatch.Unseen(runs, Start));
        Assert.Empty(RunWatch.Unseen(runs, Start, new[] { "a" }));
    }

    [Fact]
    public void Several_failures_are_reported_oldest_first()
    {
        var runs = new[]
        {
            Run("b", "failed", "schedule", 5, "second"),
            Run("a", "failed", "hotkey", 1, "first"),
        };

        Assert.Equal(new[] { "a", "b" }, RunWatch.Unseen(runs, Start).Select(r => r.RunId));
    }

    [Fact]
    public void A_long_reason_is_cut_so_the_notification_can_be_read()
    {
        var long_ = new string('x', 400);
        var sentence = RunWatch.Sentence(Run("a", "failed", "schedule", 1, long_));

        Assert.True(sentence.Length < 220, sentence);
        Assert.EndsWith("...", sentence);
    }
}
