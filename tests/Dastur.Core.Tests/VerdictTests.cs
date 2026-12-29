using Dastur.Core.Library;
using Dastur.Core.Store;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A run has three verdicts, not two. A press, a click, a typed key and a typed word can all do nothing and still look
/// done, so "no step failed" is not the same as "it worked": the run that cannot tell the difference says so rather
/// than claiming the second. The three must never come out looking the same - a run with no check that could fail is
/// not a run whose check passed.
/// </summary>
public class VerdictTests
{
    private static Skill SkillWith(params Step[] steps) => new()
    {
        Name = "test",
        Steps = steps.Select((s, i) => { s.Index = i; return s; }).ToList(),
        Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" } },
    };

    private static (ReplayEngine Engine, FakeResolver Resolver, FakeDesktop Desktop) Rig()
    {
        var resolver = new FakeResolver();
        var desktop = new FakeDesktop();
        resolver.Windows.Add("Notepad");
        desktop.Processes.Add("Notepad");
        return (new ReplayEngine(resolver, new FakeInput(), desktop, new FakeClock()), resolver, desktop);
    }

    [Fact]
    public void A_press_that_nothing_checks_is_not_called_verified()
    {
        // The shape measured on the runner: the button is pressed, the window is on screen, and nothing anywhere asks
        // whether the press did anything. It used to be recorded as verified.
        var (engine, resolver, _) = Rig();
        var save = Build.Button("Save", "save");
        resolver.Elements.Add(save);

        var result = engine.Run(SkillWith(Build.Invoke(save)));

        Assert.True(result.Verified);
        Assert.True(result.Unverified);
        Assert.Equal("unverified", result.Status);
        Assert.NotEqual("verified", result.Status);
        Assert.Equal(FailureCodes.NoCheck, result.ReasonCode);
        Assert.Contains("\"Save\"", result.Reason);
        Assert.Contains("does not claim it worked", result.Reason);
    }

    [Fact]
    public void A_press_that_a_file_check_could_catch_is_verified()
    {
        var (engine, resolver, desktop) = Rig();
        var save = Build.Button("Save", "save");
        resolver.Elements.Add(save);
        desktop.Files.Add(@"C:\work\note.txt");
        var skill = SkillWith(Build.Invoke(save));
        skill.Assertions.Add(new Assertion { Kind = AssertionKind.FileExists, Value = @"C:\work\note.txt" });

        var result = engine.Run(skill);

        Assert.Equal("verified", result.Status);
        Assert.False(result.Unverified);
    }

    [Fact]
    public void A_typed_word_checked_on_the_control_it_was_typed_into_is_verified()
    {
        var (engine, resolver, _) = Rig();
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(body);
        resolver.Texts[body.Name ?? "Body"] = "hello";
        var skill = SkillWith(Build.Type(body, "hello"));
        skill.Assertions.Add(new Assertion { Kind = AssertionKind.TextPresent, Value = "hello", Target = body });

        var result = engine.Run(skill);

        Assert.Equal("verified", result.Status);
    }

    [Fact]
    public void A_skill_with_no_step_that_can_fail_silently_is_verified()
    {
        // Waiting for a window throws when it never comes, so there is nothing here that could have done nothing
        // quietly: this run can say it worked.
        var (engine, _, _) = Rig();
        var skill = new Skill
        {
            Name = "test",
            Steps =
            {
                new Step
                {
                    Index = 0, Kind = StepKind.Wait,
                    Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Notepad" },
                },
            },
            Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" } },
        };

        var result = engine.Run(skill);

        Assert.Equal("verified", result.Status);
        Assert.False(result.Unverified);
    }

    [Fact]
    public void A_window_being_on_screen_does_not_cover_a_press()
    {
        var press = Build.Invoke(Build.Button("Save", "save"));

        Assert.False(SilentSteps.Covers(press, new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" }));
        Assert.True(SilentSteps.Covers(press, new Assertion { Kind = AssertionKind.FileExists, Value = @"C:\a.txt" }));
        Assert.True(SilentSteps.Covers(press, new Assertion { Kind = AssertionKind.ElementGone, Target = Build.Button("Save", "save") }));
    }

    [Fact]
    public void A_check_that_something_is_gone_asks_the_live_screen_every_time()
    {
        // The kind exists so a press that closes its own window can be checked, and it is asked of the live screen at
        // run time like every other check: nothing about the answer comes from the recording. A run where the press did
        // nothing finds the control still there and fails; the same skill on a screen where it went passes.
        var pressed = Build.Button("OK", "ok");
        var dialog = Build.Button("This dialog", "dialog");
        Skill Skill() => new()
        {
            Name = "close the dialog",
            Steps = { new Step { Index = 0, Kind = StepKind.Invoke, Target = pressed } },
            Assertions =
            {
                new Assertion { Kind = AssertionKind.WindowPresent, Value = "Note" },
                new Assertion { Kind = AssertionKind.ElementGone, Value = "This dialog", Target = dialog },
            },
        };

        // The dialog is still on the screen after the press: the check fails, so the run does not claim it worked.
        var stillThere = new FakeResolver();
        stillThere.Windows.Add("Note");
        stillThere.Elements.Add(pressed);
        stillThere.Elements.Add(dialog);
        var first = new ReplayEngine(stillThere, new FakeInput(), new FakeDesktop(), new FakeClock()).Run(Skill());
        Assert.NotEqual("verified", first.Status);
        Assert.Contains(first.Assertions, a => !a.Ok && a.Code == FailureCodes.AssertionGone);

        // Gone, because the press closed it: the same skill on the same machine passes. Nothing about the answer came
        // from the recording.
        var closed = new FakeResolver();
        closed.Windows.Add("Note");
        closed.Elements.Add(pressed);
        var second = new ReplayEngine(closed, new FakeInput(), new FakeDesktop(), new FakeClock()).Run(Skill());
        Assert.Equal("verified", second.Status);
    }

    [Fact]
    public void The_unverified_rate_may_rise_only_as_a_regression_and_fall_only_with_a_reason()
    {
        // The verdict is only worth having if the rate it produces falls because the compiler got better, never because
        // the bar moved. So the number is recorded, a rise fails outright, and a fall has to move the file and say what
        // the compiler learned - in the same commit. Soundness outranks the number: a check that can fail on a run that
        // worked is worse than no check, and the rate may never be bought with one.
        var skills = new List<Skill> { SampleSkill.For(new SampleEditor("notepad", "Edit", "Text Editor", null, "Edit"), DateTimeOffset.UnixEpoch) };
        foreach (var file in Directory.GetFiles(RepoPath("samples"), "*.skill.json"))
        {
            var skill = System.Text.Json.JsonSerializer.Deserialize<Skill>(File.ReadAllText(file),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } });
            if (skill is not null) skills.Add(skill);
        }

        var unverified = skills.Count(s => SilentSteps.Unchecked(s).Count > 0);
        var recorded = File.ReadAllLines(RepoPath("docs/unverified-rate.txt"))
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith("#"))
            .Select(l => System.Text.RegularExpressions.Regex.Match(l, @"^(\d+) of (\d+)"))
            .Where(m => m.Success)
            .ToList();
        var last = recorded.LastOrDefault();
        Assert.True(last is not null, "docs/unverified-rate.txt holds no measured line, so there is nothing to compare with");
        var was = int.Parse(last!.Groups[1].Value);
        var of = int.Parse(last.Groups[2].Value);
        var now = $"{unverified} of {skills.Count}";

        Assert.True(skills.Count == of,
            $"the number of skills this repository ships changed from {of} to {skills.Count}, so the recorded rate '{last.Value}' no longer measures the same thing: record the new line and say what changed");
        Assert.True(unverified <= was,
            $"the unverified rate rose from {was} of {of} to {now}: a skill that was verified now cannot say it worked, which is a regression rather than a measurement");
        Assert.True(unverified == was,
            $"the unverified rate fell from {was} of {of} to {now}. That is the improvement this work is for, and it needs " +
            "docs/unverified-rate.txt to move with it and a line saying what the compiler learned, in the same commit - " +
            "and it must be the compiler learning something the recording shows, never a looser definition of a check, " +
            "because a check that can fail on a run that worked is worse than no check");
    }

    /// <summary>The repository root, found by walking up from the test binary until the folder with the solution is there.</summary>
    private static string RepoPath(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Dastur.sln")))
            dir = dir.Parent;
        if (dir is null) throw new InvalidOperationException("the repository root was not found above the test binary");
        return Path.Combine(dir.FullName, relative);
    }
}
