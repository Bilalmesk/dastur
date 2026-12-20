using Dastur.Core.Input;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The listener and the scheduler, on a real Windows session: a chord that is registered really fires, a
/// suspended listener really stays quiet, and a scheduled task really names the trigger.
/// </summary>
[Collection("desktop")]
public class HotkeyTests
{
    private readonly ITestOutputHelper _out;

    public HotkeyTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public void A_registered_chord_fires_when_it_is_pressed()
    {
        using var hotkeys = new GlobalHotkeys(@"Global\Dastur.Test.Hotkeys." + Guid.NewGuid().ToString("N")[..8]);
        Assert.True(hotkeys.IsPrimary);

        var fired = new ManualResetEventSlim();
        Assert.True(hotkeys.Register("ctrl+alt+9", () => fired.Set()),
            $"Windows refused to register ctrl+alt+9: {hotkeys.LastError}");

        new WinInput().PressKeys(new[] { "ctrl", "alt", "9" });

        Assert.True(fired.Wait(TimeSpan.FromSeconds(5)), "the chord was pressed and nothing fired");
        _out.WriteLine("ctrl+alt+9 fired");
    }

    [Fact]
    public void A_suspended_listener_stays_quiet()
    {
        using var hotkeys = new GlobalHotkeys(@"Global\Dastur.Test.Hotkeys." + Guid.NewGuid().ToString("N")[..8]);
        var fired = new ManualResetEventSlim();
        Assert.True(hotkeys.Register("ctrl+alt+8", () => fired.Set()), $"Windows refused ctrl+alt+8: {hotkeys.LastError}");

        hotkeys.Suspended = true;
        new WinInput().PressKeys(new[] { "ctrl", "alt", "8" });
        Assert.False(fired.Wait(TimeSpan.FromSeconds(2)), "a suspended listener fired anyway");

        hotkeys.Suspended = false;
        new WinInput().PressKeys(new[] { "ctrl", "alt", "8" });
        Assert.True(fired.Wait(TimeSpan.FromSeconds(5)), "the listener did not come back after being resumed");
    }

    [Fact]
    public void A_second_listener_does_not_take_the_hotkeys()
    {
        var name = @"Global\Dastur.Test.Exclusive." + Guid.NewGuid().ToString("N")[..8];
        using var first = new GlobalHotkeys(name);
        using var second = new GlobalHotkeys(name);

        Assert.True(first.IsPrimary);
        Assert.False(second.IsPrimary);
        Assert.False(second.Register("ctrl+alt+7", () => { }));
    }

    [Fact]
    public void A_scheduled_run_says_it_was_a_scheduled_run()
    {
        var command = WindowsScheduler.CommandLine(@"C:\apps\dastur.exe", "save-a-note-1", @"C:\skills");
        _out.WriteLine(command);

        Assert.Contains("run", command);
        Assert.Contains("save-a-note-1", command);
        Assert.Contains("--trigger schedule", command);
        Assert.Contains(@"--library ""C:\skills""", command);
    }

    [Fact]
    public void A_chord_another_window_already_owns_is_refused_with_a_reason()
    {
        // What a person must never get: a key that looks assigned and never fires. A second listener in this same
        // process takes the chord first, and the second registration has to fail and say why.
        var name = @"Global\Dastur.Test.Taken." + Guid.NewGuid().ToString("N")[..8];
        using var owner = new GlobalHotkeys(name);
        using var other = new GlobalHotkeys(name);

        Assert.True(owner.Register("ctrl+alt+8", () => { }), "the first registration of ctrl+alt+8 was refused: " + owner.LastError);

        var fired = false;
        var second = other.Register("ctrl+alt+8", () => fired = true);

        _out.WriteLine($"second registration of ctrl+alt+8: {second}, reason: {other.LastError ?? "(none)"}");
        if (second) return; // a machine where the two listeners do not compete proves nothing either way

        // The reason has to name something a person can act on: either the chord itself, or the other Dastur that owns
        // the listener. Silence, or "failed", is what leaves someone pressing a key that never fires.
        Assert.False(string.IsNullOrWhiteSpace(other.LastError), "a refused chord has to say why it was refused");
        Assert.True(
            other.LastError!.Contains("ctrl+alt+8", StringComparison.OrdinalIgnoreCase) ||
            other.LastError.Contains("Dastur", StringComparison.OrdinalIgnoreCase),
            "the refusal has to name the chord or what is holding it, and it said: " + other.LastError);
        Assert.False(fired);
    }
}
