using Dastur.Core.Model;

namespace Dastur.Core.Replay;

/// <summary>
/// The two answers a person can give to the one check a recording offers. Named once, here, so that the words on the wire
/// live in one place and everything after the boundary can be total: an answer is one of these or it is nothing.
///
/// This exists because the same fault happened three times on this branch in three different places - an answer the app
/// could not act on resolved into a decline, then into nothing at all, then into nothing at all again somewhere new. A
/// rule that has to be remembered is not a rule. A parsed answer with two members and a switch that names both is: adding
/// a third answer without saying what it does does not compile.
/// </summary>
public enum CheckAnswer
{
    /// <summary>Add the check to the skill.</summary>
    Add,

    /// <summary>Leave the skill as it is, and remember that this check was declined.</summary>
    NotNow,
}

public static class CheckAnswers
{
    /// <summary>
    /// The one place a word off the wire becomes an answer. Null means the app does not know this word, and every caller
    /// has to say so out loud: an unknown answer is not a decline, and it is not silence either.
    /// </summary>
    public static CheckAnswer? Parse(string? answer) => answer?.Trim().ToLowerInvariant() switch
    {
        "add" => CheckAnswer.Add,
        "not-now" => CheckAnswer.NotNow,
        _ => null,
    };
}

/// <summary>What the app did with an answer, so the window can say it without deciding anything.</summary>
public sealed record CheckAnswerResult(bool Added, string Said)
{
    public static CheckAnswerResult Declined() => new(false, "");
}

/// <summary>
/// The one place an answer changes a skill. It is a switch expression over every answer with no catch-all: a third answer
/// added to the enum has no arm, throws, and the test that walks the enum fails - which is the version of this rule that
/// does not depend on the next person remembering it.
/// </summary>
public static class CheckAnswerApplier
{
    public static CheckAnswerResult Apply(Skill skill, CheckAnswer answer, string describes)
    {
        switch (answer)
        {
            case CheckAnswer.Add:
            {
                var candidate = CheckOffers.Candidates(skill).FirstOrDefault(a => a.Describe() == describes);
                if (candidate is not null)
                {
                    skill.Assertions.Add(candidate);
                }
                return new CheckAnswerResult(true, candidate?.Describe() ?? "");
            }
            case CheckAnswer.NotNow:
                skill.DeclinedChecks.RemoveAll(d => d.Describes == describes);
                skill.DeclinedChecks.Add(new DeclinedCheck { Describes = describes, DeclinedAt = DateTimeOffset.Now });
                return CheckAnswerResult.Declined();
            default:
                // Reached only when an answer was added to the enum without saying what it does. It throws rather than
                // doing something reasonable, because "reasonable" is what turned three answers into three silences.
                throw new ArgumentOutOfRangeException(nameof(answer), answer,
                    "this answer has no arm: add one here and a case to CheckAnswerTests, so it cannot become silence");
        }
    }
}
