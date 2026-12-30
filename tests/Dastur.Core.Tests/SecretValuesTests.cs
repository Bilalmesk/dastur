using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A value a step typed is about to be shown to a person, so they can see for themselves that it went to the wrong field.
/// These are the two signals that stop that being a way to read a password off a window.
/// </summary>
public sealed class SecretValuesTests
{
    [Theory]
    [InlineData("Password", null)]
    [InlineData("Confirm passcode", null)]
    [InlineData(null, "apiKeyField")]
    [InlineData("Token", null)]
    [InlineData("Enter your PIN", null)]
    [InlineData(null, "secret-input")]
    public void A_control_whose_own_description_says_it_takes_a_secret_is_one(string? name, string? id)
    {
        Assert.True(SecretValues.LooksSecret(new ElementTarget { Name = name, AutomationId = id }));
    }

    [Theory]
    [InlineData("Body", "body")]
    [InlineData("Save note", "save")]
    [InlineData("Search", null)]
    [InlineData(null, null)]
    public void An_ordinary_field_is_not_one(string? name, string? id)
    {
        Assert.False(SecretValues.LooksSecret(new ElementTarget { Name = name, AutomationId = id }));
    }

    [Fact]
    public void What_a_person_is_told_says_something_was_typed_and_how_much_but_never_what()
    {
        Assert.Equal("typed (hidden, 9 characters)", SecretValues.Said(9));
        Assert.Equal("typed (hidden, 1 character)", SecretValues.Said(1));
        // Nothing typed is not the same fact as nine characters typed, and neither is the value.
        Assert.Equal("typed (hidden)", SecretValues.Said(0));
    }
}
