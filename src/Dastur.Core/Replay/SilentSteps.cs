using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>
/// The steps that can do nothing and still look fine. A press, a click, a typed key and a typed word either land or do
/// not, and nothing about them throws when they miss: the run carries on to the end, every step reports that it was
/// done, and "no step failed" then reads as "it worked". The only thing that can tell the difference is a check the
/// step could change, so this asks whether the skill holds one - and a run that does not is not called verified.
///
/// The rule lives here rather than in the compiler because a skill recorded before this existed has to get the same
/// answer as one recorded after it: the verdict is worked out from the skill at the moment it runs, not stamped into
/// the skill when it was recorded.
/// </summary>
public static class SilentSteps
{
    public static bool CanFailSilently(Step step) => step.Kind is
        StepKind.Invoke or StepKind.Focus or StepKind.Click or StepKind.SetText or StepKind.Keys;

    /// <summary>
    /// Whether this check could fail because of that step. A window being present never covers a press: the window was
    /// on screen before the press, so the check passes whatever the press did. That is the case measured on the runner,
    /// where a press that landed and changed nothing was recorded as verified with the window as its only check.
    /// </summary>
    public static bool Covers(Step step, Assertion check) => check.Kind switch
    {
        AssertionKind.WindowPresent => false,
        // Text on the control the step acted on: the step could change it.
        AssertionKind.TextPresent => Same(step.Target, check.Target),
        // Something appearing or gone, a control's value, a file, a program: each is something the work could change.
        AssertionKind.ElementPresent or AssertionKind.ElementGone or AssertionKind.ElementValue
            or AssertionKind.FileExists or AssertionKind.ProcessRunning => true,
        _ => false,
    };

    private static bool Same(ElementTarget? a, ElementTarget? b) =>
        a is not null && b is not null && string.Equals(a.Describe(), b.Describe(), StringComparison.Ordinal);

    /// <summary>The steps nothing in this skill could tell were done.</summary>
    public static List<Step> Unchecked(Skill skill) =>
        skill.Steps.Where(CanFailSilently)
            .Where(s => !skill.Assertions.Any(a => Covers(s, a)))
            .ToList();

    /// <summary>The control a step acted on, with the window it acted in, in the target's own words.</summary>
    public static string What(Step step)
    {
        var control = step.Target?.Name;
        if (string.IsNullOrWhiteSpace(control)) control = step.Target?.AutomationId;
        if (string.IsNullOrWhiteSpace(control)) control = step.Target?.ControlType ?? "a control";
        return step.Kind == StepKind.Keys
            ? $"the keys {string.Join("+", step.Keys ?? new List<string>())}"
            : $"\"{control}\"";
    }

    /// <summary>
    /// The record's line for a run whose steps all ran and which holds no check that could have failed. It names what
    /// nobody checked, because "unverified" on its own is a word a person cannot act on.
    /// </summary>
    public static string Sentence(IReadOnlyList<Step> steps)
    {
        if (steps.Count == 0) return "";
        var named = string.Join(" or ", steps.Take(2).Select(What));
        return $"every step ran, and nothing here checks what {named} did, so this run does not claim it worked";
    }
}
