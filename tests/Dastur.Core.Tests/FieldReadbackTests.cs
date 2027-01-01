using System.Collections.Generic;
using System.Linq;
using Dastur.Core.Ask;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The two-field read-back. What these prove is that the answer says which field got which words, in every shape a
/// wrong run takes - because "the words are not in the window" is true of a swap and of both sets of words landing in
/// one field, and a person reading it afterwards cannot tell which of the two happened.
/// </summary>
public class FieldReadbackTests
{
    private static readonly (string Name, string Expected)[] Asked =
    {
        ("Title", "hello"),
        ("Body", "from the demo"),
    };

    private static IReadOnlyList<FieldReadback> Read(params (string Field, string Text)[] fields) =>
        FieldReadbackCheck.Compare(Asked, fields.ToDictionary(f => f.Field, f => f.Text));

    [Fact]
    public void Each_field_holding_its_own_words_is_right_and_says_so_for_both()
    {
        var readings = Read(("Title", "hello"), ("Body", "from the demo"));

        Assert.True(FieldReadbackCheck.AllRight(readings));
        Assert.Equal("", FieldReadbackCheck.Fault(readings));
        var said = FieldReadbackCheck.Said(readings);
        Assert.Contains("Title asked for \"hello\", holds \"hello\" (right)", said);
        Assert.Contains("Body asked for \"from the demo\", holds \"from the demo\" (right)", said);
    }

    [Fact]
    public void Words_in_each_others_field_are_reported_as_a_swap_naming_both_fields()
    {
        var readings = Read(("Title", "from the demo"), ("Body", "hello"));

        Assert.False(FieldReadbackCheck.AllRight(readings));
        Assert.All(readings, r => Assert.Equal(FieldReadback.Swapped, r.Verdict));
        var fault = FieldReadbackCheck.Fault(readings);
        Assert.Contains("each other's field", fault);
        Assert.Contains("Title holds \"from the demo\"", fault);
        Assert.Contains("Body holds \"hello\"", fault);
        Assert.Contains("Title = \"hello\"", fault);
        Assert.Contains("Body = \"from the demo\"", fault);
    }

    [Fact]
    public void Both_sets_of_words_in_one_field_is_reported_as_that_and_not_as_a_swap()
    {
        var readings = Read(("Title", "hello from the demo"), ("Body", ""));

        Assert.False(FieldReadbackCheck.AllRight(readings));
        Assert.Equal(FieldReadback.BothHere, readings.Single(r => r.Name == "Title").Verdict);
        var fault = FieldReadbackCheck.Fault(readings);
        Assert.Contains("both sets of words went into Title", fault);
        Assert.Contains("Body was left empty", fault);
        Assert.DoesNotContain("each other's field", fault);
    }

    [Fact]
    public void A_field_that_is_not_on_the_screen_is_not_reported_as_an_empty_field()
    {
        var readings = Read(("Title", "hello"));

        var body = readings.Single(r => r.Name == "Body");
        Assert.Equal(FieldReadback.Missing, body.Verdict);
        var fault = FieldReadbackCheck.Fault(readings);
        Assert.Contains("no field called \"Body\"", fault);
    }

    [Fact]
    public void A_field_holding_something_else_says_what_it_holds()
    {
        var readings = Read(("Title", "goodbye"), ("Body", "from the demo"));

        var title = readings.Single(r => r.Name == "Title");
        Assert.Equal(FieldReadback.Wrong, title.Verdict);
        var fault = FieldReadbackCheck.Fault(readings);
        Assert.Contains("Title asked for \"hello\", holds \"goodbye\"", fault);
    }

    [Fact]
    public void One_field_right_and_the_other_empty_fails_and_names_the_empty_one()
    {
        var readings = Read(("Title", "hello"), ("Body", ""));

        Assert.False(FieldReadbackCheck.AllRight(readings));
        Assert.Equal(FieldReadback.Right, readings.Single(r => r.Name == "Title").Verdict);
        Assert.Equal(FieldReadback.Wrong, readings.Single(r => r.Name == "Body").Verdict);
        var fault = FieldReadbackCheck.Fault(readings);
        Assert.Contains("Body asked for \"from the demo\", holds \"\"", fault);
    }

    [Fact]
    public void Nothing_asked_for_is_not_the_same_answer_as_everything_right()
    {
        // A read-back with no fields in it would otherwise pass every run it was pointed at, which is the shape of a
        // check that measures its own assumption.
        var readings = FieldReadbackCheck.Compare(new List<(string, string)>(), new Dictionary<string, string>());

        Assert.Empty(readings);
        Assert.False(FieldReadbackCheck.AllRight(readings));
    }
}
