using Dastur.Core.Capture;
using Dastur.Core.Learning;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

public class RepetitionTests
{
    private static Recording Run(string typed, string app = "notepad", int extraSteps = 0)
    {
        var window = new WindowInfo { Process = app, Title = "Untitled - Notepad" };
        var body = new ElementTarget { Process = app, ControlType = "Edit", Name = "Text editor", AutomationId = "15" };
        var save = new ElementTarget { Process = app, ControlType = "Button", Name = "Save", AutomationId = "save" };

        var recording = new Recording
        {
            Machine = "m",
            StartedAt = DateTimeOffset.UnixEpoch,
            Events =
            {
                new RecordedEvent { TsMs = 0, Kind = EventKind.Launch, Process = app + ".exe" },
                new RecordedEvent { TsMs = 10, Kind = EventKind.WindowFocus, Window = window },
                new RecordedEvent { TsMs = 20, Kind = EventKind.KeyText, Element = body, Text = typed, Window = window },
                new RecordedEvent { TsMs = 30, Kind = EventKind.Click, Element = save, Window = window },
            },
        };

        for (var i = 0; i < extraSteps; i++)
            recording.Events.Add(new RecordedEvent { TsMs = 40 + i, Kind = EventKind.KeyChord, Keys = new List<string> { "tab" }, Element = body, Window = window });

        return recording;
    }

    [Fact]
    public void The_same_task_three_times_is_reported_once_it_has_been_seen_three_times()
    {
        var detector = new RepetitionDetector(minimumRepeats: 3);

        Assert.Empty(detector.Observe(Run("invoice 1")));
        Assert.Empty(detector.Observe(Run("invoice 2")));
        var patterns = detector.Observe(Run("invoice 3"));

        var pattern = Assert.Single(patterns);
        Assert.Equal(3, pattern.Seen);
    }

    [Fact]
    public void What_changed_between_the_runs_becomes_a_parameter()
    {
        var detector = new RepetitionDetector(minimumRepeats: 3);
        detector.Observe(Run("invoice 1"));
        detector.Observe(Run("invoice 2"));
        var pattern = Assert.Single(detector.Observe(Run("invoice 3")));

        var parameter = Assert.Single(pattern.Parameters);
        Assert.Equal("invoice 3", parameter.Sample);

        var typed = pattern.Representative.Events.First(e => e.Kind == EventKind.KeyText);
        Assert.Equal("{{value1}}", typed.Text);
    }

    [Fact]
    public void A_value_that_never_changes_is_part_of_the_task_not_a_parameter()
    {
        var detector = new RepetitionDetector(minimumRepeats: 3);
        detector.Observe(Run("same every time"));
        detector.Observe(Run("same every time"));
        var pattern = Assert.Single(detector.Observe(Run("same every time")));

        Assert.Empty(pattern.Parameters);
        Assert.Equal("same every time", pattern.Representative.Events.First(e => e.Kind == EventKind.KeyText).Text);
    }

    [Fact]
    public void A_different_sequence_is_a_different_task()
    {
        var detector = new RepetitionDetector(minimumRepeats: 2);
        detector.Observe(Run("a"));
        Assert.Empty(detector.Observe(Run("b", extraSteps: 2)));
        // Both are remembered, separately: one occurrence each, and neither is a repetition yet.
        Assert.Equal(1, detector.TimesSeen(Run("a")));
        Assert.Equal(1, detector.TimesSeen(Run("b", extraSteps: 2)));
    }

    [Fact]
    public void A_different_application_is_a_different_task()
    {
        var detector = new RepetitionDetector(minimumRepeats: 2);
        detector.Observe(Run("a", app: "notepad"));
        Assert.Empty(detector.Observe(Run("a", app: "wordpad")));
    }

    [Fact]
    public void A_run_with_nothing_but_a_window_focusing_is_not_a_task()
    {
        var detector = new RepetitionDetector(minimumRepeats: 2);
        var idle = new Recording
        {
            Events = { new RecordedEvent { Kind = EventKind.WindowFocus, Window = new WindowInfo { Process = "explorer", Title = "Desktop" } } },
        };

        Assert.Empty(detector.Observe(idle));
        Assert.Empty(detector.Observe(idle));
        Assert.Equal(0, detector.TimesSeen(idle));
    }

    [Fact]
    public void The_detector_keeps_the_last_run_of_each_shape_rather_than_every_keystroke()
    {
        var detector = new RepetitionDetector(minimumRepeats: 3, keepShapes: 2);

        for (var i = 0; i < 5; i++)
        {
            detector.Observe(Run("a" + i, app: "app" + i));
        }

        // Only the two most recent shapes are still remembered.
        Assert.Equal(0, detector.TimesSeen(Run("a0", app: "app0")));
        Assert.Equal(1, detector.TimesSeen(Run("a4", app: "app4")));
    }
}
