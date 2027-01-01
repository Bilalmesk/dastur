using System.Text.Json.Serialization;
using Dastur.Core.Capture;
using Dastur.Core.Model;

namespace Dastur.Core.Ask;

public enum AskActionKind
{
    Launch,
    Click,
    SetText,
    Keys,
    Wait,
    Done,
    /// <summary>The model could not find the thing it needs, and says so instead of guessing.</summary>
    Lost,
}

/// <summary>One thing to do next, as the model saw it. Never more than one per turn.</summary>
public sealed class AskAction
{
    public AskActionKind Kind { get; set; }
    public ElementTarget? Target { get; set; }
    public string? Text { get; set; }
    public List<string>? Keys { get; set; }
    public string? Process { get; set; }
    public int WaitMs { get; set; }
    /// <summary>What the model thinks this does, in its own words, so a person can read the trail afterwards.</summary>
    public string Why { get; set; } = "";
    /// <summary>Set by the model when the control itself is one that changes or destroys something.</summary>
    public bool Destructive { get; set; }
}

public sealed class AskContext
{
    public string Goal { get; set; } = "";

    /// <summary>
    /// What the app will require before it calls the run finished, said plainly so the model knows the finish line is
    /// not its own opinion. Empty when the ask named nothing the app can check.
    /// </summary>
    public string FinishRequirement { get; set; } = "";
    public byte[]? Screenshot { get; set; }
    public List<string> AlreadyDone { get; set; } = new();

    /// <summary>
    /// What the app can see for itself, said to the model in its next turn. A model shown an unchanged screen and told
    /// nothing repeats the step it already did, because from where it stands nothing has changed - measured on the
    /// runner, three times over. The app knows what it can see, and not saying it is the same fault as a proof line
    /// that names the wrong window.
    /// </summary>
    public string AppSees { get; set; } = "";

    /// <summary>
    /// The person's own words, as the ask quoted them - one entry per set of quotes. A goal that quotes two sets of
    /// words is a goal about two things, and on a screen with two fields that is worth saying before the first step
    /// rather than after a run has filled one of them: the instruction can only say what the goal itself holds.
    /// </summary>
    public List<string> Quoted { get; set; } = new();

    public int Step { get; set; }
}

/// <summary>
/// The answer to "is the task finished?", with the model's own words kept. A boolean alone cannot tell a run that
/// ignored the model from one where the model said no.
/// </summary>
public sealed class FinishAnswer
{
    public bool Done { get; set; }
    public string Said { get; set; } = "";

    /// <summary>
    /// Whether the model was shown the screen when it answered. A yes from a model that only read a list of control
    /// names is not evidence the task is finished; a yes from one that looked at the screen is a second opinion.
    /// </summary>
    public bool SawTheScreen { get; set; }
}

public enum AskStatus
{
    Running,
    Done,
    /// <summary>Stopped on a step that changes or destroys something, and is waiting for the person.</summary>
    NeedsApproval,
    /// <summary>Stopped because it no longer knows where it is. Says so, and does nothing else.</summary>
    Lost,
    /// <summary>Stopped because the step budget ran out.</summary>
    GaveUp,
    /// <summary>Stopped because the same action was taken again and again without anything changing.</summary>
    Stuck,
    Failed,
    /// <summary>Stopped because the person asked it to, or because it had run long enough.</summary>
    Stopped,
}

public sealed class AskStep
{
    public int Index { get; set; }
    public AskAction Action { get; set; } = new();
    public bool Executed { get; set; }

    /// <summary>How long the step took on the screen. Zero when it was never taken, which is not the same as instant.</summary>
    public int Ms { get; set; }

    /// <summary>
    /// Which window was in front when the app judged this step. The app looks at whatever is in front, and a run that
    /// says the word was not on the screen has to say which screen it read.
    /// </summary>
    public string? WindowAtCheck { get; set; }

    /// <summary>
    /// The controls the app was looking at when it judged this step, as type, name and what it held. A run that says
    /// "there is no field on this screen" has to say which screen, or the next person is guessing.
    /// </summary>
    public string? ScreenSeen { get; set; }
    public string? Detail { get; set; }

    /// <summary>
    /// The control this step actually resolved, as it was at that moment. The action above says what the model asked
    /// for; this says what answered, which is the only way a person can see that the answer went to the wrong place.
    /// </summary>
    public ElementTarget? Found { get; set; }

    /// <summary>
    /// Whether what it typed was a secret, and so was never kept. The count is kept instead.
    /// </summary>
    public bool UsedSecret { get; set; }
    public int UsedChars { get; set; }
    /// <summary>
    /// What the model answered when asked, after this step, whether the task was finished. Kept because a run that
    /// stops has to say whether the model thought it was done and was ignored, or said it was not done and meant it.
    /// </summary>
    public string? FinishSaid { get; set; }

    /// <summary>What the app's own check saw after this step: the word it found and where, or that it was not there.</summary>
    public string? EvidenceSaid { get; set; }

    /// <summary>Set when the app and the model did not agree about whether the task was finished.</summary>
    public string? Disagreement { get; set; }

    /// <summary>
    /// Set when the app refused this step as not having advanced the run - pressing Save while the words the person
    /// quoted were still not on screen, for instance. A refused step is not compiled into the skill, but it is not
    /// forgotten either: the skill keeps a note of how many were dropped and why.
    /// </summary>
    public string? Refused { get; set; }
}

public sealed class AskResult
{
    public AskStatus Status { get; set; }
    public List<AskStep> Steps { get; set; } = new();
    public string? Message { get; set; }

    /// <summary>
    /// Why it stopped, as a token the window has a sentence for. Empty when the status alone says it. A stop that the
    /// window would otherwise describe wrongly - "this changes something" for a control nothing is written on - gets
    /// its own code, so an Arabic window says the true thing rather than the nearest thing.
    /// </summary>
    public string ReasonCode { get; set; } = "";

    /// <summary>
    /// What actually went wrong, in the words the program produced, for the record. The person gets
    /// <see cref="Message"/>, which says what to check; this says what the machine said.
    /// </summary>
    public string? Detail { get; set; }
    /// <summary>What was actually done, ready to be compiled into a skill. Only present when the task finished.</summary>
    public Recording? Recording { get; set; }
    public AskStep? Pending { get; set; }

    /// <summary>What the ask said success would look like, and what the app therefore looked for.</summary>
    public string Evidence { get; set; } = "";

    /// <summary>Every place the app's own check and the model disagreed, in the order they happened.</summary>
    public List<string> Disagreements { get; set; } = new();

    /// <summary>
    /// What was left out of the recording this run would compile into, and why. Carried into the skill so the file
    /// says what it does not contain.
    /// </summary>
    public List<string> Provenance { get; set; } = new();
}
