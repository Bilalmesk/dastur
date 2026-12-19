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
