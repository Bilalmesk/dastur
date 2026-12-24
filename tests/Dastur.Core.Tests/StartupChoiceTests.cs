using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The Startup folder belongs to the person, and the installer writes into it. The two do not know about each other, so
/// a repair or an upgrade reinstalls the installer's component and puts the shortcut back - which means a person who
/// turned it off in the tray finds Dastur opening itself again after the next update. The choice is written down and
/// every launch puts the folder back in line with it.
///
/// The case that must never happen is the other direction: an install where the shortcut is not there and the person
/// has never said anything. Writing the installer's answer down is not a change; turning the shortcut on because a
/// default said so would be this program deciding something for somebody.
/// </summary>
public class StartupChoiceTests
{
    [Fact]
    public void A_choice_never_made_changes_nothing()
    {
        Assert.Equal(StartupAction.Leave, StartupChoice.Decide(null, shortcutThere: true));
        Assert.Equal(StartupAction.Leave, StartupChoice.Decide(null, shortcutThere: false));
    }

    [Fact]
    public void A_repair_that_put_the_shortcut_back_after_a_no_is_undone()
    {
        Assert.Equal(StartupAction.TurnOff, StartupChoice.Decide(false, shortcutThere: true));
    }

    [Fact]
    public void An_upgrade_that_lost_the_shortcut_after_a_yes_puts_it_back()
    {
        Assert.Equal(StartupAction.TurnOn, StartupChoice.Decide(true, shortcutThere: false));
    }

    [Fact]
    public void A_choice_that_already_holds_is_left_alone()
    {
        Assert.Equal(StartupAction.Leave, StartupChoice.Decide(true, shortcutThere: true));
        Assert.Equal(StartupAction.Leave, StartupChoice.Decide(false, shortcutThere: false));
    }

    [Fact]
    public void The_choice_is_kept_in_the_programs_own_folder_and_reads_back()
    {
        var path = Path.Combine(Path.GetTempPath(), "dastur-startup-" + Guid.NewGuid().ToString("N") + ".txt");
        try
        {
            Assert.Null(StartupChoice.Read(path));

            StartupChoice.Write(false, path);
            Assert.False(StartupChoice.Read(path));

            StartupChoice.Write(true, path);
            Assert.True(StartupChoice.Read(path));

            // A record that says something else entirely is not read as a choice: the launch leaves the folder alone
            // rather than acting on a guess.
            File.WriteAllText(path, "perhaps");
            Assert.Null(StartupChoice.Read(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
