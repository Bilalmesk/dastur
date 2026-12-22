using Dastur.Core.Model;
using Dastur.Core.Targeting;

namespace Dastur.Core.Healing;

/// <summary>What the engine asks when a step cannot find its control.</summary>
public sealed class HealRequest
{
    public Skill Skill { get; init; } = new();
    public Step Step { get; init; } = new();
    public ElementTarget Wanted { get; init; } = new();
    /// <summary>What the person meant, in words a model can read.</summary>
    public string Intent { get; init; } = "";
    /// <summary>What is actually on screen, so the healer chooses rather than invents.</summary>
    public IReadOnlyList<FoundElement> Candidates { get; init; } = Array.Empty<FoundElement>();
    public string? WindowTitle { get; init; }
    public byte[]? ScreenshotPng { get; init; }
    public string? WhyItFailed { get; init; }
}

public sealed class HealProposal
{
    public ElementTarget? Target { get; init; }
    public double Confidence { get; init; }
    public string Rationale { get; init; } = "";
    public string Model { get; init; } = "";
    public long LatencyMs { get; init; }
    /// <summary>Whether the model was shown a picture of the screen, or answered from the control list alone.</summary>
    public bool SawTheScreen { get; init; } = true;
    /// <summary>Anything about how it answered worth keeping: a refused picture, for one.</summary>
    public string? Note { get; init; }
}

/// <summary>The only thing the engine knows about a model: it turns a failed step into a proposal.</summary>
public interface IHealer
{
    HealProposal? Propose(HealRequest request);
}

public enum HealDecision
{
    /// <summary>The proposal may be applied to this step.</summary>
    Act,
    /// <summary>Too close to something that matters. Show the person and stop.</summary>
    AskThePerson,
    /// <summary>No usable proposal. Try once more or fail.</summary>
    Refuse,
}

/// <summary>
/// The rules that decide whether a proposal may be applied without a person looking at it. They are
/// deliberately stricter than the healer's own confidence: a confident model rewriting a destructive step
/// into a different kind of control is exactly the failure this product exists to prevent.
/// </summary>
public static class HealPolicy
{
    public const double MinimumConfidence = 0.6;

    /// <summary>
    /// Whether the proposal and what the step wanted share a word: "Save everything" and "Save note" do; "Save
    /// everything" and "Show Hidden Icons" do not. Words shorter than three letters are ignored, so "OK" and "Go"
    /// cannot corroborate anything on their own.
    /// </summary>
    public static bool Corroborated(ElementTarget wanted, ElementTarget proposed,
        IReadOnlyList<FoundElement>? candidates = null)
    {
        // The same name is the strongest corroboration there is, whatever its length: a button called "OK" is
        // corroborated by a control called "OK".
        if (!string.IsNullOrWhiteSpace(wanted.Name) && !string.IsNullOrWhiteSpace(proposed.Name) &&
            string.Equals(wanted.Name.Trim(), proposed.Name.Trim(), StringComparison.OrdinalIgnoreCase))
            return true;

        var wantedWords = Words(wanted).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (Words(proposed).Any(wantedWords.Contains)) return true;

        // Position survives translation, and it is the only thing a step recorded in English and a window in Arabic
        // have in common. It is also the most dangerous thing to trust on its own: Save sits next to Delete, and the
        // neighbour of the right control is often the destructive one. So position only corroborates when exactly one
        // control of that kind, in that application, stands inside the radius of where the recorded control stood. Two
        // of them is a coin toss, and a coin toss asks the person.
        return PositionCorroborates(wanted, proposed, candidates);
    }

    private static bool PositionCorroborates(ElementTarget wanted, ElementTarget proposed,
        IReadOnlyList<FoundElement>? candidates)
    {
        if (candidates is null || candidates.Count == 0) return false;
        if (wanted.LastBounds is not { } was || proposed.LastBounds is not { } now) return false;
        if (Distance(was, now) > PositionTolerancePx) return false;

        var kind = proposed.ControlType ?? wanted.ControlType;
        var near = candidates.Where(c =>
                (string.IsNullOrEmpty(kind) || string.Equals(c.Target.ControlType, kind, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrEmpty(proposed.Process) ||
                 string.Equals(c.Target.Process, proposed.Process, StringComparison.OrdinalIgnoreCase)) &&
                c.Target.LastBounds is { } bounds && Distance(was, bounds) <= PositionTolerancePx)
            .ToList();

        return near.Count == 1 && near[0].Target.LastBounds is { } only &&
               Math.Abs(only.X - now.X) <= 1 && Math.Abs(only.Y - now.Y) <= 1;
    }

    private static int Distance(Bounds a, Bounds b) =>
        Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>How far a proposed control may sit from where the step's control was and still corroborate it.</summary>
    public const int PositionTolerancePx = 60;

    private static IEnumerable<string> Words(ElementTarget target)
    {
        foreach (var text in new[] { target.Name, target.AutomationId })
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            foreach (var word in text.Split(new[] { ' ', '-', '_', '.', '#', ':', '/', '\\', ',', '(', ')', '"' },
                         StringSplitOptions.RemoveEmptyEntries))
                if (word.Length >= 3) yield return word;
        }
    }

    public static (HealDecision Decision, string Reason) Judge(Step step, ElementTarget wanted, HealProposal? proposal,
        string? expectedProcess = null, IReadOnlyList<FoundElement>? candidates = null)
    {
        if (proposal?.Target is null)
            return (HealDecision.Refuse, "the healer proposed nothing");

        if (proposal.Confidence < MinimumConfidence)
            return (HealDecision.Refuse, $"confidence {proposal.Confidence:0.00} is below {MinimumConfidence:0.00}");

        if (step.Destructive)
            return (HealDecision.AskThePerson, "the step is marked destructive, so a rewrite needs you");

        var proposed = proposal.Target;

        if (!string.IsNullOrEmpty(wanted.ControlType) && !string.IsNullOrEmpty(proposed.ControlType) &&
            !string.Equals(wanted.ControlType, proposed.ControlType, StringComparison.OrdinalIgnoreCase))
            return (HealDecision.AskThePerson,
                $"a different kind of control: {wanted.ControlType} became {proposed.ControlType}");

        // A control in another application is not the control the step meant. This was found the hard way: a vision
        // model asked for "Save everything" picked Windows' own "Show Hidden Icons" in explorer at 0.90 and the policy
        // let it through, because the step's own target carried no process to compare against. The application the
        // rest of the skill works in is the answer to that.
        var expected = !string.IsNullOrEmpty(wanted.Process) ? wanted.Process : expectedProcess;
        if (!string.IsNullOrEmpty(expected) && !string.IsNullOrEmpty(proposed.Process) &&
            !string.Equals(expected, proposed.Process, StringComparison.OrdinalIgnoreCase))
            return (HealDecision.AskThePerson,
                $"a different application: {expected} became {proposed.Process}");

        if (wanted.IsIdentifiable && !proposed.IsIdentifiable)
            return (HealDecision.AskThePerson, "the proposal has no name, automation id or class to find it by again");

        // The number the model gives itself is not evidence. The one wrong proposal this app has ever had was the most
        // confident of the three: "Show Hidden Icons" at 0.90 for a step that wanted "Save everything". So a proposal
        // has to have something in common with what the step was looking for - a word in its name or its automation id
        // - before it is applied without the person. A button that was renamed past all recognition is a change the
        // person should see anyway.
        if (!Corroborated(wanted, proposed, candidates))
            return (HealDecision.AskThePerson,
                $"nothing about \"{proposed.Name ?? proposed.AutomationId ?? "that control"}\" matches " +
                $"\"{wanted.Name ?? wanted.AutomationId ?? "what the step wanted"}\", so it is your call");

        return (HealDecision.Act, $"confidence {proposal.Confidence:0.00}");
    }
}

/// <summary>One healing event, recorded as data rather than described in a log line.</summary>
public sealed class HealRecord
{
    public int StepIndex { get; set; }
    public string Step { get; set; } = "";
    public string Intent { get; set; } = "";
    /// <summary>What the step was looking for.</summary>
    public string Wanted { get; set; } = "";
    /// <summary>Why the lookup failed in the first place.</summary>
    public string? Why { get; set; }
    /// <summary>What the healer proposed, whether or not it was applied.</summary>
    public string? Proposed { get; set; }
    public double Confidence { get; set; }
    public string Decision { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool Applied { get; set; }
    public int Candidates { get; set; }
    public string Model { get; set; } = "";
    public bool SawTheScreen { get; set; }
    public long LatencyMs { get; set; }
    public string? Rationale { get; set; }
    public DateTimeOffset At { get; set; }
}

public static class Intent
{
    /// <summary>What a step is trying to do, in a sentence, for the healer to read.</summary>
    public static string For(Skill skill, Step step)
    {
        if (!string.IsNullOrWhiteSpace(step.Intent)) return step.Intent!;
        var what = step.Kind switch
        {
            StepKind.Invoke => "press",
            StepKind.SetText => "type into",
            StepKind.Focus => "put the cursor in",
            StepKind.Keys => "use the keyboard on",
            StepKind.Click => "click",
            StepKind.Launch => "start",
            _ => "wait for",
        };
        var target = step.Target?.Describe() ?? step.Text ?? step.Wait?.Value ?? "the next thing";
        return $"{what} {target}, as part of the skill \"{skill.Name}\"";
    }
}
