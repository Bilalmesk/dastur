using System.Diagnostics;
using Dastur.Core.History;
using Dastur.Core.Input;
using Dastur.Core.Model;
using Dastur.Core.Store;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// Proves the scheduled path with Windows' own scheduler rather than by reading the code: a real task is
/// created, run once by the scheduler, and the skill's history has to show a run that says it was scheduled.
/// The run itself may fail on a machine with no interactive desktop; what must not fail is the record saying
/// where the run came from.
/// </summary>
[Collection("desktop")]
public class ScheduledRunTests
{
    private readonly ITestOutputHelper _out;

    public ScheduledRunTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public void A_task_run_by_windows_records_that_it_was_scheduled()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-sched-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);

        var target = Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");
        Assert.True(File.Exists(target), $"the test target is not next to the tests: {target}");

        var skill = new Skill
        {
            Id = "scheduled-check",
            Name = "scheduled check",
            Steps =
            {
                new Step { Index = 0, Kind = StepKind.Launch, Text = target, WindowTitle = "Dastur Target", TimeoutMs = 20000 },
                new Step { Index = 1, Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = "Dastur Target" }, TimeoutMs = 20000 },
            },
            Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Dastur Target" } },
        };
        SkillStore.Save(skill, Path.Combine(root, skill.Id + ".json"));

        var cli = FindCli();
        _out.WriteLine($"cli: {cli}");
        _out.WriteLine($"library: {root}");

        var scheduler = new WindowsScheduler();
        var created = scheduler.Create(skill.Id, new ScheduleSpec { Kind = "daily", At = "09:00" }, cli, root, out var detail);
        Assert.True(created, $"schtasks refused to create the task: {detail}");
        _out.WriteLine($"task created: {detail}");

        try
        {
            var started = Process.Start(new ProcessStartInfo("schtasks.exe")
            {
                ArgumentList = { "/Run", "/TN", WindowsScheduler.TaskName(skill.Id) },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            Assert.NotNull(started);
            var runOutput = started!.StandardOutput.ReadToEnd() + started.StandardError.ReadToEnd();
            started.WaitForExit(20000);
            _out.WriteLine($"schtasks /Run: exit {started.ExitCode} {runOutput.Trim()}");

            var history = new SkillHistory(Path.Combine(root, "history"));
            var deadline = DateTime.UtcNow.AddSeconds(90);
            RunRecord? record = null;
            while (DateTime.UtcNow < deadline)
            {
                record = history.Read(skill.Id).LastOrDefault();
                if (record is not null) break;
                Thread.Sleep(1000);
            }

            Assert.NotNull(record);
            _out.WriteLine($"scheduled run: {record!.Status} in {record.TotalMs} ms, trigger {record.Trigger}, machine {record.Machine}");

            Assert.Equal("schedule", record.Trigger);
            Assert.False(string.IsNullOrEmpty(record.Machine));
        }
        finally
        {
            scheduler.Delete(skill.Id, out var removed);
            _out.WriteLine($"task removed: {removed}");
        }
    }

    /// <summary>The CLI built by the same solution, found by walking up to the repository root.</summary>
    private static string FindCli()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Dastur.sln"))) dir = dir.Parent;
        if (dir is null) throw new InvalidOperationException("could not find the repository root from the test directory");

        var cli = Path.Combine(dir.FullName, "src", "Dastur.Cli", "bin", "Debug", "net9.0-windows", "dastur.exe");
        if (!File.Exists(cli)) throw new InvalidOperationException($"the CLI is not built: {cli}");
        return cli;
    }
}
