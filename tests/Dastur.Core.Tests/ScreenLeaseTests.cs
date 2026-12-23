using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// One run at a time for the whole library. The per-skill lease stops the same skill twice; this stops two different
/// skills driving one keyboard and one focus at the same time, which is worse because both runs can end saying they
/// worked. A refused run names the skill that is going, and a run is only refused when that name is known.
/// </summary>
public class ScreenLeaseTests
{
    private static string Root() => Path.Combine(Path.GetTempPath(), "dastur-screen-" + Guid.NewGuid().ToString("n")[..8]);

    [Fact]
    public void A_second_skill_stands_aside_and_says_whose_run_it_is()
    {
        var root = Root();
        using var first = ScreenLease.TryEnter(root, "notepad-note", "notepad note");
        using var second = ScreenLease.TryEnter(root, "save-a-note", "save a note");

        Assert.True(first.Held);
        Assert.False(second.Held);
        // The name of the skill that is going, so the refusal can say "notepad note is already running" rather than
        // "something is running", which is a message people learn to ignore.
        Assert.Equal("notepad note", second.HeldBy);
    }

    [Fact]
    public void When_the_run_ends_the_next_one_gets_the_screen_and_the_record_goes()
    {
        var root = Root();
        var first = ScreenLease.TryEnter(root, "notepad-note", "notepad note");
        Assert.True(first.Held);
        Assert.True(File.Exists(Path.Combine(root, ScreenLease.RecordName)));
        first.Dispose();

        Assert.False(File.Exists(Path.Combine(root, ScreenLease.RecordName)));
        using var second = ScreenLease.TryEnter(root, "save-a-note", "save a note");
        Assert.True(second.Held);
    }

    [Fact]
    public void A_record_left_by_a_run_that_died_does_not_name_anybody_forever()
    {
        var root = Root();
        Directory.CreateDirectory(root);
        // A run that was killed three days ago and never let go of its record.
        File.WriteAllText(Path.Combine(root, ScreenLease.RecordName),
            "{\"skillId\":\"ghost\",\"skillName\":\"a ghost\",\"startedAt\":\"" +
            DateTimeOffset.UtcNow.AddDays(-3).ToString("o") + "\"}");

        using var lease = ScreenLease.TryEnter(root, "notepad-note", "notepad note");

        // Nothing is holding the screen, so this run goes ahead, and the record becomes its own.
        Assert.True(lease.Held);
        Assert.Contains("notepad note", File.ReadAllText(Path.Combine(root, ScreenLease.RecordName)));
    }

    [Fact]
    public void A_record_that_cannot_be_read_names_nobody_so_the_run_is_not_refused()
    {
        var root = Root();
        using var first = ScreenLease.TryEnter(root, "notepad-note", "notepad note");
        File.WriteAllText(Path.Combine(root, ScreenLease.RecordName), "{ not json");

        using var second = ScreenLease.TryEnter(root, "save-a-note", "save a note");

        // Held is false because the screen really is taken - but HeldBy is empty, and the caller's rule is that a run
        // is never refused on a name it does not have.
        Assert.False(second.Held);
        Assert.Equal("", second.HeldBy);
        Assert.True(first.Held);
    }

    [Fact]
    public void Another_library_is_another_screen()
    {
        using var here = ScreenLease.TryEnter(Root(), "notepad-note", "notepad note");
        using var there = ScreenLease.TryEnter(Root(), "notepad-note", "notepad note");

        Assert.True(here.Held);
        Assert.True(there.Held);
    }
}
