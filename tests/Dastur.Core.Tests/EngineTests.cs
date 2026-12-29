using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

public class EngineTests
{
    // The file the work saves. A press can do nothing and still look done, so a skill that means to be verified needs a
    // check that could fail on account of the press; a window being on screen is not one, because the window was there
    // before the press. These tests are about the engine's behaviour rather than about the verdict, so the skill they
    // run holds the check a person would have added.
    private const string SavedFile = @"C:\work\note.txt";

    private static Skill SkillWith(params Step[] steps) => new()
    {
        Name = "test",
        Steps = steps.Select((s, i) => { s.Index = i; return s; }).ToList(),
        Assertions =
        {
            new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" },
            new Assertion { Kind = AssertionKind.FileExists, Value = SavedFile },
        },
    };

    private static (ReplayEngine Engine, FakeResolver Resolver, FakeInput Input, FakeDesktop Desktop, FakeClock Clock) Rig()
    {
        var resolver = new FakeResolver();
        var input = new FakeInput();
        var desktop = new FakeDesktop();
        desktop.Files.Add(SavedFile);
        var clock = new FakeClock();
        resolver.Windows.Add("Notepad");
        // The program is running in these tests; whether its window shows up is the thing under test.
        desktop.Processes.Add("Notepad");
        return (new ReplayEngine(resolver, input, desktop, clock), resolver, input, desktop, clock);
    }

    [Fact]
    public void A_skill_that_runs_clean_is_verified()
    {
        var (engine, resolver, _, _, _) = Rig();
        var save = Build.Button("Save", "save");
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(save);
        resolver.Elements.Add(body);

        var result = engine.Run(SkillWith(Build.Type(body, "hello"), Build.Invoke(save)));

        Assert.True(result.Verified);
        Assert.Equal("verified", result.Status);
        Assert.All(result.Steps, s => Assert.True(s.Ok));
        Assert.Contains(result.Assertions, a => a.Ok);
    }

    // A step that failed is only fixable if a person can see what it was called with, and an empty record cannot tell
    // "no control matched" from "nothing was recorded". These are the two facts the panel reads.
    [Fact]
    public void A_step_that_found_nothing_says_so_rather_than_recording_nothing()
    {
        var (engine, resolver, _, _, _) = Rig();
        resolver.Elements.Add(Build.Button("Save", "save"));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Send", "send"))));

        var step = Assert.Single(result.Steps);
        Assert.False(step.Ok);
        Assert.Null(step.Found);
        Assert.Equal("no-control-matched", step.Resolution);
    }

    [Fact]
    public void A_step_that_worked_records_the_control_it_resolved_and_the_value_it_used()
    {
        var (engine, resolver, _, _, _) = Rig();
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(body);

        var result = engine.Run(SkillWith(Build.Type(body, "hello there")));

        var step = Assert.Single(result.Steps);
        Assert.True(step.Ok);
        Assert.Equal("resolved", step.Resolution);
        Assert.NotNull(step.Found);
        Assert.Equal("Body", step.Found!.Name);
        Assert.Equal("hello there", step.Used);
    }

    [Fact]
    public void A_step_that_never_looks_for_a_control_says_that_too()
    {
        var (engine, _, _, _, _) = Rig();
        var result = engine.Run(SkillWith(new Step { Kind = StepKind.Launch, Text = "Notepad" }));
        var step = Assert.Single(result.Steps);
        Assert.Equal("not-a-control-step", step.Resolution);
        Assert.Null(step.Found);
    }

    [Fact]
    public void A_missing_control_fails_the_run_and_stops_it()
    {
        var (engine, resolver, _, _, _) = Rig();
        var save = Build.Button("Save", "save");
        resolver.Elements.Add(save);

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Send", "send")), Build.Invoke(save)));

        Assert.False(result.Verified);
        Assert.Equal("failed", result.Status);
        Assert.Equal(0, result.FailedStep);
        Assert.Single(result.Steps);
        Assert.Contains("could not find", result.Reason);
        Assert.Empty(resolver.Invoked);
    }

    [Fact]
    public void An_ambiguous_control_fails_rather_than_clicking_one_of_them()
    {
        var (engine, resolver, _, _, _) = Rig();
        resolver.Elements.Add(Build.Button("OK", "a"));
        resolver.Elements.Add(Build.Button("OK", "b"));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("OK"))));

        Assert.False(result.Verified);
        Assert.Contains("ambiguous", result.Reason);
        Assert.Empty(resolver.Invoked);
    }

    [Fact]
    public void A_failed_assertion_fails_the_run_even_when_every_step_ran()
    {
        var (engine, resolver, _, desktop, _) = Rig();
        var save = Build.Button("Save", "save");
        resolver.Elements.Add(save);
        var skill = SkillWith(Build.Invoke(save));
        skill.Assertions.Add(new Assertion { Kind = AssertionKind.FileExists, Value = @"C:\out\notes.txt" });

        var result = engine.Run(skill);

        Assert.False(result.Verified);
        Assert.All(result.Steps, s => Assert.True(s.Ok));
        Assert.Contains("does not exist", result.Reason);
    }

    [Fact]
    public void A_file_assertion_passes_when_the_file_is_there()
    {
        var (engine, resolver, _, desktop, _) = Rig();
        resolver.Elements.Add(Build.Button("Save", "save"));
        desktop.Files.Add(@"C:\out\notes.txt");
        var skill = SkillWith(Build.Invoke(Build.Button("Save", "save")));
        skill.Assertions.Add(new Assertion { Kind = AssertionKind.FileExists, Value = @"C:\out\notes.txt" });

        Assert.True(engine.Run(skill).Verified);
    }

    [Fact]
    public void A_parameter_with_no_value_fails_before_anything_is_typed()
    {
        var (engine, resolver, input, _, _) = Rig();
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(body);

        var result = engine.Run(SkillWith(Build.Type(body, "{{path}}")), new Dictionary<string, string>());

        Assert.False(result.Verified);
        Assert.Contains("no value given for parameter", result.Reason);
        Assert.Empty(input.Typed);
    }

    [Fact]
    public void A_parameter_value_reaches_the_desktop()
    {
        var (engine, resolver, input, _, _) = Rig();
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(body);
        resolver.SetValueWorks = false; // force the keystroke path, so the test sees the text

        var result = engine.Run(
            SkillWith(Build.Type(body, "{{path}}")),
            new Dictionary<string, string> { ["path"] = @"D:\other.txt" });

        Assert.True(result.Verified);
        Assert.Equal(@"D:\other.txt", Assert.Single(input.Typed));
    }

    [Fact]
    public void A_control_that_only_has_coordinates_is_not_clicked_unless_asked()
    {
        var (engine, resolver, input, _, _) = Rig();
        var anonymous = new ElementTarget
        {
            ControlType = "Pane",
            LastBounds = new Bounds { X = 10, Y = 10, Width = 40, Height = 20 },
        };
        resolver.Elements.Add(anonymous);
        var skill = SkillWith(new Step { Kind = StepKind.Click, Target = anonymous });

        var refused = engine.Run(skill);
        Assert.False(refused.Verified);
        Assert.Empty(input.Clicks);

        var allowed = engine.Run(skill, new Dictionary<string, string>(), new RunOptions { AllowCoordinateFallback = true });
        Assert.True(allowed.Verified);
        Assert.Equal((30, 20), Assert.Single(input.Clicks));
    }

    [Fact]
    public void Waiting_for_a_window_that_never_appears_times_out_and_says_so()
    {
        var (engine, resolver, _, _, clock) = Rig();
        resolver.Windows.Clear();
        var skill = SkillWith(new Step
        {
            Kind = StepKind.Wait,
            TimeoutMs = 1000,
            // Notepad is running in this rig, so this is a window that has not appeared yet rather than a program
            // that is not there - which is a different sentence now.
            Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Notepad" },
        });

        var result = engine.Run(skill);

        Assert.False(result.Verified);
        Assert.Contains("was not on screen at any of the looks within 1000 ms", result.Reason);
        Assert.InRange(clock.Now, 1000, 1100);
    }

    [Fact]
    public void The_engine_does_not_sleep_when_everything_is_already_there()
    {
        var (engine, resolver, _, _, clock) = Rig();
        var save = Build.Button("Save", "save");
        resolver.Elements.Add(save);

        var result = engine.Run(SkillWith(Build.Invoke(save)));

        Assert.True(result.Verified);
        Assert.Equal(0, clock.Now);
    }

    [Fact]
    public void Every_step_reports_its_own_timing()
    {
        var (engine, resolver, _, _, _) = Rig();
        var save = Build.Button("Save", "save");
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(save);
        resolver.Elements.Add(body);

        var result = engine.Run(SkillWith(Build.Type(body, "x"), Build.Invoke(save)));

        Assert.Equal(2, result.Steps.Count);
        Assert.All(result.Steps, s => Assert.True(s.ElapsedMs >= 0));
        Assert.True(result.TotalMs >= result.Steps.Sum(s => s.ElapsedMs));
    }

    [Fact]
    public void Every_step_is_reported_while_the_run_is_going_not_only_at_the_end()
    {
        var (engine, resolver, _, _, _) = Rig();
        var save = Build.Button("Save", "save");
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(save);
        resolver.Elements.Add(body);

        var seen = new List<(int Index, bool Ok, long Ms, string Step)>();
        var result = engine.Run(SkillWith(Build.Type(body, "hello"), Build.Invoke(save)), null, new RunOptions
        {
            OnStep = outcome => seen.Add((outcome.Index, outcome.Ok, outcome.ElapsedMs, outcome.Step)),
        });

        Assert.True(result.Verified);
        Assert.Equal(2, seen.Count);
        Assert.Equal(new[] { 0, 1 }, seen.Select(x => x.Index));
        Assert.All(seen, x => Assert.True(x.Ok));
        Assert.All(seen, x => Assert.False(string.IsNullOrWhiteSpace(x.Step)));
    }

    [Fact]
    public void A_step_that_fails_is_reported_too_before_the_run_stops()
    {
        var (engine, resolver, _, _, _) = Rig();
        var save = Build.Button("Save", "save");
        resolver.Elements.Add(save);

        var seen = new List<int>();
        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Missing", "gone")), Build.Invoke(save)), null,
            new RunOptions { OnStep = outcome => seen.Add(outcome.Index) });

        Assert.False(result.Verified);
        Assert.Equal(new[] { 0 }, seen);
    }

    [Fact]
    public void A_run_that_is_stopped_pauses_rather_than_failing()
    {
        var skill = new Skill { Name = "two steps", Steps =
        {
            new Step { Index = 0, Kind = StepKind.Launch, Text = "nothing.exe" },
            new Step { Index = 1, Kind = StepKind.Launch, Text = "nothing.exe" },
        } };

        var engine = new ReplayEngine(new FakeResolver(), new FakeInput(), new FakeDesktop());
        var result = engine.Run(skill, null, new RunOptions { ShouldStop = () => true });

        Assert.False(result.Verified);
        Assert.True(result.Paused);
        Assert.Equal("paused", result.Status);
        Assert.Contains("you stopped it before step 1", result.Reason);
        Assert.Empty(result.Steps);
    }

    [Fact]
    public void A_skill_with_no_steps_fails_instead_of_verifying_in_a_millisecond()
    {
        var skill = new Skill { Id = "empty-1", Name = "an empty skill" };
        var engine = new ReplayEngine(new FakeResolver(), new FakeInput(), new FakeDesktop());

        var result = engine.Run(skill);

        Assert.False(result.Verified);
        Assert.Equal("failed", result.Status);
        Assert.Contains("no steps", result.Reason);
        Assert.Empty(result.Steps);
    }

    [Fact]
    public void A_skill_that_launches_something_already_open_does_not_open_a_second_one()
    {
        // Two identical windows is how a step ends up ambiguous, and a person pressing Run twice wants one Notepad.
        var desktop = new FakeDesktop { Processes = { "notepad" } };
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop);
        var skill = new Skill
        {
            Id = "note-1",
            Name = "note",
            Steps =
            {
                new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe", WindowTitle = "notepad" },
            },
            Assertions = { new Assertion { Kind = AssertionKind.ProcessRunning, Value = "notepad" } },
        };

        var result = engine.Run(skill);

        Assert.True(result.Verified);
        var step = Assert.Single(result.Steps);
        Assert.Contains("already running", step.Detail);
        Assert.Equal(0, desktop.Launched.Count);
    }

    [Fact]
    public void A_skill_that_launches_something_not_open_starts_it()
    {
        var desktop = new FakeDesktop();
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop);
        var skill = new Skill
        {
            Id = "note-2",
            Name = "note",
            Steps =
            {
                new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe", WindowTitle = "notepad" },
            },
            Assertions = { new Assertion { Kind = AssertionKind.ProcessRunning, Value = "notepad" } },
        };

        var result = engine.Run(skill);

        Assert.True(result.Verified);
        Assert.Single(desktop.Launched);
    }
}
