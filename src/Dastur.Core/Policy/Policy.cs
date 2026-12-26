using Dastur.Core.Healing;
using Dastur.Core.Model;
using Dastur.Core.Targeting;

namespace Dastur.Core.Policy;

/// <summary>The screen as the app can see it: how big it is and how much everything is scaled.</summary>
public sealed record ScreenInfo(int Width, int Height, double DpiScale)
{
    public static ScreenInfo Unknown { get; } = new(0, 0, 1);

    public bool IsKnown => Width > 0 && Height > 0;

    public string Describe() => IsKnown ? $"{Width}x{Height} at {DpiScale:0.##}x" : "an unknown screen";

    /// <summary>The screen as a person reads it in a sentence: the size, and the scale only when it is not 1.</summary>
    public string Plain() => IsKnown
        ? (Math.Abs(DpiScale - 1) < 0.01 ? $"{Width}x{Height}" : $"{Width}x{Height} at {DpiScale:0.##}x")
        : "an unknown screen";

    public bool SameAs(ScreenInfo other) =>
        IsKnown && other.IsKnown && Width == other.Width && Height == other.Height &&
        Math.Abs(DpiScale - other.DpiScale) < 0.01;
}

/// <summary>
/// A name for the situation on screen: the screen, the window, and which controls are there. Two screens with the
/// same key are the same situation, so what was learned on one applies to the other.
/// </summary>
public static class ShapeKey
{
    public static string Of(ScreenInfo screen, string? windowTitle, IEnumerable<ElementTarget> controls)
    {
        var parts = controls
            .Select(c => $"{c.ControlType}:{c.Name}:{c.AutomationId}")
            .OrderBy(s => s, StringComparer.Ordinal);

        var material = $"{screen.Width}x{screen.Height}@{screen.DpiScale:0.##}|{Normalize(windowTitle)}|{string.Join(";", parts)}";
        return Hash(material).ToString("x8");
    }

    private static string Normalize(string? title) =>
        new((title ?? "").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    /// <summary>FNV-1a: short, stable, and nothing to do with cryptography.</summary>
    private static uint Hash(string text)
    {
        var hash = 2166136261u;
        foreach (var c in text)
        {
            hash ^= c;
            hash *= 16777619u;
        }
        return hash;
    }
}

public enum PolicyOutcome
{
    /// <summary>Do this, and the reason says why.</summary>
    Act,
    /// <summary>The policy does not know, so it asks what it was told to ask.</summary>
    Ask,
    /// <summary>Stop, and say plainly what was missing.</summary>
    Stop,
}

/// <summary>
/// One decision about one step: which rule decided, how sure it is, and the sentence a person would read.
/// The reason is the point of the whole component: a run can explain itself.
/// </summary>
public sealed record Decision(
    string Rule,
    PolicyOutcome Outcome,
    double Confidence,
    string Reason,
    FoundElement? Element = null,
    PolicyQuestion? Question = null,
    WhyShape? Why = null);

/// <summary>A control as a person names it: its name, or its automation id when it has no name.</summary>
internal static class WhyWords
{
    public static string ControlOf(ElementTarget? target)
    {
        if (target is null) return "";
        return !string.IsNullOrWhiteSpace(target.Name) ? target.Name : target.AutomationId ?? "";
    }
}

/// <summary>What one step of a run decided, kept in the run's record so the history can explain itself.</summary>
public sealed class StepDecision
{
    public int StepIndex { get; set; }
    public string Step { get; set; } = "";
    public string Rule { get; set; } = "";
    public double Confidence { get; set; }
    public string Reason { get; set; } = "";
    public bool Learned { get; set; }

    /// <summary>
    /// The same explanation as fields, for a window that is not in English. Absent in records written before it existed,
    /// which is why the page falls back to <see cref="Reason"/>: an old run still explains itself, in English.
    /// </summary>
    public WhyShape? Why { get; set; }
}

/// <summary>
/// Why a step went where it went, as fields rather than a sentence: the control, where it was found, what the screen is,
/// and - for a screen that was worked out before - what the model said and when. The kinds are the sentences the policy
/// knows how to say; anything not here falls back to the English sentence.
/// </summary>
public sealed record WhyShape(
    string Kind,
    string Control = "",
    string ControlType = "",
    string Where = "",
    string Screen = "",
    string LearnedWhy = "",
    string LearnedOn = "",
    string Consultant = "");

/// <summary>Everything the policy is allowed to look at when it decides.</summary>
public sealed class PolicyContext
{
    public Skill Skill { get; init; } = new();
    public Step Step { get; init; } = new();
    public ElementTarget Wanted { get; init; } = new();
    /// <summary>What the matcher made of the screen, or null when the step has no control to find.</summary>
    public MatchResult? Match { get; init; }
    public IReadOnlyList<FoundElement> Candidates { get; init; } = Array.Empty<FoundElement>();
    public ScreenInfo Screen { get; init; } = ScreenInfo.Unknown;
    public IReadOnlyList<string> WindowTitles { get; init; } = Array.Empty<string>();
    public bool HasConsultant { get; init; }

    /// <summary>Where the control's window is now, when the resolver can say. Used to check the anchor.</summary>
    public Bounds? WindowBounds { get; init; }

    /// <summary>The name for this situation, so what was learned before can be found again.</summary>
    public string ShapeKey => Policy.ShapeKey.Of(Screen, WindowTitles.FirstOrDefault(), Candidates.Select(c => c.Target));

    public bool WindowOnScreen =>
        Step.WindowTitle is { Length: > 0 } title &&
        WindowTitles.Any(t => t.Contains(title, StringComparison.OrdinalIgnoreCase));
}

/// <summary>One rule in the decision table. Returning null means "not my call".</summary>
public interface IPolicyRule
{
    string Name { get; }
    Decision? Consider(PolicyContext context);
}

/// <summary>
/// The decision table, in order. Each rule either acts, says it does not know, or hands over to the next rule;
/// the first one with something to say decides, and the decision carries the sentence that explains it.
/// </summary>
public sealed class PolicyEngine
{
    private readonly IReadOnlyList<IPolicyRule> _rules;

    public PolicyEngine(IReadOnlyList<IPolicyRule>? rules = null) =>
        _rules = rules ?? new IPolicyRule[]
        {
            new GeometryRule(),
            new DescriptionRule(),
            new WindowRule(),
            new ShapeRule(),
            new ModelRule(),
        };

    public static PolicyEngine Default { get; } = new();

    public IReadOnlyList<IPolicyRule> Rules => _rules;

    public Decision Decide(PolicyContext context)
    {
        foreach (var rule in _rules)
        {
            var decision = rule.Consider(context);
            if (decision is not null) return decision;
        }

        return new Decision("none", PolicyOutcome.Stop, 0, "no rule in the table had anything to say about this screen");
    }
}

/// <summary>
/// The control is where the skill recorded it, on the screen the skill was recorded on. This is the cheapest rung
/// and the surest: nothing has moved, so nothing has to be worked out.
/// </summary>
public sealed class GeometryRule : IPolicyRule
{
    public string Name => "geometry";

    public Decision? Consider(PolicyContext context)
    {
        var wanted = context.Wanted;
        if (wanted.LastBounds is null) return null;
        if (!context.Screen.SameAs(SkillScreen(context.Skill))) return null;
        if (context.Match?.Element is not { } match) return null;

        var found = match.Target;
        var sameIdentity =
            (!string.IsNullOrEmpty(wanted.AutomationId) && wanted.AutomationId == found.AutomationId) ||
            (!string.IsNullOrEmpty(wanted.Name) && string.Equals(wanted.Name, found.Name, StringComparison.OrdinalIgnoreCase));
        if (!sameIdentity) return null;

        var where = $"{wanted.LastBounds.X},{wanted.LastBounds.Y}";
        var atRecorded = found.LastBounds is { } bounds &&
                         bounds.X == wanted.LastBounds.X && bounds.Y == wanted.LastBounds.Y;

        // The window has moved, but the control is at the same place inside it: that is the anchor, and it is
        // worth more than a name match because it does not depend on anything being renamed.
        if (!atRecorded && wanted.AnchorX is { } ax && wanted.AnchorY is { } ay &&
            context.WindowBounds is { } window && found.LastBounds is { } current &&
            Math.Abs(current.X - (window.X + ax)) <= 2 && Math.Abs(current.Y - (window.Y + ay)) <= 2)
        {
            return new Decision(Name, PolicyOutcome.Act, 0.97,
                $"{wanted.Describe()} is {ax},{ay} inside its window, which is now at {window.X},{window.Y} on " +
                $"{context.Screen.Describe()}: the window moved, the control did not",
                match,
                Why: new WhyShape("window-moved", WhyWords.ControlOf(wanted), wanted.ControlType,
                    Where: $"{ax},{ay}", Screen: context.Screen.Plain()));
        }

        return atRecorded
            ? new Decision(Name, PolicyOutcome.Act, 0.99,
                $"{wanted.Describe()} is at {where} on {context.Screen.Describe()}, exactly where the skill put it",
                match,
                Why: new WhyShape("where-recorded", WhyWords.ControlOf(wanted), wanted.ControlType,
                    Where: where, Screen: context.Screen.Plain()))
            : new Decision(Name, PolicyOutcome.Act, 0.9,
                $"{wanted.Describe()} is on {context.Screen.Describe()} where the skill recorded it, though the window moved",
                match,
                Why: new WhyShape("screen-moved", WhyWords.ControlOf(wanted), wanted.ControlType,
                    Where: where, Screen: context.Screen.Plain()));
    }

    private static ScreenInfo SkillScreen(Skill skill) =>
        new(skill.RecordedOn.ScreenWidth, skill.RecordedOn.ScreenHeight, skill.RecordedOn.DpiScale);
}

/// <summary>
/// The control is not where it was, but the screen still holds exactly one thing that matches what the step says
/// it is. Confidence follows the evidence: an automation id is nearly certain, a name is good, a type alone is not.
/// </summary>
public sealed class DescriptionRule : IPolicyRule
{
    public string Name => "description";

    public Decision? Consider(PolicyContext context)
    {
        if (context.Match is not { Status: MatchStatus.Unique, Element: { } } unique) return null;

        var wanted = context.Wanted;
        var found = context.Match.Element.Target;
        var byId = !string.IsNullOrEmpty(wanted.AutomationId) && wanted.AutomationId == found.AutomationId;

        return new Decision(Name, PolicyOutcome.Act, byId ? 0.95 : 0.85,
            byId
                ? $"{wanted.Describe()} was found by its automation id, so it is the same control even though the screen is not the recorded one"
                : $"{wanted.Describe()} was found by name and type on {context.Screen.Describe()}",
            unique.Element,
            Why: new WhyShape(byId ? "by-id" : "by-name", WhyWords.ControlOf(wanted), wanted.ControlType,
                Where: found.LastBounds is { } at ? $"{at.X},{at.Y}" : "",
                Screen: context.Screen.Plain()));
    }
}

/// <summary>
/// The window the step belongs to is on screen, so the control is probably about to appear or is scrolled out of
/// sight. The policy acts, but at low confidence, and the engine looks again before doing anything else.
/// </summary>
public sealed class WindowRule : IPolicyRule
{
    public string Name => "window";

    public Decision? Consider(PolicyContext context) =>
        context.WindowOnScreen
            ? new Decision(Name, PolicyOutcome.Act, 0.6,
                $"\"{context.Step.WindowTitle}\" is on screen, so the window is right and the control is not visible yet",
                // The window's title goes in the control slot, because that is the name this sentence says out loud and the
            // page marks it as words that are not ours. In the screen slot it left the sentence with a hole where a name
            // should be: "the window  is on screen".
            Why: new WhyShape("window-right", Control: context.Step.WindowTitle ?? ""))
            : null;
}

/// <summary>
/// This exact situation was worked out before, so the answer is remembered rather than asked for again.
/// </summary>
public sealed class ShapeRule : IPolicyRule
{
    public string Name => "shape";

    public Decision? Consider(PolicyContext context)
    {
        var key = context.ShapeKey;
        var learned = (context.Skill.Learned ?? new List<LearnedTarget>())
            .LastOrDefault(l => l.StepIndex == context.Step.Index && l.ShapeKey == key);
        if (learned is null) return null;

        var element = context.Candidates.FirstOrDefault(c => Same(c.Target, learned.Target));
        if (element is null) return null;

        return new Decision(Name, PolicyOutcome.Act, Math.Min(learned.Confidence, 0.9),
            $"this screen has been worked out before: {learned.Why} (learned {learned.At:yyyy-MM-dd} from {learned.Consultant})",
            element,
            Why: new WhyShape("learned-before", WhyWords.ControlOf(learned.Target), learned.Target?.ControlType ?? "",
                LearnedWhy: learned.Why, LearnedOn: learned.At.ToString("yyyy-MM-dd"), Consultant: learned.Consultant));
    }

    private static bool Same(ElementTarget a, ElementTarget b) =>
        (a.AutomationId, b.AutomationId) is ({ Length: > 0 } x, { Length: > 0 } y) && x == y ||
        string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(a.ControlType, b.ControlType, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Nothing on this screen is known, so the policy asks a model - one question, with the controls that are actually
/// there, and the answer is a proposal the policy judges rather than an action it takes.
/// </summary>
public sealed class ModelRule : IPolicyRule
{
    public string Name => "model";

    public Decision? Consider(PolicyContext context)
    {
        var question = new PolicyQuestion
        {
            Skill = context.Skill,
            Step = context.Step,
            Wanted = context.Wanted,
            Candidates = context.Candidates,
            WindowTitle = context.WindowTitles.FirstOrDefault(),
            Screen = context.Screen,
            WhyItFailed = context.Match?.Detail,
        };

        // The reason carries what the matcher actually saw, because "nothing matched" is not a diagnosis.
        var why = context.Match?.Status == MatchStatus.Ambiguous
            ? $"ambiguous: more than one control on this screen could be {context.Wanted.Describe()} ({context.Match.Detail})"
            : $"could not find {context.Wanted.Describe()}: {context.Match?.Detail}";

        return context.HasConsultant
            ? new Decision(Name, PolicyOutcome.Ask, 0, why + ", so it is worth asking", null, question)
            : new Decision(Name, PolicyOutcome.Stop, 0, why + ". No model is configured to ask, so the run stops here", null, question);
    }
}

/// <summary>What the policy asks when it does not know.</summary>
public sealed class PolicyQuestion
{
    public Skill Skill { get; init; } = new();
    public Step Step { get; init; } = new();
    public ElementTarget Wanted { get; init; } = new();
    public IReadOnlyList<FoundElement> Candidates { get; init; } = Array.Empty<FoundElement>();
    public string? WindowTitle { get; init; }
    public ScreenInfo Screen { get; init; } = ScreenInfo.Unknown;
    public string? WhyItFailed { get; init; }
    public byte[]? ScreenshotPng { get; init; }
}

/// <summary>What came back, and who said it. Always a proposal: the policy decides whether to use it.</summary>
public sealed record PolicyAnswer(ElementTarget? Target, double Confidence, string Why, string Consultant);

/// <summary>A model, or anything else that can answer the policy's question. It never acts.</summary>
public interface IPolicyConsultant
{
    string Name { get; }
    PolicyAnswer Ask(PolicyQuestion question);
}

/// <summary>An answer from a consultant, judged by the same rules that judge a healer, then remembered if it holds.</summary>
public static class ConsultantPolicy
{
    public const double MaximumTrust = 0.75;

    public static (bool Accept, double Confidence, string Reason) Judge(PolicyQuestion question, PolicyAnswer? answer)
    {
        if (answer?.Target is null)
            return (false, 0, "the consultant named no control");

        if (answer.Confidence < HealPolicy.MinimumConfidence)
            return (false, answer.Confidence, $"the consultant was only {answer.Confidence:0.00} sure, below the {HealPolicy.MinimumConfidence:0.00} line");

        var proposed = new HealProposal { Target = answer.Target, Confidence = answer.Confidence, Rationale = answer.Why, Model = answer.Consultant };
        var (decision, reason) = HealPolicy.Judge(question.Step, question.Wanted, proposed);
        if (decision != HealDecision.Act)
            return (false, answer.Confidence, reason);

        var named = question.Candidates.Any(c => string.Equals(c.Target.Name, answer.Target.Name, StringComparison.OrdinalIgnoreCase) &&
                                                 string.Equals(c.Target.ControlType, answer.Target.ControlType, StringComparison.OrdinalIgnoreCase));
        if (!named)
            return (false, answer.Confidence, "the consultant named a control that was not on the list it was given");

        return (true, Math.Min(answer.Confidence, MaximumTrust), answer.Why);
    }
}
