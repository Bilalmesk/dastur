using Dastur.Core.Model;

namespace Dastur.Core.Replay;

public static class AssertionEvaluator
{
    public static List<AssertionOutcome> Evaluate(
        Skill skill,
        IReadOnlyDictionary<string, string> values,
        IElementResolver resolver,
        IDesktop desktop)
    {
        var results = new List<AssertionOutcome>();
        foreach (var assertion in skill.Assertions)
        {
            var (value, missing) = ParamBinder.Bind(assertion.Value, values);
            if (missing.Count > 0)
            {
                results.Add(new AssertionOutcome
                {
                    Assertion = assertion.Describe(),
                    Ok = false,
                    Detail = $"no value for parameter(s): {string.Join(", ", missing)}",
                });
                continue;
            }

            var checked_ = Check(assertion, value!, resolver, desktop);
            results.Add(new AssertionOutcome
            {
                Assertion = assertion.Describe(),
                Ok = checked_.Ok,
                Detail = checked_.Detail,
                // A code only where the window has a sentence for it. A kind without one keeps the engine's sentence,
                // which is the honest state of it rather than a token nothing can say.
                Code = !checked_.Ok ? assertion.Kind switch
                {
                    AssertionKind.ElementValue => FailureCodes.AssertionValue,
                    AssertionKind.ElementPresent => FailureCodes.AssertionPresent,
                    AssertionKind.TextPresent => FailureCodes.AssertionText,
                    AssertionKind.WindowPresent => FailureCodes.AssertionWindow,
                    AssertionKind.ProcessRunning => FailureCodes.AssertionProcess,
                    AssertionKind.FileExists => FailureCodes.AssertionFile,
                    AssertionKind.ElementGone => FailureCodes.AssertionGone,
                    _ => null,
                } : null,
                Wanted = checked_.Wanted,
                Saw = checked_.Saw,
                Where = checked_.Where,
                WhereKind = checked_.WhereKind,
                WhereName = checked_.WhereName,
                WhereId = checked_.WhereId,
                WhereProcess = checked_.WhereProcess,
                SawList = checked_.SawList is null ? new() : new List<string>(checked_.SawList),
            });
        }
        return results;
    }

    /// <summary>
    /// What one check found. The place it looked is here twice on purpose: as the engine's English sentence for the log,
    /// and in parts - the control's kind as a token the window has a word for, and the target's own names - so the
    /// window can say it in its own language without a word of ours in it.
    /// </summary>
    private sealed record Checked(bool Ok, string Detail, string? Wanted, string? Saw, string? Where,
        string WhereKind = "", string WhereName = "", string WhereId = "", string WhereProcess = "",
        IReadOnlyList<string>? SawList = null);

    private static Checked Check(Assertion assertion, string value, IElementResolver resolver, IDesktop desktop)
    {
        static Checked At(bool ok, string detail, string? wanted, string? saw, ElementTarget target) =>
            new(ok, detail, wanted, saw, target.Describe(),
                ControlKinds.Token(target.ControlType), target.Name ?? "", target.AutomationId ?? "", target.Process ?? "");

        switch (assertion.Kind)
        {
            case AssertionKind.WindowPresent:
                return resolver.WindowPresent(value)
                    ? new(true, $"window \"{value}\" is on screen", value, null, "the window")
                    : new(false, $"no window matching \"{value}\"; open windows: {string.Join(", ", resolver.WindowTitles())}",
                        value, string.Join(", ", resolver.WindowTitles()), "the window", SawList: resolver.WindowTitles().ToArray());

            case AssertionKind.ProcessRunning:
                return desktop.ProcessRunning(value)
                    ? new(true, $"{value} is running", value, null, "the program")
                    : new(false, $"{value} is not running", value, null, "the program");

            case AssertionKind.FileExists:
                return desktop.FileExists(value)
                    ? new(true, $"{value} exists", value, null, "the file")
                    : new(false, $"{value} does not exist", value, null, "the file");

            case AssertionKind.TextPresent:
            {
                if (assertion.Target is not null)
                {
                    var found = Targeting.ElementMatcher.Choose(assertion.Target, resolver.Find(assertion.Target));
                    if (found.Status != Targeting.MatchStatus.Unique || found.Element is null)
                        return At(false, $"{assertion.Target.Describe()} not found: {found.Detail}", value, null, assertion.Target);
                    var text = resolver.TextOf(found.Element) ?? "";
                    return text.Contains(value, StringComparison.Ordinal)
                        ? At(true, "text present", value, text, assertion.Target)
                        : At(false, $"{assertion.Target.Describe()} reads \"{Trim(text)}\", which does not contain \"{value}\"",
                            value, text, assertion.Target);
                }
                foreach (var title in resolver.WindowTitles())
                    if (title.Contains(value, StringComparison.Ordinal))
                        return new(true, $"\"{value}\" appears in window \"{title}\"", value, title, "the window title");
                return new(false, $"\"{value}\" is not in any window title", value, null, "the window title");
            }

            case AssertionKind.ElementPresent:
            {
                if (assertion.Target is null) return new(false, "element assertion has no target", null, null, null);
                return resolver.IsPresent(assertion.Target)
                    ? At(true, "element present", null, null, assertion.Target)
                    : At(false, $"{assertion.Target.Describe()} is not present", null, null, assertion.Target);
            }

            case AssertionKind.ElementGone:
            {
                // Asked of the live screen every time, like every other check: nothing here is read back from the
                // recording. A press that closed its window leaves the control gone; a press that did nothing leaves it
                // where it was, and this is what notices.
                if (assertion.Target is null) return new(false, "gone assertion has no target", null, null, null);
                return resolver.IsPresent(assertion.Target)
                    ? At(false, $"{assertion.Target.Describe()} is still on screen", null, null, assertion.Target)
                    : At(true, "element gone", null, null, assertion.Target);
            }

            case AssertionKind.ElementValue:
            {
                if (assertion.Target is null) return new(false, "value assertion has no target", null, null, null);
                var found = Targeting.ElementMatcher.Choose(assertion.Target, resolver.Find(assertion.Target));
                if (found.Status != Targeting.MatchStatus.Unique || found.Element is null)
                    return At(false, $"{assertion.Target.Describe()} not found: {found.Detail}", value, null, assertion.Target);
                var current = resolver.ValueOf(found.Element) ?? "";
                return string.Equals(current, value, StringComparison.Ordinal)
                    ? At(true, "value matches", value, current, assertion.Target)
                    : At(false, $"value is \"{Trim(current)}\", expected \"{value}\"", value, current, assertion.Target);
            }

            default:
                return new(false, $"unknown assertion {assertion.Kind}", null, null, null);
        }
    }

    private static string Trim(string s) => s.Length <= 80 ? s : s[..80] + "...";
}
