using System.Diagnostics;
using Dastur.Core.Ask;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Learning;
using Dastur.Core.Model;
using Dastur.Core.Library;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The one thing no stub can settle: what a real model actually does when it drives a real window, and whether
/// the work it did once is worth keeping. The model runs on the same machine at the endpoint Dastur already
/// defaults to, so this needs no key and no vendor.
///
/// Two tests. The first holds the run to being honest whatever the model does. The second asks the model to
/// finish, keeps what it did on the shelf, and then replays that skill with no model configured at all - the
/// whole loop, look, act, verify, remember, in one run.
/// </summary>
[Collection("desktop")]
public class LiveModelTests
{
    private const string Note = "hello from a model";

    private const string Goal =
        "Put the words \"hello from a model\" into the body field, then click Save note. " +
        "When it has worked, the status line under the button says it saved.";

    private readonly ITestOutputHelper _out;

    public LiveModelTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe => Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");

    private static string OutputFile =>
        Environment.GetEnvironmentVariable("DASTUR_TARGET_OUT") ?? Path.Combine(Path.GetTempPath(), "dastur-target.txt");

    private static string ReportFile =>
        Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP") ?? Path.GetTempPath(), "dastur-model-report.md");

    private sealed record Live(AskResult Result, PromotionResult Promotion, List<string> Trail, AskModelOptions Options, long Ms, bool SawTheScreen);

    private static void KillLeftovers()
    {
        foreach (var p in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { p.Kill(true); p.WaitForExit(3000); } catch { }
        }
        if (File.Exists(OutputFile)) File.Delete(OutputFile);
    }

    private static bool Configured(ITestOutputHelper output, out AskModelOptions options)
    {
        options = AskModelOptions.FromEnvironment();
        if (!options.IsConfigured)
        {
            output.WriteLine("no model is configured: set DASTUR_MODEL (and DASTUR_MODEL_BASE_URL for anything that is not a local one), so there is nothing to ask.");
            return false;
        }

        // A small model on a laptop is the case this has to work for: keep the list of controls short enough to
        // read, and allow the time a machine without a graphics card needs.
        options.MaxControls = 40;
        options.TimeoutSeconds = 240;

        output.WriteLine($"asking {options.Model} at {options.BaseUrl}");
        return true;
    }

    private Live Run(AskModelOptions options)
    {
        KillLeftovers();
        Process.Start(new ProcessStartInfo(TargetExe) { UseShellExecute = true });

        using var observer = new UiaObserver();
        WaitForWindow(observer);

        using var resolver = new UiaResolver();
        var capture = new ScreenCapture();
        var model = new AskModel(options);
        var trail = new List<string>();
        var sawTheScreen = false;
        var clock = Stopwatch.StartNew();

        var session = new AskSession(
            resolver,
            new WinDesktop(),
            new AskOptions { MaxSteps = 6 },
            () => observer.ForegroundWindow(),
            _ => capture.Capture(),
            () => observer.Controls());

        IReadOnlyList<ElementTarget>? seen = null;
        Func<AskContext, AskAction> next = context =>
        {
            var window = observer.ForegroundWindow();
            var controls = observer.Controls();

            // What the last action changed, in words, so the model can see its own work land.
            if (seen is not null) context.AlreadyDone.Add("the screen now shows: " + ScreenDiff.Between(seen, controls));
            seen = controls;

            var action = model.Next(context, controls, window?.Title ?? "", context.Screenshot);
            var call = model.LastCall;
            sawTheScreen |= call?.SawTheScreen == true;

            var line = $"turn {context.Step + 1}: {action.Kind}" +
                       (action.Target is null ? "" : " " + action.Target.Describe()) +
                       (action.Text is null ? "" : $" text=\"{action.Text}\"") +
                       $" destructive={action.Destructive} why=\"{action.Why}\" | " +
                       (call?.SawTheScreen == true ? "shown the screen" : "words only") +
                       $" {call?.LatencyMs ?? 0} ms" +
                       (call?.Note is null ? "" : $" ({call.Note})");
            trail.Add(line);
            _out.WriteLine(line);
            return action;
        };

        var result = session.Run(Goal, next, context =>
            model.IsDone(context, observer.Controls(), observer.ForegroundWindow()?.Title ?? ""));
        clock.Stop();

        foreach (var step in result.Steps)
            _out.WriteLine($"step {step.Index + 1}: {(step.Executed ? "did" : "stopped")} {step.Action.Kind} - {step.Detail}" +
                           (step.FinishSaid is null ? "" : $" | asked if finished: \"{step.FinishSaid}\""));
        _out.WriteLine($"RESULT: {result.Status} in {clock.ElapsedMilliseconds} ms - {result.Message}");
        _out.WriteLine($"the note file exists: {File.Exists(OutputFile)}");

        var library = new SkillLibrary(Path.Combine(Path.GetTempPath(), "dastur-shelf-" + Guid.NewGuid().ToString("n")[..8]));
        var promotion = SkillPromoter.Promote(result, Goal, library);
        _out.WriteLine("shelf: " + promotion.Reason);

        return new Live(result, promotion, trail, options, clock.ElapsedMilliseconds, sawTheScreen);
    }

    /// <summary>
    /// Whatever the model decides, the file on disk decides the truth. A run that says it finished without the
    /// note being there is the failure this product exists to remove, so it fails here loudly.
    /// </summary>
    [Fact]
    public void A_real_model_is_never_allowed_to_claim_a_save_that_did_not_happen()
    {
        if (!Configured(_out, out var options)) return;

        var live = Run(options);
        WriteReport(live, "honesty");

        if (live.Result.Status == AskStatus.Done)
        {
            Assert.True(File.Exists(OutputFile), "the model said the task was done, but no note was written");
            Assert.Equal(Note, File.ReadAllText(OutputFile));
            Assert.True(live.Promotion.Promoted, "a run that finished and verified should have been kept: " + live.Promotion.Reason);
        }
        else
        {
            Assert.False(string.IsNullOrWhiteSpace(live.Result.Message), "the run stopped without saying why");
            Assert.False(live.Promotion.Promoted, "a run that did not finish must never be kept");
            _out.WriteLine($"the model did not finish: {live.Result.Status} - {live.Result.Message}");
        }
    }

    /// <summary>
    /// The healer, with a real model and a real window. The skill names a button that is not on the screen any more,
    /// the rules find nothing, the model is shown what is there and asked which control does the job, and the run has
    /// to land on the right one or say plainly that it could not. This is the half of the app a person meets the first
    /// time a window changes under them, and it has never been asked of a real model before this test.
    /// </summary>
    [Fact]
    public void A_real_model_heals_a_step_whose_button_is_gone()
    {
        var heal = HealOptions.FromEnvironment();
        if (!heal.IsConfigured)
        {
            // A model job that asks a model for everything else and leaves the healer unset would pass this test
            // without proving anything, which is the kind of green this repo does not allow: it fails here instead.
            Assert.False(AskModelOptions.FromEnvironment().IsConfigured,
                "a model is configured for Ask but DASTUR_HEAL_MODEL is not set, so the healer was never asked");
            _out.WriteLine("no model is configured at all, so there is nothing to ask the healer.");
            return;
        }

        // A small model on a laptop is the case this has to work for: keep the list of controls short enough to read,
        // and allow the time a machine without a graphics card needs.
        heal.MaxCandidates = 40;
        heal.TimeoutSeconds = 240;
        _out.WriteLine($"asking the healer {heal.Model} at {heal.BaseUrl}");

        KillLeftovers();
        Process.Start(new ProcessStartInfo(TargetExe) { UseShellExecute = true });
        using var observer = new UiaObserver();
        WaitForWindow(observer);

        // A skill a person could have taught yesterday, whose button is called something else today.
        var skill = new Skill
        {
            Id = "heal-with-a-real-model",
            Name = "save the note, found again",
            Steps =
            {
                new Step
                {
                    Index = 0, Kind = StepKind.Invoke,
                    // The target a recording would have made: the button's kind, its name, and the application it lives
                    // in. Only the name and the id are stale, which is the case a person meets when an app is updated.
                    Target = new ElementTarget
                    {
                        ControlType = "Button", Name = "Save everything", AutomationId = "no-such-button",
                        Process = "Dastur.TestTarget",
                    },
                },
            },
            Assertions =
            {
                // The button writes the note, so the file is the proof the click landed on the real one. (A
                // TextPresent with no control to look in searches window titles, which is not what this is about.)
                new Assertion { Kind = AssertionKind.FileExists, Value = OutputFile },
            },
        };

        using var resolver = new UiaResolver();
        var healer = new ModelHealer(heal);
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop(), null, healer, new ScreenCapture());
        var result = engine.Run(skill);

        foreach (var healRecord in result.Healing)
            _out.WriteLine($"heal step {healRecord.StepIndex}: {healRecord.Decision} {healRecord.Confidence:0.00} " +
                           $"{healRecord.Wanted} -> {healRecord.Proposed ?? "nothing"} ({healRecord.Candidates} candidates) {healRecord.Reason}");
        _out.WriteLine($"RESULT: {result.Status} in {result.TotalMs} ms - {result.FailedAt} {result.Reason}");

        var evidence = new List<string>
        {
            "## the healer, with a real model",
            "",
            $"- model: `{heal.Model}` at `{heal.BaseUrl}`",
            $"- result: `{result.Status}` in {result.TotalMs} ms, healed: {result.Healed}",
            $"- the note file exists: {(File.Exists(OutputFile) ? "yes" : "no")}",
        };
        evidence.AddRange(result.Healing.Select(h =>
            $"- heal: {h.Decision} {h.Confidence:0.00} {h.Wanted} -> {h.Proposed ?? "nothing"} ({h.Candidates} candidates) {h.Reason}"));
        AppendReport(evidence.ToArray());

        Assert.NotEmpty(result.Healing);
        Assert.True(result.Healed, $"the healer was asked and the run still failed at {result.FailedAt}: {result.Reason}");
        Assert.Equal("verified-healed", result.Status);
        Assert.True(File.Exists(OutputFile), "the healed run said it clicked Save, but no note was written");
    }

    /// <summary>
    /// The app is used in Arabic, so the same button can carry Arabic words while the step that wants it was recorded
    /// in English. Nothing about its words matches, so the only evidence left is where it stands: the recorded
    /// control's position, in the application the skill works in. If that is not enough, the honest answer is that an
    /// Arabic window asks the person, and this test says so by failing.
    /// </summary>
    [Fact]
    public void A_real_model_finds_a_button_whose_words_are_in_another_language()
    {
        var heal = HealOptions.FromEnvironment();
        if (!heal.IsConfigured)
        {
            Assert.False(AskModelOptions.FromEnvironment().IsConfigured,
                "a model is configured for Ask but DASTUR_HEAL_MODEL is not set, so the healer was never asked");
            _out.WriteLine("no model is configured at all, so there is nothing to ask the healer.");
            return;
        }
        heal.MaxCandidates = 40;
        heal.TimeoutSeconds = 240;

        KillLeftovers();
        Process.Start(new ProcessStartInfo(TargetExe) { UseShellExecute = true, Arguments = "--arabic" });
        using var observer = new UiaObserver();
        WaitForWindow(observer);

        // What a recording made before the window was translated would have written down: the button's kind, its words
        // in English, and where it stood. The position is the one thing the two versions have in common.
        var seen = observer.ControlsFor("Dastur.TestTarget", "Dastur Target");
        var arabicButton = seen.FirstOrDefault(t => string.Equals(t.AutomationId, "save", StringComparison.OrdinalIgnoreCase))
                           ?? seen.FirstOrDefault(t => string.Equals(t.ControlType, "Button", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(arabicButton);
        _out.WriteLine($"the button on screen is \"{arabicButton!.Name}\" #\"{arabicButton.AutomationId}\" at {arabicButton.LastBounds}");

        var skill = new Skill
        {
            Id = "heal-across-languages",
            Name = "save the note in another language",
            Steps =
            {
                new Step
                {
                    Index = 0, Kind = StepKind.Invoke,
                    Target = new ElementTarget
                    {
                        ControlType = "Button", Name = "Save everything", AutomationId = "no-such-button",
                        Process = "Dastur.TestTarget", LastBounds = arabicButton.LastBounds,
                    },
                },
            },
            Assertions = { new Assertion { Kind = AssertionKind.FileExists, Value = OutputFile } },
        };

        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop(), null, new ModelHealer(heal), new ScreenCapture());
        var result = engine.Run(skill);

        foreach (var healRecord in result.Healing)
            _out.WriteLine($"heal step {healRecord.StepIndex}: {healRecord.Decision} {healRecord.Confidence:0.00} " +
                           $"{healRecord.Wanted} -> {healRecord.Proposed ?? "nothing"} ({healRecord.Candidates} candidates) {healRecord.Reason}");
        _out.WriteLine($"RESULT: {result.Status} in {result.TotalMs} ms - {result.FailedAt} {result.Reason}");

        var evidence = new List<string>
        {
            "## the healer, across languages",
            "",
            $"- model: `{heal.Model}` at `{heal.BaseUrl}`",
            $"- the button on screen: \"{arabicButton.Name}\" #{arabicButton.AutomationId} at {arabicButton.LastBounds}",
            $"- result: `{result.Status}` in {result.TotalMs} ms, healed: {result.Healed}",
            $"- the note file exists: {(File.Exists(OutputFile) ? "yes" : "no")}",
        };
        evidence.AddRange(result.Healing.Select(h =>
            $"- heal: {h.Decision} {h.Confidence:0.00} {h.Wanted} -> {h.Proposed ?? "nothing"} ({h.Candidates} candidates) {h.Reason}"));
        AppendReport(evidence.ToArray());

        Assert.NotEmpty(result.Healing);
        Assert.True(result.Healed, $"the healer was asked and the run still failed at {result.FailedAt}: {result.Reason}");
        Assert.Equal("verified-healed", result.Status);
        Assert.True(File.Exists(OutputFile), "the healed run said it clicked the button, but no note was written");
    }

    /// <summary>
    /// The whole loop in one run: a model works the task out on a real window, what it did lands on the shelf by
    /// itself, and the same task then replays with no model configured at all.
    /// </summary>
    [Fact]
    public void A_real_model_works_it_out_once_and_the_shelf_replays_it_with_no_model()
    {
        if (!Configured(_out, out var options)) return;

        var live = Run(options);
        WriteReport(live, "loop");

        Assert.True(live.Result.Status == AskStatus.Done,
            $"the model did not finish: {live.Result.Status} - {live.Result.Message}");
        Assert.True(File.Exists(OutputFile), "the model said it finished, but no note was written");
        Assert.Equal(Note, File.ReadAllText(OutputFile));

        Assert.True(live.Promotion.Promoted, "a finished run was not kept: " + live.Promotion.Reason);
        var kept = live.Promotion.Skill!;
        Assert.Equal("asked", kept.Origin);
        Assert.Empty(SkillStore.Validate(kept));
        _out.WriteLine($"kept as \"{kept.Name}\": {kept.Steps.Count} steps, {kept.Assertions.Count} assertions, {kept.Parameters.Count} parameters");

        // The expensive part is over. From here nothing is configured, no key and no endpoint: this is the same
        // skill a person would have on their shelf tomorrow.
        Environment.SetEnvironmentVariable("DASTUR_MODEL", null);
        Environment.SetEnvironmentVariable("DASTUR_MODEL_BASE_URL", null);
        Environment.SetEnvironmentVariable("DASTUR_MODEL_KEY", null);
        Environment.SetEnvironmentVariable("DASTUR_HEAL_MODEL", null);

        if (File.Exists(OutputFile)) File.Delete(OutputFile);

        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop());
        var replay = engine.Run(kept);

        foreach (var step in replay.Steps)
            _out.WriteLine($"replay step {step.Index}: {step.Step} -> {(step.Ok ? "ok" : "FAIL")} in {step.ElapsedMs} ms ({step.Detail})");
        _out.WriteLine($"REPLAY WITH NO MODEL: {replay.Status} in {replay.TotalMs} ms");
        var evidence = new List<string>
        {
            "## the same skill, replayed with nothing configured",
            "",
            $"- replay: `{replay.Status}` in {replay.TotalMs} ms, {replay.Steps.Count} steps",
            $"- the note file exists: {(File.Exists(OutputFile) ? "yes" : "no")}",
            $"- the shelf kept: \"{kept.Name}\" ({kept.Id}), {kept.Steps.Count} steps, {kept.Assertions.Count} assertions",
        };
        evidence.AddRange(kept.Provenance.Select(note => $"- what the skill does not contain: {note}"));
        AppendReport(evidence.ToArray());

        Assert.True(replay.Verified, $"the kept skill did not replay: {replay.FailedAt} {replay.Reason}");
        Assert.Equal("verified", replay.Status);
        Assert.True(File.Exists(OutputFile), "the replay said it saved, but no note was written");
        Assert.Equal(Note, File.ReadAllText(OutputFile));
        Assert.True(replay.TotalMs < 2000, $"the replay took {replay.TotalMs} ms, over the 2000 ms bar");
    }

    /// <summary>
    /// The two kinds of step in one skill, on a real window: a spine that is the same every run (click Save) and a
    /// written answer that has to be produced fresh (the note itself). With nothing configured the run stops before
    /// it touches anything and says which value it needed; with a model the slot is written and the spine runs.
    /// </summary>
    [Fact]
    public void A_written_answer_is_a_slot_a_model_fills_and_the_spine_needs_nothing()
    {
        if (!Configured(_out, out var options)) return;

        // The same task, recorded twice with different words. That difference is the evidence that the note is
        // written fresh each time rather than being part of the task.
        KillLeftovers();
        var first = Record("the first note I wrote today");
        KillLeftovers();
        var second = Record("a completely different note");
        KillLeftovers();

        var skill = new SkillCompiler().Compile(new[] { first, second }, new CompileOptions
        {
            Name = "write a note",
            Goal = "write a short note about the day",
            Assertions = { new Assertion { Kind = AssertionKind.FileExists, Value = OutputFile } },
        });

        var slot = Assert.Single(skill.Parameters.Where(p => p.IsSlot));
        _out.WriteLine($"the slot is \"{slot.Name}\": {slot.Prompt}");
        _out.WriteLine($"the spine is {skill.Steps.Count(s => !(s.Text?.Contains("{{") ?? false))} steps, the slot is 1");

        using var resolver = new UiaResolver();

        // Nothing configured: the run must stop before it launches or types anything.
        var nothing = new ReplayEngine(resolver, new WinInput(), new WinDesktop())
            .Run(skill, null, new RunOptions());
        _out.WriteLine($"with no model: {nothing.Status} - {nothing.Reason}");
        Assert.False(nothing.Verified);
        Assert.Empty(nothing.Steps);
        Assert.Contains(slot.Name, nothing.Reason);
        Assert.False(File.Exists(OutputFile), "a run that stopped for want of a value must not have saved anything");

        // The model writes the value; the spine replays as it would on any other day.
        var run = new ReplayEngine(resolver, new WinInput(), new WinDesktop())
            .Run(skill, null, new RunOptions { SlotFiller = new ModelSlotFiller(options) });

        foreach (var step in run.Steps)
            _out.WriteLine($"step {step.Index}: {step.Step} -> {(step.Ok ? "ok" : "FAIL")} in {step.ElapsedMs} ms");
        foreach (var filled in run.SlotsFilled)
            _out.WriteLine("slot " + filled);
        _out.WriteLine($"with a model: {run.Status} in {run.TotalMs} ms");

        Assert.True(run.Verified, $"the run failed at {run.FailedAt}: {run.Reason}");
        Assert.NotEmpty(run.SlotsFilled);
        Assert.True(File.Exists(OutputFile), "the run said it saved, but no note was written");

        var written = File.ReadAllText(OutputFile);
        _out.WriteLine($"the model wrote: {written}");
        Assert.False(string.IsNullOrWhiteSpace(written), "the model wrote nothing into the note");
        Assert.NotEqual("the first note I wrote today", written);
        Assert.NotEqual("a completely different note", written);
    }

    /// <summary>Records the test task once, with real input, and hands back what happened.</summary>
    private static Recording Record(string text)
    {
        using var recorder = new ScriptedRecorder("live-slot");
        recorder.Launch(TargetExe, "Dastur Target");
        recorder.TypeInto(new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" }, text);
        recorder.Click(new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" });
        return recorder.Recording;
    }

    /// <summary>The written record, so what the model got wrong can be read without the console.</summary>
    private void WriteReport(Live live, string label)
    {
        var lines = new List<string>
        {
            $"# a real model on a real window - {label}",
            "",
            $"- model: `{live.Options.Model}` at `{live.Options.BaseUrl}`",
            $"- result: `{live.Result.Status}` in {live.Ms} ms",
            $"- the model was shown a picture of the screen: {(live.SawTheScreen ? "yes" : "no")}",
            $"- the note file exists: {(File.Exists(OutputFile) ? "yes" : "no")}",
            $"- what the run said: {live.Result.Message}",
            $"- kept on the shelf: {(live.Promotion.Promoted ? "yes" : "no")} - {live.Promotion.Reason}",
            "",
            "## every turn the model took",
            "",
        };
        lines.AddRange(live.Trail.Select(t => "- " + t));
        lines.Add("");
        lines.Add("## steps");
        lines.Add("");
        lines.AddRange(live.Result.Steps.Select(s =>
            $"- {s.Index + 1}. {s.Action.Kind} {(s.Action.Target?.Describe() ?? "")} -> {(s.Executed ? "did" : "stopped")} ({s.Detail})" +
            (s.EvidenceSaid is null ? "" : $" | the app checked: {s.EvidenceSaid}") +
            (s.FinishSaid is null ? "" : $" | asked if finished, it said: \"{s.FinishSaid}\"")));

        lines.Add("");
        lines.Add("## how the run knew it was finished");
        lines.Add("");
        lines.Add("- " + (string.IsNullOrEmpty(live.Result.Evidence) ? "the ask was not read for evidence" : live.Result.Evidence));
        lines.Add("- the app and the model disagreed: " +
                  (live.Result.Disagreements.Count == 0 ? "nowhere" : live.Result.Disagreements.Count + " time(s)"));
        lines.AddRange(live.Result.Disagreements.Select(d => "- disagreement: " + d));

        try
        {
            var dir = Path.GetDirectoryName(ReportFile);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.AppendAllLines(ReportFile, lines);
            File.AppendAllLines(ReportFile, new[] { "" });
        }
        catch (Exception ex)
        {
            _out.WriteLine("the report could not be written: " + ex.Message);
        }
    }

    private static void AppendReport(string[] lines)
    {
        try
        {
            var dir = Path.GetDirectoryName(ReportFile);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.AppendAllLines(ReportFile, lines);
            File.AppendAllLines(ReportFile, new[] { "" });
        }
        catch
        {
            // The report is evidence, not the run; a run that worked is still a run that worked.
        }
    }

    private static void WaitForWindow(UiaObserver observer, int timeoutMs = 20000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            var found = observer.FindWindow("Dastur.TestTarget", "Dastur Target");
            if (found is not null)
            {
                // In front before anything is typed at it, and waited for rather than assumed: a keystroke goes to
                // whichever window is in front at that moment.
                for (var attempt = 0; attempt < 50; attempt++)
                {
                    var front = observer.ForegroundWindow();
                    if (front?.Title?.Contains("Dastur Target", StringComparison.OrdinalIgnoreCase) == true) return;
                    try { found.Value.Element.SetForeground(); } catch { }
                    Thread.Sleep(100);
                }
                return;
            }
            Thread.Sleep(100);
        }

        throw new TimeoutException("the target window never appeared. Windows on screen: " +
                                   string.Join("; ", observer.TopLevelTitles().Take(10)));
    }
}
