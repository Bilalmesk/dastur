using System.Diagnostics;
using System.Runtime.InteropServices;
using Dastur.Core.Model;
using Dastur.Core.Targeting;
using Dastur.Windows;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// Does a click on a field actually put the keyboard there?
///
/// The live model leg's 3b typed into Title, then clicked Body, and stopped without ever typing into it. That was being
/// read as the model repeating a click. It is equally consistent with the click landing and the field not taking the
/// focus, or taking it and losing it before a keystroke could arrive - and those would be the app's faults, with a model
/// blamed for something it cannot do. So this asks the question with no model in it: click the field through the same
/// path a run uses, then read which element Windows says has the keyboard, then send one keystroke and see where it
/// landed.
///
/// The second test is the control for the first: it proves that a keystroke sent this way lands in this harness at all.
/// Without it, a failure in the first test would be as likely to be the harness as the app.
/// </summary>
[Collection("desktop")]
public class FocusAfterClickTests
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private readonly ITestOutputHelper _out;

    public FocusAfterClickTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe => Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");

    private static void KillLeftovers()
    {
        foreach (var process in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { process.Kill(true); process.WaitForExit(3000); } catch { }
        }
    }

    private static Process StartTarget()
    {
        KillLeftovers();
        var target = Process.Start(new ProcessStartInfo(TargetExe) { UseShellExecute = false });
        Assert.NotNull(target);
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
        return target;
    }

    private static ElementTarget Field(string name) =>
        new() { Process = "Dastur.TestTarget", ControlType = "Edit", Name = name };

    /// <summary>Which element Windows says has the keyboard, in words a failure can print.</summary>
    private static (string Name, string Type, int ProcessId) Focused()
    {
        using var automation = new UIA3Automation();
        var focused = automation.FocusedElement();
        if (focused is null) return ("(nothing has the keyboard)", "", 0);
        return (focused.Properties.Name.ValueOrDefault ?? "(no name)",
                focused.Properties.ControlType.ValueOrDefault.ToString(),
                focused.Properties.ProcessId.ValueOrDefault);
    }

    [Fact]
    public void A_click_on_the_body_field_puts_the_keyboard_there_and_a_keystroke_lands_in_it()
    {
        var target = StartTarget();
        try
        {
            using var resolver = new UiaResolver();
            var body = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" };
            var found = ElementMatcher.Choose(body, resolver.Find(body));
            Assert.NotNull(found.Element);

            // The click, through the same resolver the app's own steps use.
            Assert.True(resolver.Invoke(found.Element!, out var clickDetail), "the click on Body was refused: " + clickDetail);
            Thread.Sleep(150);

            var focused = Focused();
            _out.WriteLine($"after clicking Body the keyboard is in '{focused.Name}' ({focused.Type}) of process {focused.ProcessId}");
            _out.WriteLine($"the target is process {target.Id}");

            // The claim: the click put the keyboard in the field it clicked. A failure names what really had it, so the
            // next reader is not left to guess between "the app cannot focus" and "something else took it".
            Assert.True(focused.ProcessId == target.Id && string.Equals(focused.Name, "Body", StringComparison.OrdinalIgnoreCase),
                $"the click on Body left the keyboard in '{focused.Name}' ({focused.Type}) of process {focused.ProcessId}, " +
                $"and the target is process {target.Id} - so a keystroke after that click would not have gone into Body");

            // And a keystroke sent now lands in it.
            System.Windows.Forms.SendKeys.SendWait("hi");
            Thread.Sleep(400);
            var held = resolver.ValueOf(found.Element!) ?? "";
            _out.WriteLine($"after one keystroke, Body holds '{held}'");
            Assert.Contains("hi", held);
        }
        finally
        {
            try { target.Kill(true); } catch { }
        }
    }

    [Fact]
    public void A_click_on_the_title_field_does_the_same_there_which_is_the_control_for_the_first_test()
    {
        // Without this, a failure in the first test could be the harness: a keystroke sent this way that lands nowhere
        // would look exactly like an app that cannot focus. This proves the keystroke lands where the click put it.
        var target = StartTarget();
        try
        {
            using var resolver = new UiaResolver();
            var title = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Title" };
            var found = ElementMatcher.Choose(title, resolver.Find(title));
            Assert.NotNull(found.Element);

            Assert.True(resolver.Invoke(found.Element!, out var clickDetail), "the click on Title was refused: " + clickDetail);
            Thread.Sleep(150);

            var focused = Focused();
            _out.WriteLine($"after clicking Title the keyboard is in '{focused.Name}' ({focused.Type}) of process {focused.ProcessId}");
            Assert.True(focused.ProcessId == target.Id && string.Equals(focused.Name, "Title", StringComparison.OrdinalIgnoreCase),
                $"the click on Title left the keyboard in '{focused.Name}' ({focused.Type}) of process {focused.ProcessId}, " +
                $"and the target is process {target.Id}");

            System.Windows.Forms.SendKeys.SendWait("yo");
            Thread.Sleep(400);
            var held = resolver.ValueOf(found.Element!) ?? "";
            _out.WriteLine($"after one keystroke, Title holds '{held}'");
            Assert.Contains("yo", held);
        }
        finally
        {
            try { target.Kill(true); } catch { }
        }
    }
}
