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

    [Fact]
    public void A_line_that_does_not_parse_costs_that_run_and_not_the_rest_of_the_history()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var history = new SkillHistory(dir);
            var skill = new Skill { Id = "save-a-note-1", Name = "save a note" };
            history.Append(skill, new RunResult { Verified = true, TotalMs = 5 }, DateTimeOffset.UtcNow, "a Windows PC");

            // A run that was cut off mid-write: the machine lost power, or the disk filled. Half a record, then the
            // next run written normally. Before this, the whole file failed to read and the window drew nothing.
            var path = history.FileFor(skill.Id);
            var whole = File.ReadAllLines(path);
            File.WriteAllLines(path, whole.Concat(new[] { "{\"runId\":\"half-a-record\",\"starts" }));
            history.Append(skill, new RunResult { Verified = true, TotalMs = 7 }, DateTimeOffset.UtcNow, "a Windows PC");

            var runs = history.Read(skill.Id);

            Assert.Equal(2, runs.Count);
            Assert.Equal(1, history.Skipped);
            Assert.All(runs, r => Assert.True(r.TotalMs is 5 or 7));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void A_history_that_grows_past_the_bound_keeps_the_newest_runs_and_drops_the_pictures_of_the_old()
    {
        var library = Path.Combine(Path.GetTempPath(), "dastur-library-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var history = new SkillHistory(Path.Combine(library, "history"));
            var skill = new Skill { Id = "every-ten-minutes", Name = "a skill that runs all day" };

            // A skill on a schedule writes a hundred and forty runs a day. Written straight into the file rather than
            // through Append, because this is about what happens to a history that is already long.
            var path = history.FileFor(skill.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var old = Enumerable.Range(0, SkillHistory.KeepRuns + 150)
                .Select(i => System.Text.Json.JsonSerializer.Serialize(
                    new RunRecord { RunId = $"old-{i:0000}", SkillId = skill.Id, StartedAt = DateTimeOffset.UnixEpoch.AddMinutes(i), TotalMs = i },
                    SkillHistory.Options));
            File.WriteAllLines(path, old);

            // Two of those runs kept pictures, and one folder that is not a run sits beside them.
            var runsRoot = Path.Combine(library, "runs");
            var dropped = Path.Combine(runsRoot, "old-0000");
            var kept = Path.Combine(runsRoot, "old-0649");
            var notARun = Path.Combine(runsRoot, "a folder a person made");
            foreach (var d in new[] { dropped, kept, notARun }) Directory.CreateDirectory(d);
            File.WriteAllText(Path.Combine(dropped, "step-00.png"), "not really a png");

            history.Append(skill, new RunResult { Verified = true, TotalMs = 9 }, DateTimeOffset.UtcNow, "a Windows PC");

            var runs = history.Read(skill.Id);
            Assert.Equal(SkillHistory.KeepRuns, runs.Count);
            Assert.Equal(9, runs[^1].TotalMs);
            // The oldest are the ones that went, and the newest are still there.
            Assert.DoesNotContain(runs, r => r.RunId == "old-0000");
            Assert.Contains(runs, r => r.RunId == "old-0649");
            // A dropped run takes its pictures with it, and nothing that is not a run is touched.
            Assert.False(Directory.Exists(dropped));
            Assert.True(Directory.Exists(kept));
            Assert.True(Directory.Exists(notARun));
        }
        finally
        {
            try { Directory.Delete(library, recursive: true); } catch { }
        }
    }

    [Fact]
    public void Pruning_never_deletes_anything_outside_the_folder_it_owns()
    {
        var library = Path.Combine(Path.GetTempPath(), "dastur-library-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var history = new SkillHistory(Path.Combine(library, "history"));
            var skill = new Skill { Id = "sneaky", Name = "a skill whose history was edited by hand" };
            var path = history.FileFor(skill.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            // A run id that tries to point outside the evidence folder. It is refused rather than trusted.
            var outside = Path.Combine(library, "keep-me");
            Directory.CreateDirectory(outside);
            var old = Enumerable.Range(0, SkillHistory.KeepRuns + 150)
                .Select(i => System.Text.Json.JsonSerializer.Serialize(
                    new RunRecord { RunId = i == 0 ? "../../keep-me" : $"run-{i:0000}", StartedAt = DateTimeOffset.UnixEpoch.AddMinutes(i) },
                    SkillHistory.Options));
            File.WriteAllLines(path, old);

            history.Append(skill, new RunResult { Verified = true }, DateTimeOffset.UtcNow, "a Windows PC");

            Assert.True(Directory.Exists(outside), "a run id must not be able to point the pruner outside its own folder");
        }
        finally
        {
            try { Directory.Delete(library, recursive: true); } catch { }
        }
    }

    [Fact]
    public void The_newest_runs_are_read_without_reading_the_old_ones()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var history = new SkillHistory(root);
            var skill = new Skill { Id = "busy-skill", Name = "a skill on a schedule" };
            var path = history.FileFor(skill.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // One bad line in the middle, which the bounded read must not even look at: the last runs still come back.
            var lines = Enumerable.Range(0, 400)
                .Select(i => System.Text.Json.JsonSerializer.Serialize(
                    new RunRecord { RunId = $"run-{i:000}", StartedAt = DateTimeOffset.UnixEpoch.AddMinutes(i), TotalMs = i },
                    SkillHistory.Options))
                .ToList();
            lines.Insert(200, "{\"runId\":\"half");
            File.WriteAllLines(path, lines);

            var last = history.Last(skill.Id, 3);

            // In the order they were written, like Read: the caller that wants the newest first reverses it, the same way
            // it already does for the card.
            Assert.Equal(new[] { "run-397", "run-398", "run-399" }, last.Select(r => r.RunId).ToArray());
            // 401 records were written: the 400 runs and the damaged line, which was written even though it cannot be
            // read. The count says what is on disk, not what could be parsed.
            Assert.Equal(401, history.Count());
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void The_newest_runs_across_every_skill_are_the_newest_ones_and_the_count_says_how_many_there_are()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-history-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var history = new SkillHistory(root);
            Directory.CreateDirectory(root);
            for (var s = 0; s < 3; s++)
            {
                var skillId = $"skill-{s}";
                var lines = Enumerable.Range(0, 60)
                    .Select(i => System.Text.Json.JsonSerializer.Serialize(
                        new RunRecord
                        {
                            RunId = $"{skillId}-{i:00}",
                            StartedAt = DateTimeOffset.UnixEpoch.AddMinutes(i * 10 + s),
                            TotalMs = i,
                        },
                        SkillHistory.Options));
                File.WriteAllLines(history.FileFor(skillId), lines);
            }

            var recent = history.Recent(10);

            Assert.Equal(10, recent.Count);
            Assert.Equal(180, history.Count());
            // Newest first across skills, not newest-first within one file.
            Assert.Equal("skill-2-59", recent[0].RunId);
            Assert.Equal("skill-0-59", recent[2].RunId);
            Assert.True(recent.Zip(recent.Skip(1)).All(p => p.First.StartedAt >= p.Second.StartedAt));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
