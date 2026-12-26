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

            var (ok, detail, wanted, saw, where) = Check(assertion, value!, resolver, desktop);
            results.Add(new AssertionOutcome
            {
                Assertion = assertion.Describe(),
                Ok = ok,
                Detail = detail,
                // A code only where the window has a sentence for it. A kind without one keeps the engine's sentence,
                // which is the honest state of it rather than a token nothing can say.
                Code = assertion.Kind == AssertionKind.ElementValue && !ok ? "assertion-value" : null,
                Wanted = wanted,
                Saw = saw,
                Where = where,
            });
        }
        return results;
    }

    private static (bool Ok, string Detail, string? Wanted, string? Saw, string? Where) Check(
        Assertion assertion, string value, IElementResolver resolver, IDesktop desktop)
    {
        switch (assertion.Kind)
        {
            case AssertionKind.WindowPresent:
                return resolver.WindowPresent(value)
                    ? (true, $"window \"{value}\" is on screen", value, null, "the window")
                    : (false, $"no window matching \"{value}\"; open windows: {string.Join(", ", resolver.WindowTitles())}",
                        value, string.Join(", ", resolver.WindowTitles()), "the window");

            case AssertionKind.ProcessRunning:
                return desktop.ProcessRunning(value)
                    ? (true, $"{value} is running", value, null, "the program")
                    : (false, $"{value} is not running", value, null, "the program");

            case AssertionKind.FileExists:
                return desktop.FileExists(value)
                    ? (true, $"{value} exists", value, null, "the file")
                    : (false, $"{value} does not exist", value, null, "the file");

            case AssertionKind.TextPresent:
            {
                if (assertion.Target is not null)
                {
                    var found = Targeting.ElementMatcher.Choose(assertion.Target, resolver.Find(assertion.Target));
                    if (found.Status != Targeting.MatchStatus.Unique || found.Element is null)
                        return (false, $"{assertion.Target.Describe()} not found: {found.Detail}", value, null, assertion.Target.Describe());
                    var text = resolver.TextOf(found.Element) ?? "";
                    return text.Contains(value, StringComparison.Ordinal)
                        ? (true, "text present", value, text, assertion.Target.Describe())
                        : (false, $"{assertion.Target.Describe()} reads \"{Trim(text)}\", which does not contain \"{value}\"",
                            value, text, assertion.Target.Describe());
                }
                foreach (var title in resolver.WindowTitles())
                    if (title.Contains(value, StringComparison.Ordinal))
                        return (true, $"\"{value}\" appears in window \"{title}\"", value, title, "the window title");
                return (false, $"\"{value}\" is not in any window title", value, null, "the window title");
            }

            case AssertionKind.ElementPresent:
            {
                if (assertion.Target is null) return (false, "element assertion has no target", null, null, null);
                return resolver.IsPresent(assertion.Target)
                    ? (true, "element present", null, null, assertion.Target.Describe())
                    : (false, $"{assertion.Target.Describe()} is not present", null, null, assertion.Target.Describe());
            }

            case AssertionKind.ElementValue:
            {
                if (assertion.Target is null) return (false, "value assertion has no target", null, null, null);
                var found = Targeting.ElementMatcher.Choose(assertion.Target, resolver.Find(assertion.Target));
                if (found.Status != Targeting.MatchStatus.Unique || found.Element is null)
                    return (false, $"{assertion.Target.Describe()} not found: {found.Detail}", value, null, assertion.Target.Describe());
                var current = resolver.ValueOf(found.Element) ?? "";
                return string.Equals(current, value, StringComparison.Ordinal)
                    ? (true, "value matches", value, current, assertion.Target.Describe())
                    : (false, $"value is \"{Trim(current)}\", expected \"{value}\"", value, current, assertion.Target.Describe());
            }

            default:
                return (false, $"unknown assertion {assertion.Kind}", null, null, null);
        }
    }

    private static string Trim(string s) => s.Length <= 80 ? s : s[..80] + "...";
}
