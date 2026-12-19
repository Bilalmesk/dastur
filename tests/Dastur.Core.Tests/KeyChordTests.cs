using Dastur.Core.Input;
using Xunit;

namespace Dastur.Core.Tests;

public class KeyChordTests
{
    [Fact]
    public void Ctrl_s_is_control_plus_the_s_key()
    {
        var (mods, key) = KeyChord.Parse(new[] { "ctrl", "s" });
        Assert.Equal(new[] { KeyChord.VkControl }, mods);
        Assert.Equal((ushort)'S', key);
    }

    [Fact]
    public void Shift_and_ctrl_together_keep_the_order_they_were_pressed()
    {
        var (mods, key) = KeyChord.Parse(new[] { "ctrl", "shift", "S" });
        Assert.Equal(new[] { KeyChord.VkControl, KeyChord.VkShift }, mods);
        Assert.Equal((ushort)'S', key);
    }

    [Theory]
    [InlineData("enter", 0x0D)]
    [InlineData("tab", 0x09)]
    [InlineData("esc", 0x1B)]
    [InlineData("space", 0x20)]
    [InlineData("backspace", 0x08)]
    [InlineData("delete", 0x2E)]
    [InlineData("f1", 0x70)]
    [InlineData("f12", 0x7B)]
    [InlineData("f24", 0x87)]
    public void Named_keys_map_to_their_virtual_codes(string name, int expected)
    {
        Assert.Equal((ushort)expected, KeyChord.VirtualKey(name));
    }

    [Fact]
    public void A_chord_with_no_key_is_refused()
    {
        Assert.Throws<ArgumentException>(() => KeyChord.Parse(new[] { "ctrl", "shift" }));
    }

    [Fact]
    public void An_unknown_key_is_refused_rather_than_silently_dropped()
    {
        Assert.Throws<ArgumentException>(() => KeyChord.Parse(new[] { "ctrl", "frobnicate" }));
    }

    [Fact]
    public void An_empty_chord_is_refused()
    {
        Assert.Throws<ArgumentException>(() => KeyChord.Parse(Array.Empty<string>()));
    }
}
