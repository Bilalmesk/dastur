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
/// it left, so a candidate check can be asked of the live app before anybody is asked anything.
///
/// The offer fires only where the compiler left a gap. SkillCompiler.DeriveAssertions already derives the window the run
/// ended in and the text of the last thing typed into it, so a single field in a single window has nothing left to offer
/// and this class correctly stays silent. What leaves a gap, and so what the offer is for: a recording that types into
/// more than one control, or that types and then works in another window, or that launches a program the compiler only
/// covers with a window.
///
/// Why the compiler does not simply cover those steps itself, and so why this is not a patch over a weak compiler: its own
/// rule is that a check has to be answerable at the end of the run, so it derives the text of the last typed step only,
/// while that step's control is still the one on screen. A field typed into earlier may legitimately be gone by then - a
/// dialog that closed, a panel that hid - and a check derived for it would fail on a later run through no fault of the
/// skill. That is over-assertion, and it is the kind that teaches a person to ignore a red card. So the compiler stays
/// conservative and this class asks instead: the one place a person can vouch for a fact the run established and the
/// machine must not assert on its own.
///
/// The honest boundary of all this: a taught skill that ends in a press stays unverified even after a check is accepted,
/// because the check is about the field and the press is still silent. The offer's job is to narrow what the app cannot
/// vouch for, never to make it claim more than it knows - and a card that said verified there would be claiming a press
/// nothing watched.
///
/// A candidate is only what the run's own steps make true. A press used to suggest that its control would be gone
/// afterwards, which is true of almost nothing: pressing Save leaves Save on the screen, so a person who had just taught a
/// skill that worked was told "right now that is not true" about his own recording. An offer that invents a fault is worse
/// than no offer, because the fault is the reason the offer is worth answering. A check that would have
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
