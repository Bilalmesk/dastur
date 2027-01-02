using Dastur.Core.Capture;
using Dastur.Core.Learning;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

public class ObserverTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dastur-observer-" + Guid.NewGuid().ToString("n")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private ProposalStore Store() => new(Path.Combine(_root, "suggestions"));

    private SkillLibrary Library() => new(Path.Combine(_root, "library"));

    private static Recording Task(string typed, long start = 0, string app = "notepad")
    {
        var window = new WindowInfo { Process = app, Title = "Untitled - Notepad" };
        var body = new ElementTarget { Process = app, ControlType = "Edit", Name = "Text editor", AutomationId = "15" };
        var save = new ElementTarget { Process = app, ControlType = "Button", Name = "Save", AutomationId = "save" };

        return new Recording
        {
            Machine = "m",
            StartedAt = DateTimeOffset.UnixEpoch,
            Events =
            {
                new RecordedEvent { TsMs = start, Kind = EventKind.Launch, Process = app + ".exe" },
                new RecordedEvent { TsMs = start + 10, Kind = EventKind.KeyText, Element = body, Text = typed, Window = window },
                new RecordedEvent { TsMs = start + 20, Kind = EventKind.Click, Element = save, Window = window },
            },
        };
    }

    [Fact]
    public void It_is_off_until_someone_turns_it_on()
    {
        Assert.False(new ObserverOptions().Enabled);

        var store = Store();
        var observer = new Observer(new ObserverOptions(), store, () => Library().List());

        var outcome = observer.Observe(Task("invoice 1"));
        Assert.False(outcome.Proposed);
        Assert.Empty(store.All());
        Assert.Empty(store.Pending());
    }

    [Fact]
    public void The_third_time_it_suggests_once_and_then_stays_quiet()
    {
        var store = Store();
        var library = Library();
        var observer = new Observer(new ObserverOptions { Enabled = true }, store, () => library.List());

        Assert.False(observer.Observe(Task("invoice 1")).Proposed);
        Assert.False(observer.Observe(Task("invoice 2")).Proposed);
        var third = observer.Observe(Task("invoice 3"));
        Assert.True(third.Proposed);
        Assert.NotNull(third.Proposal);

        var fourth = observer.Observe(Task("invoice 4"));
        Assert.False(fourth.Proposed);
        Assert.Equal("already suggested this one", fourth.Skipped);
        Assert.Single(store.Pending());
    }

    [Fact]
    public void A_suggestion_that_was_dismissed_is_not_made_again()
    {
        var store = Store();
        var library = Library();
        var options = new ObserverOptions { Enabled = true };

        var first = new Observer(options, store, () => library.List());
        first.Observe(Task("invoice 1"));
        first.Observe(Task("invoice 2"));
        var proposal = Assert.Single(new[] { first.Observe(Task("invoice 3")).Proposal! });
        store.Dismiss(proposal.Id);

        // A later session, as if the app had restarted: the dismissal is remembered on disk, not in memory.
        var second = new Observer(options, store, () => library.List());
        second.Observe(Task("invoice 4"));
        second.Observe(Task("invoice 5"));
        var again = second.Observe(Task("invoice 6"));

        Assert.False(again.Proposed);
        Assert.Single(store.All());
    }

    [Fact]
    public void It_keeps_one_suggestion_and_no_log_of_the_typing()
    {
        var store = Store();
        var library = Library();
        var observer = new Observer(new ObserverOptions { Enabled = true }, store, () => library.List());

        foreach (var text in new[] { "invoice 1", "invoice 2", "invoice 3", "invoice 4", "invoice 5" })
            observer.Observe(Task(text));

        var file = Assert.Single(Directory.GetFiles(store.Directory, "*.json"));
        var json = File.ReadAllText(file);

        // The suggestion is made at the third run, so that run's value is the one sample kept; the other four
        // runs are not on disk at all.
        Assert.Contains("invoice 3", json);
        Assert.DoesNotContain("invoice 1", json);
        Assert.DoesNotContain("invoice 2", json);
        Assert.DoesNotContain("invoice 4", json);
        Assert.DoesNotContain("invoice 5", json);
        Assert.DoesNotContain("events", json);
    }

    [Fact]
    public void A_pause_ends_one_task_and_the_next_one_starts_fresh()
    {
        var segmenter = new SessionSegmenter(idleGapMs: 90_000);
        var body = new ElementTarget { Process = "notepad", ControlType = "Edit", AutomationId = "15" };

        Assert.Null(segmenter.Accept(new RecordedEvent { TsMs = 0, Kind = EventKind.Launch, Process = "notepad.exe" }));
        Assert.Null(segmenter.Accept(new RecordedEvent { TsMs = 500, Kind = EventKind.KeyText, Element = body, Text = "a" }));

        var finished = segmenter.Accept(new RecordedEvent { TsMs = 500_000, Kind = EventKind.KeyText, Element = body, Text = "b" });

        Assert.NotNull(finished);
        Assert.Equal(2, finished!.Events.Count);
        Assert.Equal(1, segmenter.Pending);
        Assert.Single(segmenter.Flush()!.Events);
    }
}

/// <summary>
/// A task ends when the person stops, not only when they do the next thing.
///
/// The segmenter used to end a task only when a new event arrived after the gap, so a person who did the same task three
/// times and then stopped was never offered anything - the third task sat unfinished until an unrelated click. The window
/// had a timer for this and the command line did not; the watch test on the runner found it by timing out with the
/// command saying nothing. These hold the rule itself, on a clock the test owns.
/// </summary>
public class SessionSegmenterIdleTests
{
    private static RecordedEvent Click(long atMs) => new() { TsMs = atMs, Kind = EventKind.Click };

    [Fact]
    public void A_task_ends_when_the_gap_has_passed_with_no_new_event()
    {
        var now = 0L;
        var segmenter = new SessionSegmenter(1_000, () => now);
        Assert.Null(segmenter.Accept(Click(0)));
        Assert.Null(segmenter.Accept(Click(200)));
        Assert.Equal(2, segmenter.Pending);

        now = 900;
        Assert.Null(segmenter.Idle());
        Assert.Equal(2, segmenter.Pending);

        now = 1_300;
        var finished = segmenter.Idle();
        Assert.NotNull(finished);
        Assert.Equal(2, finished!.Events.Count);
        Assert.Equal(0, segmenter.Pending);
    }

    [Fact]
    public void An_idle_call_with_nothing_in_progress_ends_nothing()
    {
        var segmenter = new SessionSegmenter(1_000, () => 10_000);

        Assert.Null(segmenter.Idle());
    }

    [Fact]
    public void A_task_that_has_not_been_quiet_long_enough_is_left_alone()
    {
        var now = 0L;
        var segmenter = new SessionSegmenter(1_000, () => now);
        segmenter.Accept(Click(0));

        now = 1_000;
        Assert.Null(segmenter.Idle());
        Assert.Equal(1, segmenter.Pending);
    }
}
