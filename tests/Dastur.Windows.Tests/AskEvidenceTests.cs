using System.Diagnostics;
using System.Runtime.InteropServices;
using Dastur.Core.Ask;
using Dastur.Core.Model;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The ask's own evidence, against a real window: the app decides a run is finished from what the person said success
/// would look like, and that decision has to be made about a screen, not about a fake.
///
/// The runner found this the hard way. A 3b model pressed Save over and over without ever typing; the app typed the
/// person's own words into the one field, the Save wrote them to the file, the target's status line said "Saved to ..."
/// - and the app called the run stuck, because it looked for the words in a field that a save had cleared. This test
/// drives exactly that: a model that only ever presses Save, on a window with one field to put the words in.
/// </summary>
[Collection("desktop")]
public class AskEvidenceTests
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private const string Goal =
        "put the words \"hello from the window\" into the body field and press Save note - " +
        "you will know it worked when the status line says it saved";

    private readonly ITestOutputHelper _out;

    public AskEvidenceTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe => Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");

    private static string OutputFile =>
        Environment.GetEnvironmentVariable("DASTUR_TARGET_OUT")
        ?? Path.Combine(Path.GetTempPath(), "dastur-target.txt");

    private static void KillLeftovers()
    {
        foreach (var process in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { process.Kill(true); process.WaitForExit(3000); } catch { }
        }
        if (File.Exists(OutputFile)) File.Delete(OutputFile);
    }

    /// <summary>
    /// The case the live model leg measured, as a stub: the answer is right, one step types the person's words into the
    /// field the goal named, and the save writes them. It is here so that the one-step path stays covered when the live
    /// leg moves on to a harder case - a stub costs a second and a model download costs a gigabyte, and the thing worth
    /// paying for with a real model is the case a person would notice.
    /// </summary>
    [Fact]
    public void A_one_step_answer_that_types_the_words_and_presses_save_is_done_and_the_file_holds_them()
    {
        KillLeftovers();
        var target = Process.Start(new ProcessStartInfo(TargetExe) { UseShellExecute = false });
        Assert.NotNull(target);

        try
        {
            var clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < 20000)
            {
                target!.Refresh();
                if (target.MainWindowHandle != IntPtr.Zero) break;
                Thread.Sleep(100);
            }
            Assert.True(target!.MainWindowHandle != IntPtr.Zero, "the test target never showed a window");
            SetForegroundWindow(target.MainWindowHandle);
            Thread.Sleep(400);

            using var observer = new UiaObserver();
            using var resolver = new UiaResolver();
            var session = new AskSession(resolver, new WinDesktop(), new AskOptions { MaxSteps = 6 },
                () => observer.ForegroundWindow(), null, () => observer.Controls());

            // The answer a good model gives: the field the goal named, then the button. It names the body explicitly,
            // so the app does not have to choose between the three fields on this window - choosing is the person's.
            var body = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" };
            var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" };
            var answer = new[]
            {
                new AskAction { Kind = AskActionKind.SetText, Target = body, Text = "hello from a stub" },
                new AskAction { Kind = AskActionKind.Click, Target = save },
            };
            var i = 0;

            var result = session.Run(
                "put the words \"hello from a stub\" into the body field and press Save note - you will know it worked " +
                "when the status line says it saved",
                _ => answer[Math.Min(i++, answer.Length - 1)]);

            foreach (var step in result.Steps)
                _out.WriteLine($"step {step.Index}: {step.Action.Kind} {AskText.Plainly(step.Action)} " +
                               $"{(step.Executed ? "ok" : "not taken")} - {step.EvidenceSaid ?? step.Detail}");
            _out.WriteLine($"status {result.Status}: {result.Message}");

            Assert.Equal(AskStatus.Done, result.Status);
            Assert.True(File.Exists(OutputFile), "the run said it worked and the file the save writes is not there");
            Assert.Equal("hello from a stub", File.ReadAllText(OutputFile));
        }
        finally
        {
            try { target?.Kill(true); } catch { }
            KillLeftovers();
        }
    }

    [Fact]
    public void A_save_that_works_ends_the_run_even_though_the_model_only_ever_presses_save()
    {
        KillLeftovers();
        // One field, because that is the window the app types a person's words into by itself: with two or more, which
        // one to fill is a decision and a decision is the person's. The target grew a title field and a passcode field
        // for other tests, and this test kept starting the same program, so for hours it ran against a three-field
        // window where the app correctly refused - and the red was read as a flaky leg rather than as this.
        var target = Process.Start(new ProcessStartInfo(TargetExe, "--one-field") { UseShellExecute = false });
        Assert.NotNull(target);
        try
        {
            // Waits for the window rather than sleeping at it: what the ask needs is a window to act on, and how long
            // that takes is the machine's business.
            var clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < 20000)
            {
                target!.Refresh();
                if (target.MainWindowHandle != IntPtr.Zero) break;
                Thread.Sleep(100);
            }
            Assert.True(target!.MainWindowHandle != IntPtr.Zero, "the test target never showed a window");
            SetForegroundWindow(target.MainWindowHandle);
            Thread.Sleep(400);

            using var observer = new UiaObserver();
            using var resolver = new UiaResolver();

            // The window the run reads has to be the program it is working on. This is the line that was wrong: the
            // process name "Dastur.TestTarget" was read as a file name with an extension, so it matched this app's own
            // process and every judgement was made about Dastur's window instead of the target's.
            var pinned = observer.ControlsFor("Dastur.TestTarget", "Dastur Target");
            Assert.True(pinned.Any(c => string.Equals(c.Name, "Save note", StringComparison.OrdinalIgnoreCase)),
                "reading the target's own window gave: " +
                string.Join(" | ", pinned.Take(10).Select(c => (c.ControlType ?? "?") + ":" + (c.Name ?? ""))));
            var session = new AskSession(resolver, new WinDesktop(), new AskOptions { MaxSteps = 8 },
                () => observer.ForegroundWindow(), null, () => observer.Controls());

            var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" };
            var result = session.Run(Goal, _ => new AskAction { Kind = AskActionKind.Click, Target = save });

            foreach (var step in result.Steps)
                _out.WriteLine($"step {step.Index}: {step.Action.Kind} {AskText.Plainly(step.Action)} " +
                               $"{(step.Executed ? "ok" : "not taken")} - {step.EvidenceSaid ?? step.Detail}");
            _out.WriteLine($"status {result.Status}: {result.Message}");

            Assert.Equal(AskStatus.Done, result.Status);
            Assert.Contains("saved", result.Message, StringComparison.OrdinalIgnoreCase);
            Assert.True(File.Exists(OutputFile), "the save never wrote the note");
            Assert.Contains("hello from the window", File.ReadAllText(OutputFile));
        }
        finally
        {
            try { target?.Kill(true); } catch { }
            KillLeftovers();
        }
    }
}
