namespace Dastur.Core.Replay;

/// <summary>
/// Every code the program can send a window to say in its own language.
///
/// One list, so a code cannot be invented at a call site and shown to a person as a raw token: the strings sweep reads
/// this file and fails when a table has no sentence for one of these, and the table cannot grow a sentence nothing sends.
/// </summary>
public static class FailureCodes
{
    public const string Ceiling = "ceiling";
    public const string ControlNotVisible = "control-not-visible";
    public const string ControlNotMatched = "control-not-matched";
    public const string WindowNotPresent = "window-not-present";
    public const string ProgramNotRunning = "program-not-running";
    public const string AssertionValue = "assertion-value";
    public const string AssertionPresent = "assertion-present";
    public const string AssertionText = "assertion-text";
    public const string AssertionWindow = "assertion-window";
    public const string AssertionProcess = "assertion-process";
    public const string AssertionFile = "assertion-file";
    /// <summary>The control was still on the screen when the skill said it would be gone.</summary>
    public const string AssertionGone = "assertion-gone";
    /// <summary>Every step ran, and nothing in the skill could have caught one that did nothing.</summary>
    public const string NoCheck = "no-check";
}
