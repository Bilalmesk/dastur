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
}
