using Dastur.Core.Model;
using Dastur.Core.Policy;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The decision table, in order, with the confidence and the sentence each rule produces. These tests are the
/// contract: geometry beats description, description beats asking, asking happens only when nothing is known, and
/// what was learned from an answer is used the next time instead of asking again.
/// </summary>
public class PolicyTests
{
    private static ElementTarget ButtonAt(int x, int y, string name = "Save", string id = "save") => new()
    {
        Process = "app",
        ControlType = "Button",
        Name = name,
        AutomationId = id,
        LastBounds = new Bounds { X = x, Y = y, Width = 100, Height = 30 },
    };

    private static Skill SkillWith(ElementTarget target, ScreenInfo recorded, bool destructive = false) => new()
    {
        Name = "save a note",
        RecordedOn = new RecordedOn { ScreenWidth = recorded.Width, ScreenHeight = recorded.Height, DpiScale = recorded.DpiScale },
        Steps = { new Step { Index = 0, Kind = StepKind.Invoke, Target = target, Destructive = destructive, WindowTitle = "Note" } },
        Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Note" } },
    };

    private sealed class Rig
    {
        public FakeResolver Resolver { get; } = new();
        public FakeDesktop Desktop { get; } = new();
        public FakeClock Clock { get; } = new();
        public ReplayEngine Engine => new(Resolver, new FakeInput(), Desktop, Clock);

        public Rig()
        {
            Resolver.Windows.Add("Note");
        }
    }

    private sealed class Consultant : IPolicyConsultant
    {
        private readonly string? _name;
        public int Asked { get; private set; }

        public Consultant(string? name) => _name = name;

        public string Name => "stub-consultant";

        public PolicyAnswer Ask(PolicyQuestion question)
        {
            Asked++;
            var pick = question.Candidates.FirstOrDefault(c => c.Target.Name == _name);
            return new PolicyAnswer(
                pick?.Target,
                pick is null ? 0.2 : 0.9,
                pick is null ? "nothing on this screen looks like it" : "the only button that saves",
                "stub-consultant");
        }
    }

    [Fact]
    public void A_control_where_the_skill_left_it_is_acted_on_by_geometry_and_the_run_says_so()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));

        var result = rig.Engine.Run(skill);

        Assert.True(result.Verified, result.Reason);
        var decision = Assert.Single(result.Decisions);
        Assert.Equal("geometry", decision.Rule);
        Assert.True(decision.Confidence >= 0.95, $"confidence was {decision.Confidence}");
        Assert.Contains("1146,88", decision.Reason);
        Assert.Contains("1920x1080", decision.Reason);
        // And the same explanation as fields, so a window that is not in English can say it in its own language.
        Assert.Equal("where-recorded", decision.Why?.Kind);
        Assert.Equal("Save", decision.Why?.Control);
        Assert.Equal("1146,88", decision.Why?.Where);
        Assert.Equal("1920x1080", decision.Why?.Screen);
    }

    [Fact]
    public void On_another_screen_the_control_is_found_by_what_it_is_and_the_confidence_drops()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(400, 200));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1280, 720, 1.0));

        var result = rig.Engine.Run(skill);

        Assert.True(result.Verified, result.Reason);
        var decision = Assert.Single(result.Decisions);
        Assert.Equal("description", decision.Rule);
        Assert.True(decision.Confidence < 0.99 && decision.Confidence >= 0.9, $"confidence was {decision.Confidence}");
        Assert.Contains("automation id", decision.Reason);
        Assert.Equal("by-id", decision.Why?.Kind);
        Assert.Equal("Save", decision.Why?.Control);
        // The screen it was found on, which is this machine's, not the one the skill was recorded on.
        Assert.Equal("1920x1080", decision.Why?.Screen);
    }

    [Fact]
    public void A_window_that_moved_still_lands_on_geometry_because_the_control_did_not_move_inside_it()
    {
        var rig = new Rig();
        // Recorded with its window at 1100,0: the button sat 46,88 inside it.
        var recorded = ButtonAt(1146, 88);
        recorded.AnchorX = 46;
        recorded.AnchorY = 88;

        // Now the window is at 300,100 and the button is 46,88 inside it, which is 346,188 on screen.
        rig.Resolver.WindowBounds = new Bounds { X = 300, Y = 100, Width = 560, Height = 320 };
        rig.Resolver.Elements.Add(ButtonAt(346, 188));

        var result = rig.Engine.Run(SkillWith(recorded, new ScreenInfo(1920, 1080, 1.0)));

        Assert.True(result.Verified, result.Reason);
        var decision = Assert.Single(result.Decisions);
        Assert.Equal("geometry", decision.Rule);
        Assert.True(decision.Confidence >= 0.95, $"confidence was {decision.Confidence}");
        Assert.Contains("the window moved", decision.Reason);
        Assert.Equal("window-moved", decision.Why?.Kind);
        Assert.Equal("46,88", decision.Why?.Where);
    }

    [Fact]
    public void The_right_window_without_the_control_is_a_low_confidence_decision_not_a_match()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88, "Cancel", "cancel"));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));

        var result = rig.Engine.Run(skill);

        Assert.False(result.Verified);
        var decision = Assert.Single(result.Decisions);
        Assert.Equal("window", decision.Rule);
        Assert.True(decision.Confidence <= 0.6);
        Assert.Contains("on screen", decision.Reason);
    }

    [Fact]
    public void The_window_rule_brings_the_window_forward_and_then_acts_when_the_control_appears()
    {
        var rig = new Rig();
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));
        rig.Resolver.Elements.Add(ButtonAt(1146, 88));
        var clock = rig.Clock;
        var resolver = rig.Resolver;
        var engine = new ReplayEngine(new LateResolver(resolver), new FakeInput(), rig.Desktop, clock);

        var result = engine.Run(skill);

        Assert.True(result.Verified, result.Reason);
        Assert.Contains("Note", resolver.FocusedWindows);
        Assert.Contains("appeared", Assert.Single(result.Decisions).Reason);
    }

    /// <summary>A resolver where the control only shows up once the window has been brought forward.</summary>
    private sealed class LateResolver : IElementResolver
    {
        private readonly FakeResolver _inner;
        public LateResolver(FakeResolver inner) => _inner = inner;

        public bool WindowPresent(string titleOrProcess) => _inner.WindowPresent(titleOrProcess);
        public IReadOnlyList<string> WindowTitles() => _inner.WindowTitles();
        public Bounds? WindowBoundsOf(FoundElement element) => _inner.WindowBoundsOf(element);
        public bool FocusWindow(string titleOrProcess) => _inner.FocusWindow(titleOrProcess);

        public IReadOnlyList<FoundElement> Find(ElementTarget want) =>
            _inner.FocusedWindows.Count == 0 ? new List<FoundElement>() : _inner.Find(want);

        public bool Invoke(FoundElement element, out string detail) => _inner.Invoke(element, out detail);
        public bool SetValue(FoundElement element, string text, out string detail) => _inner.SetValue(element, text, out detail);
        public bool Focus(FoundElement element, out string detail) => _inner.Focus(element, out detail);
        public bool IsPresent(ElementTarget target) => _inner.IsPresent(target);
        public string? ValueOf(FoundElement element) => _inner.ValueOf(element);
        public string? TextOf(FoundElement element) => _inner.TextOf(element);
    }

    [Fact]
    public void With_nothing_known_and_no_model_the_run_stops_at_that_step_and_says_which()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88, "Cancel", "cancel"));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));
        skill.Steps[0].WindowTitle = null;

        var result = rig.Engine.Run(skill);

        Assert.False(result.Verified);
        Assert.Equal(0, result.FailedStep);
        var decision = Assert.Single(result.Decisions);
        Assert.Equal("model", decision.Rule);
        Assert.Contains("No model is configured", decision.Reason);
        Assert.Contains("save", decision.Reason);
    }

    [Fact]
    public void A_model_is_asked_only_when_nothing_is_known_and_what_it_says_is_written_into_the_skill()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88, "Save everything", "no-such-button"));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));
        skill.Steps[0].WindowTitle = null;

        var consultant = new Consultant("Save everything");
        var result = rig.Engine.Run(skill, null, new RunOptions { Consultant = consultant });

        Assert.True(result.Verified, result.Reason);
        Assert.Equal(1, consultant.Asked);

        var decision = Assert.Single(result.Decisions);
        Assert.Equal("model", decision.Rule);
        Assert.True(decision.Learned, "an accepted answer has to be marked as learned");
        Assert.Contains("stub-consultant", decision.Reason);

        var learned = Assert.Single(result.Learned);
        Assert.Equal(0, learned.StepIndex);
        Assert.Equal("stub-consultant", learned.Consultant);
        Assert.False(string.IsNullOrWhiteSpace(learned.ShapeKey));
        Assert.Single(skill.Learned!);
    }

    [Fact]
    public void The_second_run_uses_what_was_learned_and_asks_nothing()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88, "Save everything", "no-such-button"));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));
        skill.Steps[0].WindowTitle = null;

        var first = rig.Engine.Run(skill, null, new RunOptions { Consultant = new Consultant("Save everything") });
        Assert.True(first.Verified, first.Reason);

        var second = rig.Engine.Run(skill, null, new RunOptions());
        Assert.True(second.Verified, second.Reason);

        var decision = Assert.Single(second.Decisions);
        Assert.Equal("shape", decision.Rule);
        Assert.False(decision.Learned);
        Assert.Contains("worked out before", decision.Reason);
        // The model's own words are carried, not translated: the window quotes them inside its own sentence.
        Assert.Equal("learned-before", decision.Why?.Kind);
        Assert.Equal("the only button that saves", decision.Why?.LearnedWhy);
        Assert.Equal("stub-consultant", decision.Why?.Consultant);
        Assert.False(string.IsNullOrEmpty(decision.Why?.LearnedOn));
    }

    [Fact]
    public void A_model_may_not_rewrite_a_destructive_step_even_when_it_is_sure()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88, "Save everything", "no-such-button"));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0), destructive: true);
        skill.Steps[0].WindowTitle = null;

        var consultant = new Consultant("Save everything");
        var result = rig.Engine.Run(skill, null, new RunOptions { Consultant = consultant });

        Assert.False(result.Verified);
        Assert.Contains("destructive", result.Reason);
        Assert.Empty(result.Learned);
    }

    [Fact]
    public void A_model_that_names_something_that_is_not_on_screen_is_refused()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88, "Save everything", "no-such-button"));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));
        skill.Steps[0].WindowTitle = null;

        var result = rig.Engine.Run(skill, null, new RunOptions { Consultant = new Consultant("a control that is not there") });

        Assert.False(result.Verified);
        Assert.Contains("not usable", result.Reason);
        Assert.Empty(result.Learned);
    }

    [Fact]
    public void Every_step_gets_a_decision_with_a_reason_in_plain_words()
    {
        var rig = new Rig();
        rig.Resolver.Elements.Add(ButtonAt(1146, 88));
        var skill = SkillWith(ButtonAt(1146, 88), new ScreenInfo(1920, 1080, 1.0));
        skill.Steps.Insert(0, new Step { Index = 0, Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.Delay, Value = "10" } });
        skill.Steps[1].Index = 1;

        var result = rig.Engine.Run(skill);

        Assert.True(result.Verified, result.Reason);
        var decision = Assert.Single(result.Decisions);
        Assert.Equal(1, decision.StepIndex);
        Assert.False(string.IsNullOrWhiteSpace(decision.Reason));
    }
}
