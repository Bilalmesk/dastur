using Dastur.Core.Targeting;
using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>Everything the engine needs from the desktop. The Windows build implements this with UI Automation.</summary>
public interface IElementResolver
{
    IReadOnlyList<FoundElement> Find(ElementTarget want);
    bool Invoke(FoundElement element, out string detail);
    bool SetValue(FoundElement element, string text, out string detail);
    bool Focus(FoundElement element, out string detail);
    bool IsPresent(ElementTarget target);
    string? ValueOf(FoundElement element);
    string? TextOf(FoundElement element);
    bool WindowPresent(string titleOrProcess);
    IReadOnlyList<string> WindowTitles();

    /// <summary>The rectangle of the window a control lives in, or null when this resolver cannot see it.</summary>
    Model.Bounds? WindowBoundsOf(FoundElement element) => null;

    /// <summary>Brings the window matching this title or process to the front, so its controls are there to act on.</summary>
    bool FocusWindow(string titleOrProcess) => false;
}

/// <summary>What a slot needs to be filled: the step it belongs to, what it must say, and what the run knows.</summary>
public sealed class SlotRequest
{
    public Skill Skill { get; init; } = new();
    public Parameter Slot { get; init; } = new();
    /// <summary>The values already known for this run: the fixed parameters and any slot filled before this one.</summary>
    public IReadOnlyDictionary<string, string> Known { get; init; } = new Dictionary<string, string>();
}

/// <summary>A value written for a slot, or the reason nothing was written.</summary>
public sealed record SlotFill(string? Value, string? Why, string? Model);

/// <summary>
/// Anything that can write a slot at run time: a model, a person, a stored answer. The engine does not care
/// which; it only refuses to invent a value when none of them can.
/// </summary>
public interface ISlotFiller
{
    SlotFill Fill(SlotRequest request);
}

public interface IInputSink
{
    void TypeText(string text);
    void PressKeys(IReadOnlyList<string> keys);
    void Click(int x, int y);
}

public interface IDesktop
{
    void Launch(string process);
    bool FileExists(string path);
    bool ProcessRunning(string process);
    string MachineName { get; }
    string WindowsVersion { get; }

    /// <summary>The screen as the app can see it. A test desktop may not know, and says so rather than guessing.</summary>
    Policy.ScreenInfo Screen => Policy.ScreenInfo.Unknown;
}

/// <summary>Gives the engine a picture of the screen for a healing request and for run evidence.</summary>
public interface IScreenSource
{
    byte[]? Capture();
}

/// <summary>Anything that wants to watch a run as it happens: the library saves screenshots and history through this.</summary>
public interface IRunRecorder
{
    void OnStep(Step step, StepOutcome outcome, byte[]? screenshotPng);
    void OnHealing(Healing.HealRecord record);
    void OnFinished(Skill skill, RunResult result);
}

public enum StepStatus
{
    Ok,
    Failed,
    /// <summary>Stopped on purpose, with the window handed back to the person.</summary>
    Paused,
}

public interface IClock
{
    long NowMs { get; }
    void Sleep(int ms);
}

public sealed class SystemClock : IClock
{
    private readonly System.Diagnostics.Stopwatch _sw = System.Diagnostics.Stopwatch.StartNew();
    public long NowMs => _sw.ElapsedMilliseconds;
    public void Sleep(int ms) { if (ms > 0) Thread.Sleep(ms); }
}

public sealed class RunOptions
{
    public int PollMs { get; set; } = 25;
    /// <summary>
    /// Off by default. A click at the last known coordinates is how a run touches the wrong thing and
    /// still says it worked, so it has to be asked for.
    /// </summary>
    public bool AllowCoordinateFallback { get; set; }
    public int DefaultTimeoutMs { get; set; } = 5000;
    /// <summary>How long an assertion may keep failing before it is reported, because a save or a render lands after the click.</summary>
    public int AssertionTimeoutMs { get; set; } = 2000;
    /// <summary>Capture a screenshot per step for the run history. Off by default because it costs time.</summary>
    public bool CaptureEvidence { get; set; }

    /// <summary>
    /// Asked before each step. True stops the run where it is, as a pause rather than a failure: a person watching a
    /// run go wrong wants the window back, and "it failed" would blame the skill for a decision that was theirs.
    /// </summary>
    public Func<bool>? ShouldStop { get; set; }

    /// <summary>
    /// Called after each step with what it did, while the run is still going. The window uses it to show the work
    /// as it happens instead of a spinner and a verdict at the end; a person watching a run should see the steps.
    /// </summary>
    public Action<StepOutcome>? OnStep { get; set; }

    /// <summary>
    /// Called when a step is about to wait for a control that is not there yet, with the step and the window it belongs
    /// to. A run that spends seconds looking again is doing something a person cannot see, and "running" is not an
    /// explanation of a wait the program itself understands.
    /// </summary>
    public Action<int, string?>? OnWaiting { get; set; }

    /// <summary>
    /// Fills a generative slot at run time. Without one, a run that needs a written answer stops before it
    /// touches anything and says exactly what it needs, instead of typing last week's words again.
    /// </summary>
    public ISlotFiller? SlotFiller { get; set; }

    /// <summary>The decision table that decides how each step finds its control. The shipped table unless replaced.</summary>
    public Dastur.Core.Policy.PolicyEngine Policy { get; set; } = Dastur.Core.Policy.PolicyEngine.Default;

    /// <summary>
    /// What the policy asks when nothing on the screen is known. It answers a question; the policy decides whether
    /// to accept the answer, so a model never acts directly.
    /// </summary>
    public Dastur.Core.Policy.IPolicyConsultant? Consultant { get; set; }
}

public sealed class StepOutcome
{
    public int Index { get; set; }
    public string Step { get; set; } = "";
    /// <summary>The same step in the words a person uses, so a live list can show it while it runs.</summary>
    public string Plain { get; set; } = "";
    public bool Ok { get; set; }
    public long ElapsedMs { get; set; }
    public string? Detail { get; set; }

    /// <summary>
    /// The control this step resolved, as it was found at that moment: its name, type, program and where it sat. The
    /// step's definition says what was asked for; this says what was answered, and a step that failed is only fixable
    /// if the two can be compared.
    /// </summary>
    public ElementTarget? Found { get; set; }

    /// <summary>What the step actually used: the text it typed, or the keys it pressed.</summary>
    public string? Used { get; set; }

    /// <summary>
    /// Whether what it typed was a secret, and so was never kept. The count is kept instead: "typed nothing" and "typed
    /// nine characters" are different diagnoses of the same wrong field, and neither needs the value.
    /// </summary>
    public bool UsedSecret { get; set; }
    public int UsedChars { get; set; }

    /// <summary>
    /// What happened when the step looked for its control, as a fact rather than as an absence: "resolved",
    /// "no-control-matched", or "not-a-control-step" for the kinds that never look. An empty <see cref="Found"/> cannot
    /// tell "nothing matched" from "nothing was recorded", and those are different sentences to a person.
    /// </summary>
    public string Resolution { get; set; } = "not-a-control-step";
}

/// <summary>
/// Why a run failed, as data rather than a sentence: the code says which kind of failure it was, and the fields carry
/// what the sentence needs. The window says it in the language it is in, formats the numbers itself, and keeps the words
/// that belong to the target application - a window title, a control's name - as they came, marked as their own
/// direction so a Latin fragment does not break an Arabic line. The English sentence is still built for the log and for
/// every record written before this existed.
/// </summary>
public sealed class FailureReason
{
    public string Code { get; set; } = "";

    /// <summary>The target's window title, as Windows reported it. Never translated.</summary>
    public string Window { get; set; } = "";

    /// <summary>The nearest control that was on the screen, as one English sentence. Kept for the log.</summary>
    public string Nearest { get; set; } = "";

    /// <summary>
    /// The same nearest control in parts, so the window can name it in its own language: the kind of control as a token
    /// the table has a word for, and the target's own names. The sentence we build from the parts is ours, and it does not
    /// belong inside a mark that says "these are the target's words".
    /// </summary>
    public string NearestKind { get; set; } = "";
    public string NearestName { get; set; } = "";
    public string NearestId { get; set; } = "";
    public string NearestProcess { get; set; } = "";

    /// <summary>How well that nearest control matched, out of 100.</summary>
    public double? NearestScore { get; set; }

    /// <summary>The score a control has to reach to be the one.</summary>
    public double? NeededScore { get; set; }

    /// <summary>How long the step waited for it.</summary>
    public int? WaitMs { get; set; }

    /// <summary>The program the window belongs to, as the skill named it. Never translated.</summary>
    public string Program { get; set; } = "";

    /// <summary>The control nothing checked, in the target's own words. Never translated.</summary>
    public string Control { get; set; } = "";

    /// <summary>How many steps have no check that could fail, or how many times a wait looked. The window says the number.</summary>
    public int? Count { get; set; }

    /// <summary>
    /// How long the wait was between looks, at its longest. It decides whether "not there" means "I watched the whole
    /// time" or "I looked a few times and it was not there then": a window that came and went between two looks is the
    /// second, and a sentence that says the window never appeared is then false.
    /// </summary>
    public int? GapMs { get; set; }

    /// <summary>What an assertion wanted, and what it saw instead. The target's words, never translated.</summary>
    public string Wanted { get; set; } = "";
    public string Saw { get; set; } = "";

    /// <summary>
    /// The same "saw" as a list, when it is a list: the titles of the windows that were open, each one as it came. A
    /// joined sentence would mark the whole run of them as one left-to-right stretch, so an Arabic title inside it would
    /// be pushed the wrong way - each title is marked on its own instead.
    /// </summary>
    public List<string> SawList { get; set; } = new();

    /// <summary>What was looked at, as one English sentence. Kept for the log, never shown in a window.</summary>
    public string Where { get; set; } = "";

    /// <summary>
    /// What was looked at, in parts, so the window can say it in its own language: the kind of control as a token the
    /// table has a word for, and the target's own names - the control's name, its automation id and the program's name,
    /// exactly as they came. Nothing here is a sentence we wrote.
    /// </summary>
    public string WhereKind { get; set; } = "";
    public string WhereName { get; set; } = "";
    public string WhereId { get; set; } = "";
    public string WhereProcess { get; set; } = "";
}

public sealed class RunResult
{
    public bool Verified { get; init; }
    /// <summary>Stopped on purpose rather than failing: the person has the window back.</summary>
    public bool Paused { get; init; }

    /// <summary>
    /// Ended because it had not finished by the ceiling. Recorded as a failure, with the reason saying what it was
    /// on and what was on the screen, so a run that never got anywhere is not confused with one that worked.
    /// </summary>
    public bool TimedOut { get; init; }

    /// <summary>
    /// Another run of this skill already had it, so this one did not start and nothing was touched. Not a failure: the
    /// skill is being run, which is what the person asked for, and saying "failed" here would be a lie about the work.
    /// </summary>
    public bool Busy { get; init; }
    /// <summary>True when a step was rewritten by the healer during this run.</summary>
    public bool Healed { get; init; }

    /// <summary>
    /// How many times this run asked a model anything: a healer proposal, a slot written by a model. Zero is a fact
    /// worth being able to state rather than infer - "the replay made no model calls" is the claim the whole promise
    /// rests on, and an absence of evidence is what such a claim turns out to be when someone checks it.
    /// </summary>
    public int ModelCalls { get; init; }
    public List<Healing.HealRecord> Healing { get; init; } = new();

    /// <summary>
    /// Every step ran and every check passed, and the skill holds no check that could have failed for a step that can
    /// do nothing quietly. It is not a failure - the work was done - and it is not a success either: this run cannot
    /// tell the two apart, so it does not claim the second.
    /// </summary>
    public bool Unverified { get; init; }
    public string Status => Busy ? "busy"
        : Unverified ? "unverified"
        : Verified ? (Healed ? "verified-healed" : "verified")
        : (Paused ? "paused" : "failed");
    public int? FailedStep { get; init; }
    public string? FailedAt { get; init; }
    public string? Reason { get; init; }

    /// <summary>
    /// Why the run ended, as a token the window says in the language it is in - "ceiling" when the run was ended by
    /// its ceiling. The sentence above stays for a log, a bug report and a record written before this existed.
    /// </summary>
    public string? ReasonCode { get; init; }

    /// <summary>What the failure needs in order to be said, when the code is one the window has a sentence for.</summary>
    public FailureReason? ReasonInfo { get; init; }
    public long TotalMs { get; init; }
    public List<StepOutcome> Steps { get; init; } = new();
    public List<AssertionOutcome> Assertions { get; init; } = new();
    /// <summary>Every value written for a slot during this run, so the history says what the model produced.</summary>
    public List<string> SlotsFilled { get; init; } = new();

    /// <summary>How every step was decided, with the sentence that explains it. This is what lets a run say why.</summary>
    public List<Dastur.Core.Policy.StepDecision> Decisions { get; init; } = new();

    /// <summary>What the policy learned from a consultant during this run, ready to be written back into the skill.</summary>
    public List<LearnedTarget> Learned { get; init; } = new();
}

public sealed class AssertionOutcome
{
    public string Assertion { get; set; } = "";
    public bool Ok { get; set; }
    public string? Detail { get; set; }

    /// <summary>
    /// What kind of check this was, as a token the window can say in its language, and the two things a person needs to
    /// act on it: what was wanted and what was seen. Both are the target application's own words - a value in a field, a
    /// control's name - so they are never translated, only marked as their own direction.
    /// </summary>
    public string? Code { get; set; }
    public string? Wanted { get; set; }
    public string? Saw { get; set; }
    public string? Where { get; set; }

    /// <summary>What was seen, as a list, when it is a list of the target's own names: the open window titles.</summary>
    public List<string>? SawList { get; set; }

    /// <summary>The same place in parts: the control's kind as a token, and the target's own names.</summary>
    public string? WhereKind { get; set; }
    public string? WhereName { get; set; }
    public string? WhereId { get; set; }
    public string? WhereProcess { get; set; }
}
