using Dastur.Core.Input;
using Xunit;

namespace Dastur.Core.Tests;

public class HotkeyTests
{
    [Fact]
    public void A_chord_becomes_modifiers_and_a_key()
    {
        var chord = HotkeyChord.Parse("ctrl+alt+1");
        Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Alt, chord.Modifiers);
        Assert.Equal((ushort)'1', chord.VirtualKey);
        Assert.Equal("ctrl+alt+1", chord.ToString());
    }

    [Fact]
    public void The_order_the_person_typed_does_not_matter()
    {
        Assert.Equal(HotkeyChord.Parse("ctrl+alt+1"), HotkeyChord.Parse("alt+ctrl+1"));
    }

    [Fact]
    public void A_chord_with_no_modifier_is_refused_because_it_would_swallow_a_plain_key()
    {
        Assert.Throws<ArgumentException>(() => HotkeyChord.Parse("f5"));
    }

    [Fact]
    public void A_chord_with_no_key_is_refused()
    {
        Assert.Throws<ArgumentException>(() => HotkeyChord.Parse("ctrl+alt"));
    }

    [Fact]
    public void An_unknown_key_is_refused()
    {
        Assert.Throws<ArgumentException>(() => HotkeyChord.Parse("ctrl+banana"));
    }

    [Theory]
    [InlineData("daily 09:00", "every day at 09:00")]
    [InlineData("daily 7:5", "every day at 07:05")]
    [InlineData("every 60", "every 60 minutes")]
    public void A_schedule_reads_the_way_a_person_writes_it(string text, string description)
    {
        Assert.Equal(description, ScheduleSpec.Parse(text).Describe());
    }

    [Theory]
    [InlineData("daily 25:00")]
    [InlineData("daily nine")]
    [InlineData("every 2")]
    [InlineData("every 5000")]
    [InlineData("weekly 09:00")]
    [InlineData("daily")]
    public void A_schedule_that_cannot_be_run_is_refused_rather_than_guessed(string text)
    {
        Assert.Throws<ArgumentException>(() => ScheduleSpec.Parse(text));
    }
}
