using System.Diagnostics;
using System.Text.Json;
using Dastur.Core.Model;
using Dastur.Core.Store;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The panel under the shelf draws the run that just finished. It is the only place a person finds out what happened,
/// and it has gone missing: on 76cdbc1 the Arabic panel-after-run leg saw its run finish verified at 00:48:25 and then
/// sat at captureStage "waiting for the run's record" until its 240-second budget expired, with the Notepad the run had
/// typed into in front of the window. The same application code passed at 65c67c9, so it is intermittent, and an
/// intermittent fault that only a CI leg can see is one nobody can work on.
///
/// This is that leg as a test: the real program, started the way the leg starts it, held to the claim rather than to a
/// particular mechanism. A run that finishes must end with the panel showing the record - not with the capture giving
/// up, and not with a wait that never came back.
///
/// The report it reads is the app's own. When the capture gives up it now carries whether the wait for the record
/// returned at all, whether it ran out of time, and which ids the history held, so a failure here names the cause
/// instead of leaving three candidates.
/// </summary>
[Collection("desktop")]
public class PanelAfterRunTests
{
    private readonly ITestOutputHelper _out;

    public PanelAfterRunTests(ITestOutputHelper output) => _out = output;

    /// <summary>How long the window is given, in total. Its own budget is 240 seconds; this is that plus room to start.</summary>
    private const int BudgetMs = 300_000;

    /// <summary>The window itself, beside the tests because this project references it. Its assembly is "Dastur".</summary>
    private static string AppExe => Path.Combine(AppContext.BaseDirectory, "Dastur.exe");

    [Fact]
    public void A_run_that_finishes_is_drawn_by_the_panel_rather_than_waited_for()
    {
        Assert.True(File.Exists(AppExe),
            $"the app is not beside the tests at {AppExe}, so there is nothing to start. What is there: " +
            string.Join("; ", Directory.EnumerateFiles(AppContext.BaseDirectory, "Dastur*").Select(Path.GetFileName)));

        // A library of its own: the check copies a skill, runs it and writes history, and none of that belongs in
        // whatever library the machine already had.
        var library = Path.Combine(Path.GetTempPath(), "dastur-panel-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(library);

        // One skill on the shelf, written here rather than left to the app's sample: the sample is a Notepad task, and a
        // check of the panel should not depend on a text editor being where it was yesterday. This one waits a moment
        // and ends, which is all the panel needs to have something to draw.
        SkillStore.Save(new Skill
        {
            Id = "panel-delay",
            Name = "wait a moment",
            Steps = { new Step { Index = 0, Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.Delay, Value = "1200" } } },
        }, Path.Combine(library, "panel-delay.json"));
        var shot = Path.Combine(library, "panel.png");
        var report = shot + ".json";
        if (File.Exists(report)) File.Delete(report);

        KillLeftovers();

        // The window is started the way the leg starts it: the library as the first argument, then the switches.
        using var app = Process.Start(new ProcessStartInfo(AppExe, $"\"{library}\" --selftest \"{shot}\" --panel-after-run")
        {
            UseShellExecute = false,
        });
        Assert.NotNull(app);

        try
        {
            var clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < BudgetMs && !File.Exists(report)) Thread.Sleep(500);
            Assert.True(File.Exists(report),
                $"the window wrote no report within {BudgetMs / 1000} s. That is the capture giving up before it says " +
                "anything at all, which is the fault this test exists for; its own budget is 240 s.");

            // The report is written and then closed, and a read can land in between: one retry after a moment.
            string json = "";
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try { json = File.ReadAllText(report); break; }
                catch (IOException) { Thread.Sleep(250); }
            }
            Assert.False(string.IsNullOrWhiteSpace(json), $"the report at {report} could not be read");

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            var pageLoaded = Bool(root, "pageLoaded");
            var stage = Text(root, "captureStage");
            var status = Text(root, "panelRunStatus");
            var gaveUp = Text(root, "error");
            var lastRun = Text(root, "lastRunEvent");
            // Absent and false are different things, and a passing report has no markers in it at all: they are written
            // by the give-up path. Printing "returned=False" for a report that never mentions the wait reads as the
            // fault this test exists for, so an absent marker says so.
            var waitReturned = Flag(root, "panelWaitReturned");
            var waitExpired = Flag(root, "panelWaitExpired");
            var historyIds = Text(root, "historyIds") is { Length: > 0 } ids ? ids : "not in this report";
            var waitBegan = Text(root, "panelWaitBegan");
            var waitEnded = Text(root, "panelWaitEnded");
            var waitId = Text(root, "panelWaitSkillId");
            var waitPolls = Number(root, "panelWaitPolls");
            var waitError = Text(root, "panelWaitError");
            var waitSaid = Text(root, "panelWaitSaid");

            _out.WriteLine($"report: pageLoaded={pageLoaded} stage='{stage}' panelRunStatus='{status}'");
            _out.WriteLine($"the run said: '{lastRun}'");
            _out.WriteLine($"the wait for the record: returned={waitReturned} expired={waitExpired} began='{waitBegan}' ended='{waitEnded}'");
            _out.WriteLine($"the wait was for the id '{waitId}', took {waitPolls} look(s), and says: '{waitSaid}'");
            _out.WriteLine($"the history held: '{historyIds}'");

            // The claim, in the order it can go wrong. A window that gave up says which of the three faults it was.
            Assert.True(pageLoaded,
                "the window gave up instead of drawing the finished run: " + (gaveUp.Length > 0 ? gaveUp : "no reason given") +
                $". It stopped at '{stage}', the run itself last said '{lastRun}', the wait for the record returned " +
                $"{waitReturned} and expired {waitExpired} (began '{waitBegan}', ended '{waitEnded}'), it was for the id " +
                $"'{waitId}' and took {waitPolls} look(s), the wait says '{waitSaid}', the history held '{historyIds}'");

            Assert.False(string.IsNullOrWhiteSpace(status),
                $"the window drew but the run's record never arrived: it stopped at '{stage}', the run itself last said " +
                $"'{lastRun}', the wait returned {waitReturned} and expired {waitExpired}, and the history held '{historyIds}'");

            Assert.NotEqual("no run recorded", status);
            Assert.NotEqual("waiting for the run's record", stage);
            Assert.Equal("the decision line is drawn", stage);

            // And the report says how the wait ended, in a sentence rather than in flags a reader has to combine. A
            // report that drew the panel but cannot say whether its wait found the record or ran out of time is the
            // report that cost a day of guessing, so this is asserted here rather than left to the give-up path.
            Assert.False(string.IsNullOrWhiteSpace(waitSaid),
                $"the report drew the panel but does not say how the wait for the record ended: the markers are " +
                $"returned={waitReturned}, expired={waitExpired}, {waitPolls} look(s), for the id '{waitId}'");
            Assert.StartsWith("found", waitSaid);
            Assert.True(waitPolls > 0,
                $"the wait says '{waitSaid}' but took no look at all, so it did not wait - it was never started");
        }
        finally
        {
            try { app?.Kill(true); app?.WaitForExit(5000); } catch { }
            KillLeftovers();
            try { Directory.Delete(library, recursive: true); } catch { }
        }
    }

    private static string Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static int Number(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : -1;

    private static bool Bool(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    /// <summary>A flag that only a give-up report carries: "not in this report" is not the same as false.</summary>
    private static string Flag(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value)
            ? (value.ValueKind == JsonValueKind.True ? "true" : "false")
            : "not in this report";

    /// <summary>The programs this check starts, by the name a person sees in Task Manager.</summary>
    private static void KillLeftovers()
    {
        foreach (var name in new[] { "Dastur", "Dastur.TestTarget", "notepad" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                try { process.Kill(true); process.WaitForExit(3000); } catch { }
            }
        }
    }
}
