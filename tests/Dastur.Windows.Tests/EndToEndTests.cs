using System.Diagnostics;
using Dastur.Core.Compile;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Core.Targeting;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The bar for week one, run against a real window on a real Windows desktop: teach a task by doing it,
/// compile it, replay it, and only call it a success when the assertions hold. The tests are in one class
/// so they run one at a time, because they share a desktop.
/// </summary>
[Collection("desktop")]
public class EndToEndTests
{
    private readonly ITestOutputHelper _out;

    public EndToEndTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe =>
        Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");

    private static string SkillFile =>
        Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP") ?? Path.GetTempPath(), "dastur-e2e-skill.json");

    private static string OutputFile =>
        Environment.GetEnvironmentVariable("DASTUR_TARGET_OUT")
        ?? Path.Combine(Path.GetTempPath(), "dastur-target.txt");

    private static void KillLeftovers()
    {
        foreach (var p in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { p.Kill(true); p.WaitForExit(3000); } catch { }
        }
        if (File.Exists(OutputFile)) File.Delete(OutputFile);
    }

    private static Skill Teach()
    {
        using var recorder = new ScriptedRecorder("e2e");
        recorder.Launch(TargetExe, "Dastur Target");

        // Found the way a person would describe them, by name and type, so the test does not depend on a
        // particular automation id being exposed. Whatever it finds is what gets recorded.
        var body = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" };
        var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" };

        recorder.TypeInto(body, "hello from dastur");
        recorder.Click(save);

        var skill = new SkillCompiler().Compile(recorder.Recording, new CompileOptions
        {
            Name = "save a note",
            Assertions =
            {
                new Assertion { Kind = AssertionKind.FileExists, Value = OutputFile },
            },
        });
        return skill;
    }

    [Fact]
    public void A_taught_task_replays_and_verifies_in_under_two_seconds()
    {
        KillLeftovers();
        var skill = Teach();

        Assert.Contains(skill.Steps, s => s.Kind == StepKind.Launch);
        Assert.Contains(skill.Steps, s => s.Kind == StepKind.SetText && s.Text == "hello from dastur");
        Assert.Contains(skill.Steps, s => s.Kind == StepKind.Invoke);
        Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.WindowPresent && a.Value.Contains("Dastur Target"));
        Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.FileExists);

        var problems = SkillStore.Validate(skill);
        Assert.Empty(problems);

        SkillStore.Save(skill, SkillFile);

        // Close the instance the task was taught in and drop its output, so the replay starts from a clean
        // desktop with exactly one window to find.
        KillLeftovers();

        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop());
        var result = engine.Run(skill);

        foreach (var step in result.Steps)
            _out.WriteLine($"step {step.Index}: {step.Step} -> {(step.Ok ? "ok" : "FAIL")} in {step.ElapsedMs} ms ({step.Detail})");
        foreach (var assertion in result.Assertions)
            _out.WriteLine($"assert {assertion.Assertion} -> {(assertion.Ok ? "ok" : "FAIL")} ({assertion.Detail})");
        _out.WriteLine($"REPLAY TOTAL: {result.TotalMs} ms");

        Assert.True(result.Verified, $"run failed at {result.FailedAt}: {result.Reason}");
        Assert.True(File.Exists(OutputFile), "the skill said it saved, but the file is not there");
        Assert.Equal("hello from dastur", File.ReadAllText(OutputFile));
        Assert.True(result.TotalMs < 2000, $"replay took {result.TotalMs} ms, which is over the 2000 ms bar");
    }

    [Fact]
    public void A_skill_that_cannot_find_its_control_fails_instead_of_pretending()
    {
        KillLeftovers();
        var skill = Teach();
        KillLeftovers();

        var save = skill.Steps.First(s => s.Kind == StepKind.Invoke);
        save.Target!.Name = "Save everything";
        save.Target.AutomationId = "no-such-button";

        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop());
        var result = engine.Run(skill);

        foreach (var step in result.Steps)
            _out.WriteLine($"step {step.Index}: {step.Step} -> {(step.Ok ? "ok" : "FAIL")} ({step.Detail})");
        _out.WriteLine($"result: {result.Status} at {result.FailedAt}: {result.Reason}");

        Assert.False(result.Verified);
        Assert.Equal("failed", result.Status);
        Assert.NotNull(result.FailedAt);
        Assert.False(File.Exists(OutputFile), "a failed run must not have saved anything");
    }

    [Fact]
    public void A_skill_recorded_in_another_run_replays_here()
    {
        var path = Environment.GetEnvironmentVariable("DASTUR_SKILL_PATH");
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            _out.WriteLine("DASTUR_SKILL_PATH is not set, so there is no skill from another machine to replay.");
            return;
        }

        KillLeftovers();
        var skill = SkillStore.Load(path);
        _out.WriteLine($"replaying {skill.Name}, recorded on {skill.RecordedOn.Machine}");

        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop());
        var result = engine.Run(skill);

        foreach (var step in result.Steps)
            _out.WriteLine($"step {step.Index}: {step.Step} -> {(step.Ok ? "ok" : "FAIL")} in {step.ElapsedMs} ms");
        _out.WriteLine($"REPLAY TOTAL ON A FRESH MACHINE: {result.TotalMs} ms");

        Assert.True(result.Verified, $"run failed at {result.FailedAt}: {result.Reason}");
        Assert.True(result.TotalMs < 2000, $"replay took {result.TotalMs} ms, over the 2000 ms bar");
        Assert.Equal("hello from dastur", File.ReadAllText(OutputFile));
    }

    [Fact]
    public void A_renamed_button_is_healed_on_a_real_window_and_the_run_says_so()
    {
        KillLeftovers();
        var skill = Teach();
        KillLeftovers();

        var save = skill.Steps.First(s => s.Kind == StepKind.Invoke);
        save.Target!.Name = "Save everything";
        save.Target.AutomationId = "no-such-button";

        var healer = new PickingHealer("Save note");
        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop(), null, healer, new ScreenCapture());
        var result = engine.Run(skill);

        foreach (var heal in result.Healing)
            _out.WriteLine($"heal step {heal.StepIndex}: {heal.Decision} {heal.Confidence:0.00} " +
                           $"{heal.Wanted} -> {heal.Proposed ?? "nothing"} ({heal.Candidates} candidates) {heal.Reason}");
        _out.WriteLine($"result: {result.Status} in {result.TotalMs} ms");

        Assert.True(healer.SawScreenshot, "the healer was given no picture of the screen");
        Assert.True(result.Verified, $"run failed at {result.FailedAt}: {result.Reason}");
        Assert.True(result.Healed);
        Assert.Equal("verified-healed", result.Status);
        Assert.True(File.Exists(OutputFile), "the healed run said it saved, but the file is not there");
        Assert.Equal("hello from dastur", File.ReadAllText(OutputFile));
    }

    [Fact]
    public void A_destructive_step_is_never_healed_without_the_person()
    {
        KillLeftovers();
        var skill = Teach();
        KillLeftovers();

        var save = skill.Steps.First(s => s.Kind == StepKind.Invoke);
        save.Target!.Name = "Save everything";
        save.Target.AutomationId = "no-such-button";
        save.Destructive = true;

        var healer = new PickingHealer("Save note");
        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop(), null, healer, new ScreenCapture());
        var result = engine.Run(skill);

        _out.WriteLine($"result: {result.Status} at {result.FailedAt}: {result.Reason}");

        Assert.False(result.Verified);
        Assert.True(result.Paused);
        Assert.Equal("paused", result.Status);
        Assert.Contains("destructive", result.Reason);
        Assert.False(File.Exists(OutputFile), "a paused run must not have saved anything");
    }
}

/// <summary>Picks the control whose name contains the given text, and remembers whether it was shown a picture.</summary>
internal sealed class PickingHealer : Dastur.Core.Healing.IHealer
{
    private readonly string _nameContains;
    public bool SawScreenshot { get; private set; }

    public PickingHealer(string nameContains) => _nameContains = nameContains;

    public Dastur.Core.Healing.HealProposal? Propose(Dastur.Core.Healing.HealRequest request)
    {
        SawScreenshot = request.ScreenshotPng is { Length: > 0 };
        var pick = request.Candidates.FirstOrDefault(c =>
            c.Target.Name?.Contains(_nameContains, StringComparison.OrdinalIgnoreCase) == true &&
            c.Target.ControlType == "Button");
        return new Dastur.Core.Healing.HealProposal
        {
            Target = pick?.Target,
            Confidence = pick is null ? 0.2 : 0.95,
            Rationale = pick is null ? "nothing on screen looks like it" : "the only button that saves",
            Model = "picking-healer",
        };
    }
}
