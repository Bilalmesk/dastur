using Dastur.Core.Model;
using Dastur.Core.Targeting;
using Xunit;

namespace Dastur.Core.Tests;

public class MatcherTests
{
    private static FoundElement Found(ElementTarget t) => new(t, t);

    [Fact]
    public void An_automation_id_beats_a_matching_name()
    {
        var want = new ElementTarget { ControlType = "Button", Name = "Save", AutomationId = "save-btn" };
        var candidates = new[]
        {
            Found(new ElementTarget { ControlType = "Button", Name = "Save", AutomationId = "other" }),
            Found(new ElementTarget { ControlType = "Button", Name = "Save as", AutomationId = "save-btn" }),
        };

        var match = ElementMatcher.Choose(want, candidates);

        Assert.Equal(MatchStatus.Unique, match.Status);
        Assert.Equal("save-btn", match.Element!.Target.AutomationId);
    }

    [Fact]
    public void Two_identical_controls_are_ambiguous_rather_than_guessed()
    {
        var want = new ElementTarget { ControlType = "Button", Name = "OK" };
        var candidates = new[]
        {
            Found(new ElementTarget { ControlType = "Button", Name = "OK", AutomationId = "a" }),
            Found(new ElementTarget { ControlType = "Button", Name = "OK", AutomationId = "b" }),
        };

        var match = ElementMatcher.Choose(want, candidates);

        Assert.Equal(MatchStatus.Ambiguous, match.Status);
        Assert.Null(match.Element);
        Assert.Contains("2 controls match", match.Detail);
    }

    [Fact]
    public void A_different_control_type_is_rejected_outright()
    {
        var want = new ElementTarget { ControlType = "Button", Name = "Send" };
        var candidates = new[] { Found(new ElementTarget { ControlType = "Link", Name = "Send" }) };

        var match = ElementMatcher.Choose(want, candidates);

        Assert.Equal(MatchStatus.None, match.Status);
    }

    [Fact]
    public void A_control_from_another_process_is_rejected()
    {
        var want = new ElementTarget { ControlType = "Button", Name = "Save", Process = "notepad" };
        var candidates = new[] { Found(new ElementTarget { ControlType = "Button", Name = "Save", Process = "chrome" }) };

        Assert.Equal(MatchStatus.None, ElementMatcher.Choose(want, candidates).Status);
    }

    [Fact]
    public void A_control_with_nothing_to_identify_it_is_not_accepted()
    {
        var want = new ElementTarget { ControlType = "Pane" };
        var candidates = new[] { Found(new ElementTarget { ControlType = "Pane" }) };

        var match = ElementMatcher.Choose(want, candidates);

        Assert.Equal(MatchStatus.None, match.Status);
        Assert.Contains("needs", match.Detail);
    }

    [Fact]
    public void An_ancestor_breaks_a_tie_between_two_same_named_buttons()
    {
        var want = new ElementTarget
        {
            ControlType = "Button",
            Name = "Save",
            Path =
            {
                new Ancestor { ControlType = "ToolBar", Name = "Formatting" },
            },
        };
        var inToolbar = new ElementTarget { ControlType = "Button", Name = "Save" };
        inToolbar.Path.Add(new Ancestor { ControlType = "ToolBar", Name = "Formatting" });
        var inDialog = new ElementTarget { ControlType = "Button", Name = "Save" };
        inDialog.Path.Add(new Ancestor { ControlType = "Pane", Name = "Footer" });

        var match = ElementMatcher.Choose(want, new[] { Found(inDialog), Found(inToolbar) });

        Assert.Equal(MatchStatus.Unique, match.Status);
        Assert.Equal("ToolBar", match.Element!.Target.Path[0].ControlType);
    }

    [Fact]
    public void A_control_that_nearly_matched_is_named_even_though_it_is_not_a_match()
    {
        // The sentence a person reads when their control was one word off has to be able to name what was nearly there.
        // It could not: the best candidate came back with a failure but the matcher threw it away, so every near miss was
        // reported as "nothing on the screen looked like it" - and the sentence for the other case could never appear.
        var want = new ElementTarget { Process = "notepad", ControlType = "Document", Name = "Text" };
        var have = new ElementTarget { Process = "notepad", ControlType = "Document", Name = "Text Editor" };

        var match = ElementMatcher.Choose(want, new[] { Found(have) });

        Assert.Equal(MatchStatus.None, match.Status);
        Assert.NotNull(match.Best);
        Assert.Equal("Text Editor", match.Best!.Element.Target.Name);
        Assert.True(match.Best.Score > 0 && match.Best.Score < ElementMatcher.AcceptThreshold);
        // And it is still not a match: nothing may be clicked on the strength of a near miss.
        Assert.Null(match.Element);
    }
}
