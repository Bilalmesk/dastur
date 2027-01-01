using Dastur.Core.Ask;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A model that is only shown the current screen has no way to know its own action worked. These tests hold the
/// sentence that tells it, which is computed from the two screens rather than assumed.
/// </summary>
public class ScreenDiffTests
{
    private static ElementTarget Body(string? value = null) => new()
    {
        ControlType = "Edit",
        Name = "Body",
        AutomationId = "body",
        Value = value,
    };

    private static ElementTarget Status(string name) => new()
    {
        ControlType = "Text",
        Name = name,
        AutomationId = "status",
    };

    [Fact]
    public void It_says_that_what_the_model_typed_landed()
    {
        var said = ScreenDiff.Between(new[] { Body() }, new[] { Body("hello from a model") });

        Assert.Contains("now holds \"hello from a model\"", said);
    }

    [Fact]
    public void It_says_when_something_new_appeared_with_words_in_it()
    {
        var said = ScreenDiff.Between(new[] { Body("x") }, new[] { Body("x"), Status("Saved to notes.txt") });

        Assert.Contains("appeared", said);
        Assert.Contains("Saved to notes.txt", said);
    }

    [Fact]
    public void It_says_plainly_when_nothing_changed()
    {
        var said = ScreenDiff.Between(new[] { Body("x"), Status("Ready") }, new[] { Body("x"), Status("Ready") });

        Assert.Equal("nothing visible changed", said);
    }

    [Fact]
    public void It_says_when_something_went_away()
    {
        var said = ScreenDiff.Between(new[] { Body("x"), Status("Ready") }, new[] { Body("x") });

        Assert.Contains("went away", said);
    }
}

/// <summary>
/// The sentence that follows "nothing visible changed". A model told only that nothing changed has nothing to act on
/// and repeats itself; on the two-field leg a small model clicked an empty field three times while the words never went
/// in. These hold the fact the app adds instead: which control the last step was aimed at, and what it holds now.
/// </summary>
public class AfterNothingChangedTests
{
    private static ElementTarget Field(string name, string? value = null) => new()
    {
        ControlType = "Edit",
        Name = name,
        AutomationId = name.ToLowerInvariant(),
        Value = value,
    };

    [Fact]
    public void It_names_the_field_and_says_it_still_holds_nothing()
    {
        var said = ScreenDiff.AfterNothingChanged("Body", new[] { Field("Title", "hello"), Field("Body") });

        Assert.Contains("aimed at \"Body\"", said);
        Assert.Contains("still holds nothing", said);
    }

    [Fact]
    public void It_says_what_the_field_holds_when_it_holds_something()
    {
        var said = ScreenDiff.AfterNothingChanged("Title", new[] { Field("Title", "hello") });

        Assert.Contains("still holds \"hello\"", said);
    }

    [Fact]
    public void A_control_that_is_gone_is_said_to_be_gone_rather_than_reported_as_empty()
    {
        var said = ScreenDiff.AfterNothingChanged("Body", new[] { Field("Title", "hello") });

        Assert.Contains("not on the screen any more", said);
        Assert.DoesNotContain("holds nothing", said);
    }

    [Fact]
    public void With_no_control_to_name_it_adds_nothing_at_all()
    {
        // A step that was not aimed at a control - "done", a key press - has nothing to say about a field, and inventing
        // one would be the app telling a model something it did not see.
        Assert.Equal("", ScreenDiff.AfterNothingChanged("", new[] { Field("Body") }));
    }
}
