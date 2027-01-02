using System.Diagnostics;
using System.Runtime.InteropServices;
using Dastur.Core.Learning;
using Dastur.Core.Model;
using Dastur.Core.Targeting;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The watch, turned on from a terminal.
///
/// The window's switch is proved by ObserveTests; the command line's own way in - `dastur observe --on` - has been
/// reachable and unproven, and STATUS has said so. This runs the real executable from a process, the way a person runs
/// it in a terminal, does the same short task three times in another window with real input, and requires the
/// suggestion to appear on disk. Then it stops the watch the way the command says to, with the hotkey, and requires the
/// process to end.
///
/// The pause that ends one task is a setting (`--gap-ms`) for the same reason the window has one: ninety seconds is
/// right for a person and impossible for a check.
/// </summary>
[Collection("desktop")]
public class ObserveCliTests
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private readonly ITestOutputHelper _out;

    public ObserveCliTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe => Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");
    /// <summary>
    /// The command line's own executable, from the folder the test build copies it into. It is not beside the tests
    /// because its assembly is named "dastur", the same as the app's, and a reference would overwrite the app's.
    /// </summary>
    private static string CliExe => Path.Combine(AppContext.BaseDirectory, "cli", "dastur.exe");

    [Fact]
    public void The_watch_turned_on_from_a_terminal_sees_the_same_task_three_times_and_writes_a_suggestion()
    {
        Assert.True(File.Exists(CliExe), $"the command line is not beside the tests, so there is nothing to run: {CliExe}");

        var library = Path.Combine(Path.GetTempPath(), "dastur-observe-cli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(library);
        var suggestions = Path.Combine(library, "suggestions");

        foreach (var process in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { process.Kill(true); } catch { }
        }

        var cli = Process.Start(new ProcessStartInfo(CliExe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            ArgumentList = { "observe", "--on", "--library", library, "--gap-ms", "700", "--after", "3" },
        });
        Assert.NotNull(cli);

        var target = Process.Start(new ProcessStartInfo(TargetExe) { UseShellExecute = false });
        Assert.NotNull(target);

        try
        {
            // The command has to say it is watching before anything it sees can be believed: a recorder that never
            // started would look exactly like a person who did nothing. Read the output as it arrives - a blocking
            // ReadLine on a process that has printed nothing yet hangs, and that hang looks the same as a silence.
            var said = new System.Text.StringBuilder();
            var complained = new System.Text.StringBuilder();
            cli!.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (said) said.AppendLine(e.Data); };
            // Its complaints too: a command that refuses its own arguments says why on the error stream, and a check
            // that only reads the ordinary output reports an empty silence instead of the reason.
            cli.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (complained) complained.AppendLine(e.Data); };
            cli.BeginOutputReadLine();
            cli.BeginErrorReadLine();
            var clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < 30000)
            {
                lock (said) { if (said.ToString().Contains("watching", StringComparison.OrdinalIgnoreCase)) break; }
                if (cli.HasExited) break;
                Thread.Sleep(200);
            }
            string spoken, trouble;
            lock (said) spoken = said.ToString();
            lock (complained) trouble = complained.ToString();
            _out.WriteLine($"the command line said: {spoken.Trim()}");
            if (trouble.Trim().Length > 0) _out.WriteLine($"and complained: {trouble.Trim()}");
            Assert.True(spoken.Contains("watching", StringComparison.OrdinalIgnoreCase),
                $"the command line never said it was watching. It exited: {cli.HasExited}" +
                (cli.HasExited ? $" with code {cli.ExitCode}" : "") +
                $". It said: '{spoken.Trim()}'. It complained: '{trouble.Trim()}'");

            var windowClock = Stopwatch.StartNew();
            while (windowClock.ElapsedMilliseconds < 20000)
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
            var body = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" };
            var saveFound = ElementMatcher.Choose(save, resolver.Find(save));
            var bodyFound = ElementMatcher.Choose(body, resolver.Find(body));
            Assert.NotNull(saveFound.Element);
            Assert.NotNull(bodyFound.Element);

            var input = new WinInput();
            void Click(FoundElement element)
            {
                // Where the control is on the screen, from the observation that found it. A click anywhere else is a
                // click on something else, and the watch would then be proved on the wrong task.
                var box = element.Target.LastBounds;
                Assert.NotNull(box);
                input.Click(box!.X + box.Width / 2, box.Y + box.Height / 2);
            }

            // Three rounds of the same short task, each ended by a pause longer than the gap, so the watch sees three
            // tasks rather than one long one. The round is the one the window's own watch test uses - type into the
            // field, then press Save - because a task made only of clicks is not what a person does, and the first run
            // of this test did exactly that and the watch never had a task to see.
            for (var round = 1; round <= 3; round++)
            {
                Assert.True(resolver.Focus(bodyFound.Element!, out var focused), "could not put the cursor in the field: " + focused);
                Thread.Sleep(150);
                input.TypeText("note " + round);
                Thread.Sleep(200);
                Click(saveFound.Element!);
                _out.WriteLine($"round {round} of the task done");
                Thread.Sleep(1_200);
            }

            // And the suggestion, on disk, written by the command line rather than by the window.
            var deadline = Stopwatch.StartNew();
            SkillProposal? found = null;
            while (deadline.ElapsedMilliseconds < 45000 && found is null)
            {
                if (Directory.Exists(suggestions))
                {
                    var store = new ProposalStore(suggestions);
                    found = store.All().FirstOrDefault();
                }
                if (found is null) Thread.Sleep(500);
            }

            if (found is null)
            {
                // Stop it the way a person would and read what it says, so the failure carries the command's own account
                // rather than only the fact that a directory stayed empty.
                input.PressKeys(new[] { "ctrl", "alt", "q" });
                cli!.WaitForExit(10000);
                string everything, complaints;
                lock (said) everything = said.ToString();
                lock (complained) complaints = complained.ToString();
                Assert.Fail($"the command line watched and wrote no suggestion to {suggestions} after three rounds of the " +
                            $"same task. It said: '{everything.Trim()}'. It complained: '{complaints.Trim()}'");
            }
            _out.WriteLine($"the suggestion: {found!.Describe()} (seen {found.Seen})");
            Assert.True(found.Seen >= 3, $"the suggestion was made after {found.Seen} sighting(s), not three");
            Assert.Contains("Save", found.Skill.Name + " " + found.Why, StringComparison.OrdinalIgnoreCase);

            // And it stops when the person asks it to, with the key the command named.
            input.PressKeys(new[] { "ctrl", "alt", "q" });
            Assert.True(cli!.WaitForExit(15000), "the watch did not stop when the hotkey was pressed");
            _out.WriteLine($"the command line ended after the hotkey: {cli.ExitCode}");
        }
        finally
        {
            try { if (cli is { HasExited: false }) cli.Kill(true); } catch { }
            try { target?.Kill(true); } catch { }
            try { Directory.Delete(library, recursive: true); } catch { }
        }
    }
}
