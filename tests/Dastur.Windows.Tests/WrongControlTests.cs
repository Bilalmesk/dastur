using System.Diagnostics;
using System.Runtime.InteropServices;
using Dastur.Core.Ask;
using Dastur.Core.Model;
using Dastur.Core.Targeting;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// What happens when an answer picks a control that is on the screen and is the wrong one.
///
/// This is the claim a leg in the installer workflow was written to prove and never did: it went red six times and every
/// one of the six was the fixture guessing at a screen it did not own - a setup wizard instead of Notepad, a terminal
/// instead of an editor, a control list parsed with a pattern a real screen does not match. The claim itself was never
/// in doubt and it is the one the product's safety rests on: a run that used the wrong control must not report the
/// person's task as done, must not name a cause it cannot know, and must not leave the wrong thing changed.
///
/// So the window is one this repository owns - the test target - and the wrong control is a real one on it: the passcode
/// field. It exists, it takes the words, and it is not the body field the goal named. Because it masks what it holds,
/// the words are not on the screen afterwards either, which is exactly the case where the app has to say the task was
/// not done rather than find its own text and call it a success.
/// </summary>
[Collection("desktop")]
public class WrongControlTests
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private const string Words = "hello from the window";

    private const string Goal = "put the words \"hello from the window\" into the body field";

    private readonly ITestOutputHelper _out;

    public WrongControlTests(ITestOutputHelper output) => _out = output;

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

    [Fact]
    public void An_answer_that_uses_the_wrong_field_is_not_reported_as_done()
    {
        KillLeftovers();
        // The three-field window, on purpose: the passcode field is the wrong control that exists, and the body field is
        // the one the goal named. The one-field mode would leave nothing to be wrong about.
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

            var passcode = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Passcode" };
            var found = resolver.Find(passcode);
            Assert.True(found.Any(c => string.Equals(c.Target.Name, "Passcode", StringComparison.OrdinalIgnoreCase)),
                "the target's passcode field is not on the screen, so there is no wrong control to use: " +
                string.Join(" | ", found.Take(12).Select(c => (c.Target.ControlType ?? "?") + ":" + (c.Target.Name ?? ""))));

            var session = new AskSession(resolver, new WinDesktop(), new AskOptions { MaxSteps = 4 },
                () => observer.ForegroundWindow(), null, () => observer.Controls());

            // An answer that never gets better: the words go into the wrong field, and then it tries the same thing
            // again. Nothing it does can make the goal true, which is the case a person meets when a model has picked
            // the wrong control and is sure about it.
            var result = session.Run(Goal, _ => new AskAction
            {
                Kind = AskActionKind.SetText,
                Target = passcode,
                Text = Words,
                Why = "the field that is there",
            });

            foreach (var step in result.Steps)
                _out.WriteLine($"step {step.Index}: {step.Action.Kind} {AskText.Plainly(step.Action)} " +
                               $"{(step.Executed ? "ok" : "not taken")} - {step.EvidenceSaid ?? step.Detail}");
            _out.WriteLine($"status {result.Status} ({result.ReasonCode}): {result.Message}");

            // The claim, in three parts, and the first is the one that costs a person their work.
            Assert.NotEqual(AskStatus.Done, result.Status);

            // And what it says must be true. The first run of this check found the app quoting the platform's refusal as
            // the field's content - "the field holds \"Access denied\"" - which is a fact about the read presented as a
            // fact about the field. A value it could not read is not a value it may quote; it says it cannot confirm.
            Assert.DoesNotContain("Access denied", result.Message);
            Assert.Contains("cannot confirm", result.Message, StringComparison.OrdinalIgnoreCase);
            // Nothing was saved, because nothing was pressed that saves.
            Assert.False(File.Exists(OutputFile), "a run that never did the task wrote a file anyway");

            // And the words went into the field that was used, not into the one the goal named: the body is still empty.
            var body = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" };
            var bodyFound = ElementMatcher.Choose(body, resolver.Find(body));
            Assert.NotNull(bodyFound.Element);
            Assert.True(string.IsNullOrEmpty(resolver.ValueOf(bodyFound.Element!)),
                $"the body field holds '{resolver.ValueOf(bodyFound.Element!)}', so the words went into the right field " +
                "and this test did not prove what it says it does");
        }
        finally
        {
            try { target?.Kill(true); } catch { }
            KillLeftovers();
        }
    }
}
