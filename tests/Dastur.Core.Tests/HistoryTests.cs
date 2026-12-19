using Dastur.Core.History;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

public class HistoryTests
{
    [Fact]
    public void A_run_keeps_the_reason_it_clicked_where_it_clicked()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var history = new SkillHistory(root);
            var skill = new Skill { Id = "save-a-note-1", Name = "save a note" };
            var result = new RunResult
            {
                Verified = true,
                TotalMs = 12,
                Decisions =
                {
                    new Dastur.Core.Policy.StepDecision
                    {
                        StepIndex = 0,
                        Step = "invoke Button \"Save\"",
                        Rule = "geometry",
                        Confidence = 0.99,
                        Reason = "the button is at 1146,88, exactly where the skill put it",
                    },
                },
            };

            history.Append(skill, result, DateTimeOffset.UtcNow, "a Windows PC");
            var read = Assert.Single(history.Read(skill.Id));

            var decision = Assert.Single(read.Decisions);
            Assert.Equal("geometry", decision.Rule);
            Assert.Equal(0.99, decision.Confidence);
            Assert.Contains("exactly where the skill put it", decision.Reason);
        }
        finally
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch { }
        }
    }

    private static Skill Skill() => new() { Id = "save-a-note-1", Name = "save a note" };

    private static RunResult Result(string status, bool healed = false) => new()
    {
        Verified = status.StartsWith("verified", StringComparison.Ordinal),
        Healed = healed,
        TotalMs = 512,
        Steps = { new StepOutcome { Index = 0, Step = "invoke Button Save", Ok = true, ElapsedMs = 78 } },
        Assertions = { new AssertionOutcome { Assertion = "WindowPresent(\"Notepad\")", Ok = true } },
    };

    [Fact]
    public void A_run_is_appended_and_read_back()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("N"));
        var history = new SkillHistory(dir);

        history.Append(Skill(), Result("verified"), DateTimeOffset.UnixEpoch, "test-machine");

        var read = history.Read("save-a-note-1");
        var record = Assert.Single(read);
        Assert.Equal("verified", record.Status);
        Assert.False(record.Healed);
        Assert.Equal(512, record.TotalMs);
        Assert.Equal("test-machine", record.Machine);
        Assert.Single(record.Steps);
    }

    [Fact]
    public void A_healed_run_is_not_recorded_as_a_clean_one()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("N"));
        var history = new SkillHistory(dir);

        history.Append(Skill(), Result("verified-healed", healed: true), DateTimeOffset.UnixEpoch, "m");

        var record = Assert.Single(history.Read("save-a-note-1"));
        Assert.Equal("verified-healed", record.Status);
        Assert.True(record.Healed);
    }

    [Fact]
    public void Evidence_paths_are_kept_per_step()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("N"));
        var history = new SkillHistory(dir);

        history.Append(Skill(), Result("verified"), DateTimeOffset.UnixEpoch, "m",
            new Dictionary<int, string> { [0] = @"runs\1\step-0.png" });

        var record = Assert.Single(history.Read("save-a-note-1"));
        Assert.Equal(@"runs\1\step-0.png", record.Steps[0].Evidence);
    }

    [Fact]
    public void History_is_append_only_and_reads_newest_first_across_skills()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("N"));
        var history = new SkillHistory(dir);
        var skill = Skill();

        history.Append(skill, Result("verified"), DateTimeOffset.UnixEpoch, "m");
        history.Append(skill, Result("failed"), DateTimeOffset.UnixEpoch.AddMinutes(5), "m");
        history.Append(new Skill { Id = "other-1", Name = "other" }, Result("verified"),
            DateTimeOffset.UnixEpoch.AddMinutes(10), "m");

        Assert.Equal(2, history.Read("save-a-note-1").Count);
        var all = history.ReadAll();
        Assert.Equal(3, all.Count);
        Assert.Equal("other", all[0].SkillName);
        Assert.Equal("failed", all[1].Status);
    }

    [Fact]
    public void A_missing_history_file_is_empty_rather_than_an_error()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("N"));
        Assert.Empty(new SkillHistory(dir).Read("never-ran"));
    }
}
