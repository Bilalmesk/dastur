using System.Diagnostics;
using System.Drawing;
using Dastur.App;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Windows.Tests;

/// <summary>
/// Opens the real window on a real Windows desktop, waits for the page to draw the library, and writes a picture
/// of it. The screenshot is the evidence; the card count is read out of the page so a blank window cannot pass.
/// </summary>
// In the same collection as the tests that drive the desktop: this one opens a full window, and while it is open a
// click meant for another program lands on it instead. Running it alongside them is how a taught skill ended up with
// no button in it - the click went to this window, and a page drawn by WebView2 answers "what is at this point" with
// nothing at all.
[Collection("desktop")]
public class WindowTests
{
    private static SkillLibrary Seeded()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-window-" + Guid.NewGuid().ToString("n")[..8]);
        var library = new SkillLibrary(root);
        var window = new WindowInfo { Process = "notepad", Title = "Untitled - Notepad" };
        var body = new ElementTarget { Process = "notepad", ControlType = "Edit", Name = "Text editor", AutomationId = "15" };
        var save = new ElementTarget { Process = "notepad", ControlType = "Button", Name = "Save", AutomationId = "save" };

        var recording = new Recording
        {
            Machine = "test",
            StartedAt = DateTimeOffset.UtcNow,
            Events =
            {
                new RecordedEvent { TsMs = 0, Kind = EventKind.Launch, Process = "notepad.exe" },
                new RecordedEvent { TsMs = 10, Kind = EventKind.KeyText, Element = body, Text = "hello from Dastur", Window = window },
                new RecordedEvent { TsMs = 20, Kind = EventKind.Click, Element = save, Window = window },
            },
        };

        var skill = new SkillCompiler().Compile(recording, new CompileOptions { Name = "Save a note" });
        library.Save(skill);

        // One run in the history, with the decision that explains it, so the picture shows what a person would
        // actually read rather than an empty state.
        new Dastur.Core.History.SkillHistory(Path.Combine(root, "history")).Append(skill, new Dastur.Core.Replay.RunResult
        {
            Verified = true,
            TotalMs = 438,
            Decisions =
            {
                new Dastur.Core.Policy.StepDecision
                {
                    StepIndex = 3,
                    Step = "invoke Button \"Save\"",
                    Rule = "geometry",
                    Confidence = 0.99,
                    Reason = "the Save button is at 1146,88 on 1920x1080, exactly where the skill put it",
                },
            },
            Steps = { new Dastur.Core.Replay.StepOutcome { Index = 0, Step = "launch notepad.exe", Ok = true, ElapsedMs = 40 } },
            Assertions = { new Dastur.Core.Replay.AssertionOutcome { Assertion = "WindowPresent(\"Untitled - Notepad\")", Ok = true } },
        }, DateTimeOffset.UtcNow.AddMinutes(-4), "a Windows PC");

        return library;
    }

    [Fact]
    public void The_window_opens_and_draws_the_library()
    {
        var shot = Environment.GetEnvironmentVariable("DASTUR_WINDOW_SHOT")
                   ?? Path.Combine(Path.GetTempPath(), "dastur-window.png");
        var library = Seeded();

        string? written = null;
        int? cards = null;
        Exception? failure = null;
        var finished = new ManualResetEventSlim();

        var thread = new Thread(() =>
        {
            try
            {
                ApplicationConfiguration.Initialize();
                using var form = new MainForm(library, shot);
                // Quit, not Close: closing the window hides it to the tray now, on purpose, so that a hotkey keeps
                // working after a person closes the window. A test that closed the window would wait for a program
                // that is still running.
                form.Captured += path =>
                {
                    written = path;
                    cards = form.CardCount;
                    form.BeginInvoke(new Action(() => form.Quit()));
                };
                var timeout = new System.Windows.Forms.Timer { Interval = 45_000 };
                timeout.Tick += (_, _) => { timeout.Stop(); form.Quit(); };
                timeout.Start();
                Application.Run(form);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                finished.Set();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        Assert.True(finished.Wait(TimeSpan.FromSeconds(60)), "the window never closed; WebView2 may not have started");
        Assert.Null(failure);
        Assert.NotNull(written);

        if (written!.EndsWith(".error.txt", StringComparison.Ordinal))
            Assert.Fail("the window could not be captured: " + File.ReadAllText(written));

        var bytes = File.ReadAllBytes(written);
        Assert.True(bytes.Length > 20_000, $"the picture is only {bytes.Length} bytes, which is a blank window");
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes.Take(4).ToArray());
        Assert.Equal(1, cards);
    }
}
