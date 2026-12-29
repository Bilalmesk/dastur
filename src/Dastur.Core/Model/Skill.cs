namespace Dastur.Core.Model;

public enum StepKind
{
    Launch,
    Focus,
    Invoke,
    SetText,
    Keys,
    Click,
    Wait,
}

public enum WaitKind
{
    WindowPresent,
    ElementPresent,
    ElementGone,
    Delay,
}

public sealed class WaitFor
{
    public WaitKind Kind { get; set; }
    public string? Value { get; set; }
    public ElementTarget? Target { get; set; }
}

public sealed class Step
{
    public int Index { get; set; }
    public StepKind Kind { get; set; }
    public ElementTarget? Target { get; set; }
    /// <summary>Text to type. May contain {{parameter}} placeholders.</summary>
    public string? Text { get; set; }
    /// <summary>Key chords such as "ctrl+s", "enter", "tab".</summary>
    public List<string>? Keys { get; set; }
    public WaitFor? Wait { get; set; }
    public string? WindowTitle { get; set; }
    public int TimeoutMs { get; set; } = 5000;
    public string? Note { get; set; }

    /// <summary>
    /// Why this step is marked, as a token the window says in the language it is in: "no-identity" when the control it
    /// was recorded on tells Windows nothing that can find it again. The sentence above stays for a log, a bug report and
    /// a skill recorded before this existed - a reader that has no code still has the sentence, and a reader with a code
    /// says it in the person's language rather than in the engine's English.
    /// </summary>
    public string? NoteCode { get; set; }

    /// <summary>
    /// Set by the person. A healer may propose a new target for this step but must not act on it, because a
    /// rewrite that lands on the wrong control here is the one mistake that cannot be undone.
    /// </summary>
    public bool Destructive { get; set; }

    /// <summary>What the person meant, in their words. Falls back to the step's own description.</summary>
    public string? Intent { get; set; }

    /// <summary>Every rewrite a healer made to this step, newest last, so it can be reverted.</summary>
    public List<HealEntry>? Healed { get; set; }

    /// <summary>
    /// The step in the words a person uses, for the window. The exact description below it is what the engine works
    /// from - a control type, an automation id, the program - and it is there for whoever needs to check what the step
    /// really does; it is not what somebody reading their own skill should have to parse first.
    /// </summary>
    public string Plainly()
    {
        var what = Target?.Name;
        if (string.IsNullOrWhiteSpace(what)) what = Target?.AutomationId;
        var where = Target?.Process is { Length: > 0 } process ? $" in {Program(process)}" : "";
        var control = string.IsNullOrWhiteSpace(what) ? "it" : $"\"{what}\"";

        return Kind switch
        {
            StepKind.Launch => $"open {Program(Text)}",
            StepKind.Invoke => $"press {control}{where}",
            StepKind.Focus => $"put the cursor in {control}{where}",
            StepKind.SetText => $"type into {control}{where}",
            StepKind.Click => $"click {control}{where}",
            StepKind.Keys => $"press {string.Join("+", Keys ?? new List<string>())}",
            StepKind.Wait => Wait?.Kind switch
            {
                WaitKind.WindowPresent => $"wait for {Program(Wait.Value)} to open",
                WaitKind.ElementPresent => $"wait for {Wait.Target?.Name ?? "it"} to appear",
                WaitKind.ElementGone => $"wait for {Wait.Target?.Name ?? "it"} to go away",
                _ => "wait a moment",
            },
            _ => Kind.ToString(),
        };
    }

    /// <summary>
    /// The same step as fields instead of a sentence, for a window that is not in English. The words above are the
    /// engine's own and are English, which is right for a log and wrong for a card in an Arabic window: a person reading
    /// their own skill should not meet "type into \"Text Editor\" in notepad" in the middle of Arabic. The window has
    /// both languages and can say it properly; what it cannot do is take an English sentence apart.
    ///
    /// The control's own name is passed through as it was found, because that is what is on their screen - on an Arabic
    /// Windows it is the Arabic name of the control, and it is the one word here that should not be translated.
    /// </summary>
    public StepShape Shape()
    {
        var control = Target?.Name;
        if (string.IsNullOrWhiteSpace(control)) control = Target?.AutomationId ?? "";
        var waitKind = Wait?.Kind switch
        {
            WaitKind.WindowPresent => "window",
            WaitKind.ElementPresent => "element",
            WaitKind.ElementGone => "gone",
            WaitKind.Delay => "moment",
            _ => "",
        };
        var waitOn = Wait?.Kind == WaitKind.WindowPresent
            ? Program(Wait.Value)
            : Wait?.Target?.Name ?? Wait?.Target?.AutomationId ?? "";

        return new StepShape(
            Kind.ToString(),
            Program(Kind == StepKind.Launch ? Text : Target?.Process),
            control,
            string.Join("+", Keys ?? new List<string>()),
            waitKind,
            waitOn);
    }

    /// <summary>A program as a person writes it: no extension, no path.</summary>
    private static string Program(string? process)
    {
        if (string.IsNullOrWhiteSpace(process)) return "it";
        var name = process.Trim();
        var slash = name.LastIndexOfAny(new[] { '\\', '/' });
        if (slash >= 0 && slash < name.Length - 1) name = name[(slash + 1)..];
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        return name;
    }

    public string Describe()
    {
        return Kind switch
        {
            StepKind.Launch => $"launch {Text}",
            StepKind.Invoke => $"invoke {Target?.Describe()}",
            StepKind.Focus => $"focus {Target?.Describe()}",
            StepKind.SetText => $"type into {Target?.Describe()}",
            StepKind.Keys => $"keys {string.Join("+", Keys ?? new List<string>())}",
            StepKind.Click => $"click {Target?.Describe()}",
            StepKind.Wait => $"wait {Wait?.Kind} {Wait?.Value ?? Wait?.Target?.Describe()}",
            _ => Kind.ToString(),
        };
    }
}

/// <summary>An assertion as fields rather than a sentence. See <see cref="Assertion.Shape"/>.</summary>
public sealed record AssertionShape(string Kind, string Value, string Control, string Program);

/// <summary>A step as fields rather than a sentence. See <see cref="Step.Shape"/>.</summary>
public sealed record StepShape(string Kind, string Program, string Control, string Keys, string Wait, string WaitOn);

public enum AssertionKind
{
    WindowPresent,
    TextPresent,
    ElementPresent,
    ElementValue,
    FileExists,
    ProcessRunning,
    /// <summary>
    /// The control is not on the screen any more. A press that closes its own window is checkable this way, and it is
    /// evaluated against the live app at run time like every other check: a run where the press did nothing finds the
    /// control still there and fails.
    /// </summary>
    ElementGone,
}

/// <summary>
/// The checks this skill's person has been offered and declined, by the words the check describes itself in. It is what
/// keeps the offer from becoming a nag: a check that was declined is never offered again on a timer, and only comes back
/// when a later run's recording shows it would have failed.
/// </summary>
public sealed class DeclinedCheck
{
    public string Describes { get; set; } = "";
    public DateTimeOffset DeclinedAt { get; set; }
}

public sealed class Assertion
{
    public AssertionKind Kind { get; set; }
    /// <summary>What the assertion looks for: a window title, a piece of text, a file path, a process name.</summary>
    public string Value { get; set; } = "";
    public ElementTarget? Target { get; set; }
    public string Describe() => Target is null ? $"{Kind}(\"{Value}\")" : $"{Kind}(\"{Value}\" on {Target.Describe()})";

    /// <summary>
    /// The assertion as fields, for the same reason <see cref="Step.Shape"/> exists: "ProcessRunning(\"notepad\")" is a
    /// function call, and a person reading a card in Arabic should get a sentence in Arabic.
    /// </summary>
    public AssertionShape Shape()
    {
        var control = Target?.Name;
        if (string.IsNullOrWhiteSpace(control)) control = Target?.AutomationId ?? "";
        return new AssertionShape(Kind.ToString(), Value, control, Target?.Process ?? "");
    }
}

public enum ParameterKind
{
    /// <summary>A value the person gives, or one the recording already holds. The same on every run.</summary>
    Fixed,
    /// <summary>A value that has to be written fresh each run: a description, a title, a colour judged against an image.</summary>
    Slot,
}

public sealed class Parameter
{
    public string Name { get; set; } = "";
    public string Sample { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Fixed, or a slot that something has to write at run time.</summary>
    public ParameterKind Kind { get; set; } = ParameterKind.Fixed;

    /// <summary>For a slot: what whoever fills it is asked to write.</summary>
    public string? Prompt { get; set; }

    /// <summary>For a slot: the shape the answer has to take, so a cheap model and an expensive one are asked the same thing.</summary>
    public string? Shape { get; set; }

    /// <summary>For a slot: the facts from the run it should read, one "name = value" per line.</summary>
    public List<string> Inputs { get; set; } = new();

    /// <summary>
    /// Set when a person decided the value: the slot is answered by <see cref="Sample"/> from then on and needs no model.
    /// </summary>
    public bool Pinned { get; set; }

    public bool IsSlot => Kind == ParameterKind.Slot;
}

public sealed class RecordedOn
{
    public string Machine { get; set; } = "";
    public string Windows { get; set; } = "";
    public string? Screen { get; set; }
    /// <summary>The screen size and scale the task was recorded at, which is what makes geometry trustworthy.</summary>
    public int ScreenWidth { get; set; }
    public int ScreenHeight { get; set; }
    public double DpiScale { get; set; }
}

/// <summary>
/// One thing the policy worked out on a screen it did not know, kept so the same screen never has to be worked
/// out twice. It is a proposal that was accepted, with the sentence that explained it.
/// </summary>
public sealed class LearnedTarget
{
    /// <summary>The situation on screen, from <see cref="Policy.ShapeKey"/>.</summary>
    public string ShapeKey { get; set; } = "";
    public int StepIndex { get; set; }
    public ElementTarget Target { get; set; } = new();
    public double Confidence { get; set; }
    public string Why { get; set; } = "";
    public string Consultant { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

public sealed class Skill
{
    public string SchemaVersion { get; set; } = "1";
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTimeOffset RecordedAt { get; set; }
    public RecordedOn RecordedOn { get; set; } = new();
    public List<Parameter> Parameters { get; set; } = new();
    public List<Step> Steps { get; set; } = new();
    public List<Assertion> Assertions { get; set; } = new();

    /// <summary>Checks this person was offered and said not now to, so the offer does not come back on a timer.</summary>
    public List<DeclinedCheck> DeclinedChecks { get; set; } = new();

    /// <summary>How this skill came to exist: "taught" when a person did the task once, "asked" when a model worked it out.</summary>
    public string? Origin { get; set; }

    /// <summary>What the person asked for, in their words, when a model worked the task out.</summary>
    public string? Asked { get; set; }

    /// <summary>What the policy learned on screens it did not recognise, so it never has to ask twice.</summary>
    public List<LearnedTarget>? Learned { get; set; }

    /// <summary>
    /// What was left out of this skill and why, in a sentence a person can read. A skill compiled from a model run
    /// drops the steps the app refused, and says so here: a file that silently forgot its own history is a file
    /// nobody can debug later.
    /// </summary>
    public List<string> Provenance { get; set; } = new();
}

/// <summary>One rewrite of a step's target, kept so a person can see what changed and put it back.</summary>
public sealed class HealEntry
{
    public DateTimeOffset At { get; set; }
    public string Reason { get; set; } = "";
    public ElementTarget? Before { get; set; }
    public ElementTarget? After { get; set; }
    public double Confidence { get; set; }
    public string Model { get; set; } = "";
}
