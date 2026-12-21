using System.Diagnostics;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Core.Targeting;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The Teach button in the window has no command line behind it any more, so what it does has to be proven here: a
/// person's real keys and a real mouse click, caught by the global hook, compiled into a skill that can check itself.
///
/// This is the least proven path in the repository - the hook that watches a person's own typing - and it is now the
/// first thing a new person presses, which is why it is held to a real window rather than a scripted recorder.
/// </summary>
[Collection("desktop")]
public class TeachTests
{
    private const string Note = "hello from a hook";

    private readonly ITestOutputHelper _out;

    public TeachTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe => Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");

    private static string OutputFile =>
        Environment.GetEnvironmentVariable("DASTUR_TARGET_OUT") ?? Path.Combine(Path.GetTempPath(), "dastur-target.txt");

    private static void KillLeftovers()
    {
        foreach (var process in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { process.Kill(true); process.WaitForExit(3000); } catch { }
        }
        if (File.Exists(OutputFile)) File.Delete(OutputFile);
    }

    /// <summary>
    /// Waits until the recording holds what it is waiting for, and says how long that took. A sleep followed by one read
    /// measures the machine: the hook delivers events on its own thread, so a fixed pause is right on the machine it was
    /// written on and too short on a slower one.
    /// </summary>
    private static int WaitForEvents(HookRecorder recorder, Func<IReadOnlyList<RecordedEvent>, bool> done,
        string what, int timeoutMs = 10000)
    {
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < timeoutMs)
        {
            if (done(recorder.Recording.Events)) return (int)clock.ElapsedMilliseconds;
            Thread.Sleep(100);
        }
        throw new TimeoutException($"the hook never recorded {what} within {timeoutMs} ms; it recorded: " +
                                   string.Join("; ", recorder.Recording.Events.Take(20).Select(e => e.Kind.ToString())));
    }

    /// <summary>Waits for a file the app writes in answer to a click, and says how long it took.</summary>
    private static int WaitForFile(string path, string what, int timeoutMs = 10000)
    {
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < timeoutMs)
        {
            if (File.Exists(path)) return (int)clock.ElapsedMilliseconds;
            Thread.Sleep(100);
        }
        throw new TimeoutException($"{what} was never written within {timeoutMs} ms");
    }

    private static FoundElement WaitFor(ElementTarget want, UiaResolver resolver, int timeoutMs = 20000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            var match = ElementMatcher.Choose(want, resolver.Find(want));
            if (match.Status == MatchStatus.Unique && match.Element is not null) return match.Element;
            Thread.Sleep(150);
        }

        throw new TimeoutException($"the window never showed {want.Describe()}");
    }

    [Fact]
    public void A_task_taught_with_a_real_hand_compiles_into_a_skill_that_can_check_itself()
    {
        KillLeftovers();

        using var recorder = new HookRecorder();
        recorder.Start();

        new WinDesktop().Launch(TargetExe);
        using var resolver = new UiaResolver();

        var body = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" };
        var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" };

        var field = WaitFor(body, resolver);
        Assert.True(resolver.Focus(field, out var focused), "could not put the cursor in the field: " + focused);
        WaitForEvents(recorder, events => events.Any(e => e.Kind == EventKind.ElementFocus), "the field being focused");

        // Real typing and a real click, so the hook is what sees them, exactly as it would for a person.
        var input = new WinInput();
        input.TypeText(Note);
        WaitForEvents(recorder, events => events.Any(e => e.Kind == EventKind.KeyText), "the typing");

        var button = WaitFor(save, resolver);
        var bounds = button.Target.LastBounds;
        Assert.NotNull(bounds);
        input.Click(bounds!.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        // The hook sees the click before the app has finished acting on it, so the file the click should write is the
        // thing to wait for: a sleep here passed on the machine it was written on and left the assertion reading a file
        // that had not been written yet on a faster one.
        _out.WriteLine($"the note appeared {WaitForFile(OutputFile, "the note the click should have saved")} ms after the click");
        WaitForEvents(recorder, events => events.Any(e => e.Kind == EventKind.Click), "the click");

        recorder.Stop();
        var recording = recorder.Recording;

        _out.WriteLine($"the hook recorded {recording.Events.Count} event(s):");
        foreach (var recorded in recording.Events.Take(20)) _out.WriteLine("  " + recorded.Kind + " " + (recorded.Element?.Describe() ?? ""));

        Assert.True(recording.Events.Count > 0, "the hook recorded nothing while a real hand typed and clicked");
        Assert.True(File.Exists(OutputFile), "the click did not save the note, so there is nothing to teach from");

        var skill = new SkillCompiler().Compile(recording, new CompileOptions
        {
            Name = "save a note",
            Assertions = { new Assertion { Kind = AssertionKind.FileExists, Value = OutputFile } },
        });

        foreach (var step in skill.Steps) _out.WriteLine($"step {step.Index}: {step.Kind} {step.Describe()}");
        _out.WriteLine($"assertions: {string.Join("; ", skill.Assertions.Select(a => a.Describe()))}");

        // What the Teach button would have kept, and what the person would then be able to run.
        var problems = SkillStore.Validate(skill);
        Assert.Empty(problems);
        Assert.Contains(skill.Steps, s => s.Kind == StepKind.SetText && s.Text == Note);
        Assert.Contains(skill.Steps, s => s.Kind == StepKind.Invoke);

        // And it has to be runnable: the same skill, replayed on the same window, verified. The window stays open -
        // a skill taught from a window that was already there has no launch step in it, and the replay has to find
        // the window it was taught against.
        if (File.Exists(OutputFile)) File.Delete(OutputFile);
        using var replayResolver = new UiaResolver();
        var run = new ReplayEngine(replayResolver, new WinInput(), new WinDesktop()).Run(skill);
        _out.WriteLine($"replay of the taught skill: {run.Status} in {run.TotalMs} ms");

        Assert.True(run.Verified, $"the skill taught by hand did not replay: {run.FailedAt} {run.Reason}");
        Assert.Equal(Note, File.ReadAllText(OutputFile));
    }
}
