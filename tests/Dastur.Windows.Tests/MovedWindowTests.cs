using System.Diagnostics;
using System.Runtime.InteropServices;
using Dastur.Core.Model;
using Dastur.Core.Policy;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// A window that moved, with the control still in the same place inside it.
///
/// The engine's unit tests hold this rule against a fake screen. ALGORITHM.md has said since it was written that the
/// Windows run showing a moved window landing on rule 1 was in flight, and STATUS said the opposite - that a per-control
/// anchor was not stored at all. Both cannot be right, so this asks the question on a real window: record the button
/// where it is, move the window, and require the decision to be the anchor's, with the sentence that says so.
///
/// What makes it a proof and not a rehearsal: the window really moves, the controls come from UI Automation, and the
/// step is run by the same engine a person's skill is run by.
/// </summary>
[Collection("desktop")]
public class MovedWindowTests
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private readonly ITestOutputHelper _out;

    public MovedWindowTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe => Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");

    private static string OutputFile =>
        Environment.GetEnvironmentVariable("DASTUR_TARGET_OUT")
        ?? Path.Combine(Path.GetTempPath(), "dastur-target.txt");

    [Fact]
    public void A_control_that_stayed_put_inside_its_window_is_found_by_its_anchor_after_the_window_moves()
    {
        foreach (var leftover in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { leftover.Kill(true); leftover.WaitForExit(3000); } catch { }
        }
        if (File.Exists(OutputFile)) File.Delete(OutputFile);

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

            using var resolver = new UiaResolver();
            var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" };
            var found = ElementMatcher.Choose(save, resolver.Find(save));
            Assert.NotNull(found.Element);
            var recorded = found.Element!.Target.LastBounds;
            Assert.NotNull(recorded);
            var frame = resolver.WindowBoundsOf(found.Element!);
            Assert.NotNull(frame);

            // What the compiler stores: where the control sits inside its window.
            var anchorX = recorded!.X - frame!.X;
            var anchorY = recorded.Y - frame.Y;
            _out.WriteLine($"the window is at {frame.X},{frame.Y} and the button at {recorded.X},{recorded.Y}, " +
                           $"which is {anchorX},{anchorY} inside it");

            // The skill as it would have been recorded there: the button at the place it was, with its anchor.
            var screen = new WinDesktop().Screen;
            var skill = new Skill
            {
                Id = "moved-window",
                Name = "save a note after the window moved",
                RecordedOn = new RecordedOn { ScreenWidth = screen.Width, ScreenHeight = screen.Height, DpiScale = screen.DpiScale },
                Steps =
                {
                    new Step
                    {
                        Index = 0,
                        Kind = StepKind.Invoke,
                        Target = new ElementTarget
                        {
                            Process = "Dastur.TestTarget",
                            ControlType = "Button",
                            Name = "Save note",
                            AutomationId = found.Element.Target.AutomationId,
                            LastBounds = new Bounds { X = recorded.X, Y = recorded.Y, Width = recorded.Width, Height = recorded.Height },
                            AnchorX = anchorX,
                            AnchorY = anchorY,
                        },
                    },
                },
                Assertions = { new Assertion { Kind = AssertionKind.FileExists, Value = OutputFile } },
            };

            // Move the window. The control moves with it on the screen, and stays where it was inside the window -
            // which is the whole case: a skill recorded before the move must still find it.
            Assert.True(resolver.MoveWindowOf(found.Element!, -120, -90), "the window could not be moved, so nothing here is a moved window");
            Thread.Sleep(700);

            var movedTo = resolver.WindowBoundsOf(found.Element!);
            _out.WriteLine($"after the move the window is at {movedTo?.X},{movedTo?.Y}");
            Assert.NotNull(movedTo);
            Assert.NotEqual(frame.X, movedTo!.X);

            var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop());
            var result = engine.Run(skill);

            foreach (var step in result.Steps)
                _out.WriteLine($"step {step.Index}: {step.Step} -> {(step.Ok ? "ok" : "FAIL")} in {step.ElapsedMs} ms ({step.Detail})");
            var decision = result.Decisions.FirstOrDefault();
            Assert.NotNull(decision);
            _out.WriteLine($"the decision: rule {decision!.Rule} at {decision.Confidence}, kind {decision.Why?.Kind}: {decision.Reason}");

            Assert.True(result.Verified, "the run did not verify after the window moved: " + result.Reason);
            Assert.Equal("geometry", decision.Rule);
            Assert.Equal("window-moved", decision.Why?.Kind);
            Assert.Contains("the window moved", decision.Reason);
            Assert.Equal($"{anchorX},{anchorY}", decision.Why?.Where);
            Assert.True(File.Exists(OutputFile), "the button was pressed and no file was written, so the click landed somewhere else");
        }
        finally
        {
            try { target?.Kill(true); } catch { }
        }
    }
}
