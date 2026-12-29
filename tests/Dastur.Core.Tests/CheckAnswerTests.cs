using System;
using System.Collections.Generic;
using System.Linq;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The answers a person can give to the one check a recording offers. Three times on this branch an answer the app could
/// not act on became a decline, then nothing, then nothing again - so these tests walk the enum rather than naming its
/// members: a fourth answer that nobody wrote an arm for has to fail here, not in a window.
/// </summary>
public sealed class CheckAnswerTests
{
    [Fact]
    public void The_words_on_the_wire_are_the_ones_the_page_sends()
    {
        Assert.Equal(CheckAnswer.Add, CheckAnswers.Parse("add"));
        Assert.Equal(CheckAnswer.NotNow, CheckAnswers.Parse("not-now"));
        // The page sends the button's own name, so case and padding are the page's business and not the app's.
        Assert.Equal(CheckAnswer.NotNow, CheckAnswers.Parse("  Not-Now "));
    }

    [Theory]
    [InlineData("")]
    [InlineData("decline")]
    [InlineData("nonsense")]
    [InlineData(null)]
    public void An_answer_the_app_does_not_know_parses_to_nothing_rather_than_to_a_decision(string? said)
    {
        Assert.Null(CheckAnswers.Parse(said));
    }

    [Fact]
    public void Every_answer_the_enum_holds_has_an_arm_that_does_something()
    {
        var answers = Enum.GetValues<CheckAnswer>();
        Assert.True(answers.Length >= 2, "the enum has fewer than two answers, so this test would pass by having nothing to walk");

        foreach (var answer in answers)
        {
            var skill = new Skill { Name = "note" };
            // No candidate matches this description, so "add" adds nothing - the point is that the arm exists and
            // returns, rather than throwing for want of one.
            var done = CheckAnswerApplier.Apply(skill, answer, "TextPresent(\"x\" on Edit \"Body\")");
            Assert.NotNull(done);
            if (answer == CheckAnswer.NotNow)
            {
                Assert.False(done.Added);
                Assert.Single(skill.DeclinedChecks);
                Assert.Equal("TextPresent(\"x\" on Edit \"Body\")", skill.DeclinedChecks[0].Describes);
            }
            else
            {
                Assert.True(done.Added);
                Assert.Empty(skill.DeclinedChecks);
            }
        }
    }
}
