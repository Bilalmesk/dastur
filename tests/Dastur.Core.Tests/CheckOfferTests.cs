using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A check is offered only if it can be answered against the screen the run left behind, and the answer decides how
/// strong the offer is: one that would have failed is a reason in front of the person, one that would have passed is the
/// weakest thing to ask about, and one that cannot be answered is not offered at all.
/// </summary>
public class CheckOfferTests
{
    private static (FakeResolver Resolver, FakeDesktop Desktop) Rig()
    {
        var resolver = new FakeResolver();
        var desktop = new FakeDesktop();
        resolver.Windows.Add("Note");
        return (resolver, desktop);
    }

    [Fact]
    public void A_typed_word_is_offered_as_a_check_on_the_control_it_was_typed_into()
    {
        var (resolver, desktop) = Rig();
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(body);
        resolver.Texts[body.Name ?? "Body"] = "hello";
        var skill = new Skill { Name = "note", Steps = { Build.Type(body, "hello") } };

        var offers = CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop);

        var offer = Assert.Single(offers);
        Assert.Equal(AssertionKind.TextPresent, offer.Assertion.Kind);
        Assert.False(offer.WouldFail);
    }

    [Fact]
    public void A_check_that_would_have_failed_comes_first_because_it_is_the_reason_in_front_of_the_person()
    {
        var (resolver, desktop) = Rig();
        var body = Build.Edit("Body", "body");
        var other = Build.Edit("Other", "other");
        resolver.Elements.Add(body);
        resolver.Elements.Add(other);
        // The first field does not hold what was typed into it and the second one does: one check would have failed, the
        // other would have passed, and the failing one is the one worth asking about.
        resolver.Texts[body.Name ?? "Body"] = "";
        resolver.Texts[other.Name ?? "Other"] = "there";
        var skill = new Skill { Name = "note", Steps = { Build.Type(body, "hello"), Build.Type(other, "there") } };

        var offers = CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop);

        Assert.Equal(2, offers.Count);
        Assert.True(offers[0].WouldFail);
        Assert.Equal("hello", offers[0].Assertion.Value);
        Assert.False(offers[1].WouldFail);
        Assert.Equal("there", offers[1].Assertion.Value);
    }

    [Fact]
    public void A_check_the_skill_already_holds_is_not_offered_again()
    {
        var (resolver, desktop) = Rig();
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(body);
        resolver.Texts[body.Name ?? "Body"] = "hello";
        var skill = new Skill
        {
            Name = "note",
            Steps = { Build.Type(body, "hello") },
            Assertions = { new Assertion { Kind = AssertionKind.TextPresent, Value = "hello", Target = body } },
        };

        Assert.Empty(CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop));
    }

    [Fact]
    public void A_launched_program_is_offered_as_a_check_that_it_is_running()
    {
        var (resolver, desktop) = Rig();
        var skill = new Skill { Name = "note", Steps = { new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe" } } };

        var offers = CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop);

        var offer = Assert.Single(offers);
        Assert.Equal(AssertionKind.ProcessRunning, offer.Assertion.Kind);
        Assert.True(offer.WouldFail);   // the fake has no such program running
    }

    [Fact]
    public void A_declined_check_stays_away_until_a_run_shows_it_would_have_failed()
    {
        var (resolver, desktop) = Rig();
        var body = Build.Edit("Body", "body");
        resolver.Elements.Add(body);
        resolver.Texts[body.Name ?? "Body"] = "hello";
        var skill = new Skill { Name = "note", Steps = { Build.Type(body, "hello") } };
        var candidates = CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop);
        var declined = Assert.Single(candidates).Assertion.Describe();

        // Declined while the check holds: it is not offered again.
        skill.DeclinedChecks.Add(new DeclinedCheck { Describes = declined, DeclinedAt = DateTimeOffset.UnixEpoch });
        Assert.Empty(CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop));

        // The same declined check, on a screen where it would have failed: the offer comes back, because the person now
        // has a reason in front of them rather than a question about the future.
        resolver.Texts[body.Name ?? "Body"] = "";
        var back = Assert.Single(CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop));
        Assert.True(back.WouldFail);
    }

    [Fact]
    public void A_press_suggests_no_check_because_pressing_something_does_not_make_it_disappear()
    {
        var (resolver, desktop) = Rig();
        var save = Build.Button("Save", "save");
        resolver.Elements.Add(save);
        var skill = new Skill { Name = "note", Steps = { Build.Invoke(save) } };

        Assert.Empty(CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop));
        Assert.Empty(CheckOffers.Candidates(skill));
    }
}
