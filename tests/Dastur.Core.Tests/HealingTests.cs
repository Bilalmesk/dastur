using Dastur.Core.Healing;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;
using Xunit;

namespace Dastur.Core.Tests;

public class HealingTests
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

    private static (ReplayEngine Engine, FakeResolver Resolver, FakeInput Input, FakeHealer Healer, FakeScreen Screen) Rig()
    {
        var resolver = new FakeResolver();
        var input = new FakeInput();
        var desktop = new FakeDesktop();
        desktop.Files.Add(SavedFile);
        var clock = new FakeClock();
        var healer = new FakeHealer();
        var screen = new FakeScreen();
        resolver.Windows.Add("Notepad");
        return (new ReplayEngine(resolver, input, desktop, clock, healer, screen), resolver, input, healer, screen);
    }

    /// <summary>
    /// A model asked which control saves the note once chose Windows' own "Show Hidden Icons" in explorer, at 0.90,
    /// and the run clicked it. The application the rest of the skill works in is what makes that impossible: the
    /// control is not offered to the model, and if it is proposed anyway the person is asked instead.
    /// </summary>
    [Fact]
    public void A_control_in_another_application_is_never_applied_without_the_person()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Edit("Body", "body"));
        resolver.Elements.Add(Build.Button("Show Hidden Icons", "SystemTrayIcon", process: "explorer"));
        healer.Answers.Enqueue(FakeHealer.Propose(Build.Button("Show Hidden Icons", "SystemTrayIcon", process: "explorer")));

        // The step's own target carries no process, which is how a skill recorded against a window whose process could
        // not be read looks. The rest of the skill still says which application it works in.
        var lost = new ElementTarget { ControlType = "Button", Name = "Save everything", AutomationId = "no-such-button" };
        var skill = SkillWith(Build.Type(Build.Edit("Body", "body"), "hello"), Build.Invoke(lost));

        var result = engine.Run(skill);

        var asked = Assert.Single(healer.Requests);
        Assert.All(asked.Candidates, c => Assert.Equal("app", c.Target.Process));
        var record = Assert.Single(result.Healing);
        Assert.Equal("AskThePerson", record.Decision);
        Assert.False(record.Applied);
        Assert.Contains("a different application", record.Reason);
        Assert.Equal("paused", result.Status);
        Assert.Equal("no-such-button", skill.Steps[1].Target!.AutomationId);
    }

    /// <summary>
    /// The one wrong proposal this project has ever had was also the most confident one: a vision model, asked for
    /// "Save everything", chose Windows' own "Show Hidden Icons" at 0.90. The number a model gives itself is not
    /// evidence, so a proposal now has to share a word with what the step was looking for before it is applied.
    /// </summary>
    [Fact]
    public void The_most_confident_wrong_proposal_this_project_has_had_is_asked_not_applied()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Button("Show Hidden Icons", "SystemTrayIcon"));
        healer.Answers.Enqueue(FakeHealer.Propose(Build.Button("Show Hidden Icons", "SystemTrayIcon"), confidence: 0.90));

        var lost = new ElementTarget { ControlType = "Button", Name = "Save everything", AutomationId = "no-such-button" };
        var skill = SkillWith(Build.Invoke(lost));
        var result = engine.Run(skill);

        var record = Assert.Single(result.Healing);
        Assert.Equal("AskThePerson", record.Decision);
        Assert.False(record.Applied);
        Assert.Contains("Show Hidden Icons", record.Reason);
        Assert.Contains("Save everything", record.Reason);
        Assert.Equal("paused", result.Status);
        Assert.Equal("no-such-button", skill.Steps[0].Target!.AutomationId);
    }

    [Fact]
    public void A_proposal_that_shares_a_word_with_the_step_is_applied_at_the_lowest_confidence_the_policy_takes()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Button("Save note", "save"));
        healer.Answers.Enqueue(FakeHealer.Propose(Build.Button("Save note", "save"),
            confidence: HealPolicy.MinimumConfidence));

        var skill = SkillWith(Build.Invoke(Build.Button("Save everything", "no-such-button")));
        var result = engine.Run(skill);

        var record = Assert.Single(result.Healing);
        Assert.Equal("Act", record.Decision);
        Assert.True(record.Applied);
        Assert.Equal("verified-healed", result.Status);
    }

    [Fact]
    public void A_proposal_at_the_floor_that_shares_nothing_with_the_step_is_asked()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Button("Continue", "next"));
        healer.Answers.Enqueue(FakeHealer.Propose(Build.Button("Continue", "next"), confidence: 0.60));

        var skill = SkillWith(Build.Invoke(Build.Button("Save everything", "no-such-button")));
        var result = engine.Run(skill);

        var record = Assert.Single(result.Healing);
        Assert.Equal("AskThePerson", record.Decision);
        Assert.False(record.Applied);
        Assert.Equal("paused", result.Status);
    }

    [Fact]
    public void Corroboration_is_a_shared_word_or_the_same_name()
    {
        Assert.True(HealPolicy.Corroborated(
            new ElementTarget { Name = "Save everything" },
            new ElementTarget { Name = "Save note" }));
        Assert.True(HealPolicy.Corroborated(
            new ElementTarget { Name = "OK" },
            new ElementTarget { Name = "OK" }));
        Assert.False(HealPolicy.Corroborated(
            new ElementTarget { Name = "Go", AutomationId = "go" },
            new ElementTarget { Name = "Cancel", AutomationId = "go2" }));
        Assert.False(HealPolicy.Corroborated(
            new ElementTarget { Name = "Save everything", AutomationId = "no-such-button" },
            new ElementTarget { Name = "Show Hidden Icons", AutomationId = "SystemTrayIcon" }));
    }

    /// <summary>
    /// A step recorded in English, a window that is now Arabic: nothing about "حفظ" matches "Save everything", and the
    /// app is used in Arabic, so corroboration cannot be words alone. A control standing where the recorded one stood
    /// is the same control, and that holds in any language.
    /// </summary>
    [Fact]
    public void A_control_in_another_language_is_corroborated_by_where_it_stands()
    {
        var was = new ElementTarget { Name = "Save everything", AutomationId = "no-such-button", LastBounds = new Bounds { X = 100, Y = 200, Width = 140, Height = 32 } };
        // Its id is its own too, so the words corroborate nothing: only where it stands can.
        var arabicHere = new ElementTarget { Name = "حفظ", AutomationId = "hifz-1", LastBounds = new Bounds { X = 108, Y = 204, Width = 140, Height = 32 } };
        // A control that shares nothing and stands nowhere near: "إلغاء" (cancel) with an id of its own, far away.
        var arabicElsewhere = new ElementTarget { Name = "إلغاء", AutomationId = "cancel", LastBounds = new Bounds { X = 500, Y = 400, Width = 140, Height = 32 } };
        var alone = new List<FoundElement> { new(arabicHere, arabicHere) };

        Assert.True(HealPolicy.Corroborated(was, arabicHere, alone));
        Assert.False(HealPolicy.Corroborated(was, arabicElsewhere, alone));
        // Without the list of what is on screen there is nothing to be unique against, so position proves nothing.
        Assert.False(HealPolicy.Corroborated(was, arabicHere));
    }

    /// <summary>
    /// Save sits next to Delete, and the neighbour of the right control is often the destructive one. Two controls of
    /// the same kind inside the radius is a coin toss, and a coin toss has to ask the person rather than pick the
    /// nearer of the two.
    /// </summary>
    [Fact]
    public void Two_controls_inside_the_radius_ask_the_person_instead_of_picking_the_nearer()
    {
        var (engine, resolver, _, healer, _) = Rig();
        var was = new Bounds { X = 100, Y = 200, Width = 140, Height = 32 };
        var right = Build.Button("Save everything", "save");
        right.LastBounds = new Bounds { X = 108, Y = 204, Width = 140, Height = 32 };
        var neighbour = Build.Button("Delete", "delete");
        neighbour.LastBounds = new Bounds { X = 138, Y = 204, Width = 140, Height = 32 };   // 30 px away
        resolver.Elements.Add(right);
        resolver.Elements.Add(neighbour);

        // The model picks the neighbour, and it is nearer to where the recorded control stood than the real one is not
        // the point: with two of them inside the radius there is no corroboration at all.
        healer.Answers.Enqueue(FakeHealer.Propose(neighbour, confidence: 0.95));

        var lost = Build.Button("Save everything", "no-such-button");
        lost.LastBounds = was;
        var skill = SkillWith(Build.Invoke(lost));
        var result = engine.Run(skill);

        var record = Assert.Single(result.Healing);
        Assert.Equal("AskThePerson", record.Decision);
        Assert.False(record.Applied);
        Assert.Equal("paused", result.Status);
        Assert.Equal("no-such-button", skill.Steps[0].Target!.AutomationId);
    }

    [Fact]
    public void One_control_inside_the_radius_corroborates_the_proposal()
    {
        var (engine, resolver, _, healer, _) = Rig();
        var wanted = Build.Button("Save everything", "no-such-button");
        wanted.LastBounds = new Bounds { X = 100, Y = 200, Width = 140, Height = 32 };
        var renamed = Build.Button("Commit the file", "commit");
        renamed.LastBounds = new Bounds { X = 108, Y = 204, Width = 140, Height = 32 };
        resolver.Elements.Add(renamed);
        healer.Answers.Enqueue(FakeHealer.Propose(renamed, confidence: 0.70));

        var result = engine.Run(SkillWith(Build.Invoke(wanted)));

        var record = Assert.Single(result.Healing);
        Assert.Equal("Act", record.Decision);
        Assert.True(record.Applied);
        Assert.Equal("verified-healed", result.Status);
    }

    [Fact]
    public void A_run_that_needed_no_help_says_it_asked_a_model_nothing()
    {
        // "The replay made no model calls" is the claim the whole promise rests on, and a claim stated as an absence is
        // what it turns out to be when someone checks it. The number is on the record so it can be read as a zero.
        var (engine, resolver, _, _, _) = Rig();
        resolver.Elements.Add(Build.Button("Save", "save"));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Save", "save"))));

        Assert.Equal("verified", result.Status);
        Assert.Equal(0, result.ModelCalls);
    }

    [Fact]
    public void A_run_that_had_to_heal_says_it_asked_a_model_once()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Button("Save", "save-v2"));
        healer.Answers.Enqueue(FakeHealer.Propose(Build.Button("Save", "save-v2")));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Save", "save"))));

        Assert.Equal("verified-healed", result.Status);
        Assert.Equal(1, result.ModelCalls);
    }

    [Fact]
    public void A_healed_run_is_verified_but_says_it_was_healed()
    {
        var (engine, resolver, _, healer, _) = Rig();
        var moved = Build.Button("Save", "save-v2");
        resolver.Elements.Add(moved);
        healer.Answers.Enqueue(FakeHealer.Propose(moved));

        var skill = SkillWith(Build.Invoke(Build.Button("Save", "save")));
        var result = engine.Run(skill);

        Assert.True(result.Verified);
        Assert.True(result.Healed);
        Assert.Equal("verified-healed", result.Status);
        Assert.Equal("save-v2", skill.Steps[0].Target!.AutomationId);
        var record = Assert.Single(result.Healing);
        Assert.True(record.Applied);
        Assert.Contains("Save", record.Wanted);
        Assert.Contains("save-v2", record.Proposed);
    }

    [Fact]
    public void The_rewrite_is_kept_on_the_step_so_it_can_be_reverted()
    {
        var (engine, resolver, _, healer, _) = Rig();
        var moved = Build.Button("Save", "save-v2");
        resolver.Elements.Add(moved);
        healer.Answers.Enqueue(FakeHealer.Propose(moved));
        var step = Build.Invoke(Build.Button("Save", "save"));
        var skill = SkillWith(step);

        engine.Run(skill);

        var entry = Assert.Single(step.Healed!);
        Assert.Equal("save", entry.Before!.AutomationId);
        Assert.Equal("save-v2", entry.After!.AutomationId);
        Assert.Equal("fake-model", entry.Model);
    }

    [Fact]
    public void A_rewrite_into_a_different_kind_of_control_stops_and_asks()
    {
        var (engine, resolver, input, healer, _) = Rig();
        var wrong = Build.Edit("Save", "save");
        resolver.Elements.Add(wrong);
        healer.Answers.Enqueue(FakeHealer.Propose(wrong));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Save", "save"))));

        Assert.False(result.Verified);
        Assert.True(result.Paused);
        Assert.Equal("paused", result.Status);
        Assert.Contains("different kind of control", result.Reason);
        Assert.Empty(input.Keys);
        var record = Assert.Single(result.Healing);
        Assert.Equal("AskThePerson", record.Decision);
        Assert.False(record.Applied);
    }

    [Fact]
    public void A_destructive_step_is_never_rewritten_without_the_person()
    {
        var (engine, resolver, _, healer, _) = Rig();
        var moved = Build.Button("Delete", "delete-v2");
        resolver.Elements.Add(moved);
        healer.Answers.Enqueue(FakeHealer.Propose(moved));
        var step = Build.Invoke(Build.Button("Delete", "delete"));
        step.Destructive = true;

        var result = engine.Run(SkillWith(step));

        Assert.True(result.Paused);
        Assert.Contains("destructive", result.Reason);
        Assert.Equal("delete", step.Target!.AutomationId);
    }

    [Fact]
    public void A_low_confidence_proposal_is_refused_and_the_run_fails()
    {
        var (engine, resolver, _, healer, _) = Rig();
        var maybe = Build.Button("Save", "maybe-save");
        resolver.Elements.Add(maybe);
        healer.Answers.Enqueue(FakeHealer.Propose(maybe, confidence: 0.3));
        healer.Answers.Enqueue(FakeHealer.Propose(maybe, confidence: 0.4));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Save", "save"))));

        Assert.False(result.Verified);
        Assert.False(result.Paused);
        Assert.Equal(2, healer.Requests.Count);
        Assert.All(result.Healing, r => Assert.False(r.Applied));
    }

    [Fact]
    public void A_healer_that_throws_fails_the_run_with_the_reason_rather_than_a_crash()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Button("Save", "save"));
        healer.Throws = new InvalidOperationException("model unreachable");

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Save", "other"))));

        Assert.False(result.Verified);
        Assert.Contains("model unreachable", result.Reason);
    }

    [Fact]
    public void A_second_proposal_that_works_is_applied_after_the_first_is_unusable()
    {
        var (engine, resolver, _, healer, _) = Rig();
        var wrong = Build.Button("Save", "");          // unidentifiable, so the policy refuses it
        var right = Build.Button("Save", "save-v2");
        resolver.Elements.Add(wrong);
        resolver.Elements.Add(right);
        healer.Answers.Enqueue(FakeHealer.Propose(wrong));
        healer.Answers.Enqueue(FakeHealer.Propose(right));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Save", "save"))));

        Assert.True(result.Verified);
        Assert.True(result.Healed);
        Assert.Equal(2, result.Healing.Count);
        Assert.False(result.Healing[0].Applied);
        Assert.True(result.Healing[1].Applied);
    }

    [Fact]
    public void A_clean_run_never_asks_the_healer_and_captures_nothing_unless_asked()
    {
        var (engine, resolver, _, healer, screen) = Rig();
        resolver.Elements.Add(Build.Button("Save", "save"));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("Save", "save"))));

        Assert.Equal("verified", result.Status);
        Assert.False(result.Healed);
        Assert.Empty(healer.Requests);
        Assert.Equal(0, screen.Captures);
    }

    [Fact]
    public void An_ambiguous_target_is_offered_to_the_healer_and_can_be_resolved()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Button("OK", "a"));
        resolver.Elements.Add(Build.Button("OK", "b"));
        healer.Answers.Enqueue(FakeHealer.Propose(Build.Button("OK", "b")));

        var result = engine.Run(SkillWith(Build.Invoke(Build.Button("OK"))));

        Assert.True(result.Verified);
        Assert.True(result.Healed);
        Assert.Contains("ambiguous", result.Healing[0].Why);
    }

    [Fact]
    public void The_healer_receives_the_intent_and_the_candidates_that_are_on_screen()
    {
        var (engine, resolver, _, healer, _) = Rig();
        resolver.Elements.Add(Build.Button("Save", "save-v2"));
        resolver.Elements.Add(Build.Edit("Body", "body"));
        healer.Answers.Enqueue(FakeHealer.Propose(Build.Button("Save", "save-v2")));

        var skill = SkillWith(Build.Invoke(Build.Button("Save", "save")));
        skill.Steps[0].Intent = "press the button that saves the note";
        engine.Run(skill);

        var request = Assert.Single(healer.Requests);
        Assert.Equal("press the button that saves the note", request.Intent);
        Assert.True(request.Candidates.Count >= 2);
        Assert.NotNull(request.ScreenshotPng);
        Assert.Contains("save", request.WhyItFailed);
    }
}
