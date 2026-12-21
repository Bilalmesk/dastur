using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The window opens where the person left it, and never bigger than the screen it is opening on: 1440x900 in the middle
/// of a 1024x768 screen is a window whose bottom and right edges are off the display.
/// </summary>
public class WindowPlacementTests
{
    [Fact]
    public void A_small_screen_gets_a_window_that_fits_it()
    {
        var placed = WindowPlacement.ForScreen(0, 0, 1024, 768);

        Assert.True(placed.Width <= 1024, $"{placed.Width} is wider than the screen");
        Assert.True(placed.Height <= 768, $"{placed.Height} is taller than the screen");
        Assert.True(placed.X >= 0 && placed.Y >= 0);
        Assert.True(placed.X + placed.Width <= 1024);
        Assert.True(placed.Y + placed.Height <= 768);
    }

    [Fact]
    public void A_big_screen_gets_the_size_it_was_designed_at()
    {
        var placed = WindowPlacement.ForScreen(0, 0, 1920, 1080);

        Assert.Equal(WindowPlacement.PreferredWidth, placed.Width);
        Assert.Equal(WindowPlacement.PreferredHeight, placed.Height);
        Assert.Equal((1920 - placed.Width) / 2, placed.X);
        Assert.Equal((1080 - placed.Height) / 2, placed.Y);
    }

    [Fact]
    public void A_second_monitor_gets_its_own_coordinates()
    {
        var placed = WindowPlacement.ForScreen(1920, 0, 1280, 1024);

        Assert.True(placed.X >= 1920);
        Assert.True(placed.X + placed.Width <= 1920 + 1280);
    }

    [Fact]
    public void The_smallest_the_window_may_be_dragged_also_fits_the_screen()
    {
        var (width, height) = WindowPlacement.MinimumFor(1024, 768);

        Assert.True(width <= 1024);
        Assert.True(height <= 768);
        Assert.True(width >= 640 && height >= 480);
    }

    [Fact]
    public void A_window_on_a_monitor_that_is_gone_is_not_restored_there()
    {
        var screens = new[] { (0, 0, 1920, 1080) };

        Assert.False(WindowPlacement.IsReachable(new WindowPlacement { X = 3000, Y = 100, Width = 900, Height = 700 }, screens));
        Assert.False(WindowPlacement.IsReachable(new WindowPlacement(), screens));
        Assert.True(WindowPlacement.IsReachable(new WindowPlacement { X = 100, Y = 100, Width = 900, Height = 700 }, screens));
        // Mostly off the screen but the title bar still reachable is usable.
        Assert.True(WindowPlacement.IsReachable(new WindowPlacement { X = 1500, Y = 900, Width = 900, Height = 700 }, screens));
    }
}
