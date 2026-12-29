using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>
/// One check the compiler could add to a skill, with what it would have said about the run that just finished.
/// </summary>
public sealed record CheckOffer(Assertion Assertion, bool WouldFail);

/// <summary>
/// The checks a skill could be given, worked out at the end of a run and answered against the screen as it is now.
///
/// The offer a person is shown is not a question about the future: the run has just finished, the screen still holds what
/// it left, so a candidate check can be asked of the live app before anybody is asked anything. A check that would have
/// failed is the strongest thing to offer, because the reason is in front of the person; a check that would have passed
/// is the weakest, because nothing is wrong; and a check that cannot be answered at all is not ready to be offered -
/// which is the same rule as a check that cannot fail.
/// </summary>
public static class CheckOffers
{
    /// <summary>The assertions a skill's silent steps suggest, before any of them is answered against a screen.</summary>
    public static List<Assertion> Candidates(Skill skill, IReadOnlyDictionary<string, string>? values = null)
    {
        values ??= new Dictionary<string, string>();
        var candidates = new List<Assertion>();
        foreach (var step in skill.Steps)
        {
            switch (step.Kind)
            {
                case StepKind.SetText when step.Target is not null && !string.IsNullOrEmpty(step.Text):
                {
                    var (text, missing) = ParamBinder.Bind(step.Text, values);
                    if (missing.Count == 0 && !string.IsNullOrWhiteSpace(text))
                        candidates.Add(new Assertion { Kind = AssertionKind.TextPresent, Value = text!, Target = step.Target });
                    break;
                }
                case StepKind.Invoke or StepKind.Focus or StepKind.Click when step.Target is not null:
                    candidates.Add(new Assertion { Kind = AssertionKind.ElementGone, Value = step.Target.Name ?? "", Target = step.Target });
                    break;
                case StepKind.Launch when !string.IsNullOrWhiteSpace(step.Text):
                    candidates.Add(new Assertion { Kind = AssertionKind.ProcessRunning, Value = LaunchTrouble.Program(step.Text!) });
                    break;
            }
        }
        return candidates;
    }

    public static List<CheckOffer> For(
        Skill skill,
        IReadOnlyDictionary<string, string> values,
        IElementResolver resolver,
        IDesktop desktop)
    {
        var candidates = new List<Assertion>();
        foreach (var step in skill.Steps)
        {
            switch (step.Kind)
            {
                case StepKind.SetText when step.Target is not null && !string.IsNullOrEmpty(step.Text):
                {
                    var (text, missing) = ParamBinder.Bind(step.Text, values);
                    if (missing.Count == 0 && !string.IsNullOrWhiteSpace(text))
                    {
                        candidates.Add(new Assertion { Kind = AssertionKind.TextPresent, Value = text!, Target = step.Target });
                    }
                    break;
                }
                case StepKind.Invoke or StepKind.Focus or StepKind.Click when step.Target is not null:
                    candidates.Add(new Assertion { Kind = AssertionKind.ElementGone, Value = step.Target.Name ?? "", Target = step.Target });
                    break;
                case StepKind.Launch when !string.IsNullOrWhiteSpace(step.Text):
                    candidates.Add(new Assertion { Kind = AssertionKind.ProcessRunning, Value = LaunchTrouble.Program(step.Text!) });
                    break;
            }
        }

        var offers = new List<CheckOffer>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            if (!seen.Add(candidate.Describe())) continue;
            // A check the skill already holds is not an offer: it is what the skill already says. And one the person has
            // already declined is not offered again on a timer - it comes back only when a run shows it would have failed,
            // which is the caller's decision, made from the WouldFail below.
            if (skill.Assertions.Any(a => a.Describe() == candidate.Describe())) continue;

            var probe = new Skill { Id = skill.Id, Name = skill.Name, Assertions = { candidate } };
            var outcome = AssertionEvaluator.Evaluate(probe, values, resolver, desktop).FirstOrDefault();
            // No outcome means the check could not be answered against this screen, and a check that cannot be answered
            // is not offered - the same rule as a check that cannot fail.
            if (outcome is null) continue;
            offers.Add(new CheckOffer(candidate, WouldFail: !outcome.Ok));
        }

        // The ones that would have failed come first: a person with the reason in front of them is the one worth asking.
        // A declined check is filtered out here unless it would have failed on this run, which is the one thing that
        // brings an offer back.
        var declined = skill.DeclinedChecks.Select(d => d.Describes).ToHashSet(StringComparer.Ordinal);
        return offers
            .Where(o => o.WouldFail || !declined.Contains(o.Assertion.Describe()))
            .OrderByDescending(o => o.WouldFail)
            .ToList();
    }
}
