using System;
using System.Collections.Generic;
using System.Linq;

namespace Dastur.Core.Ask;

/// <summary>
/// One field that was asked for, and what the window actually holds in it.
/// </summary>
/// <param name="Name">The field as the window names it - "Title", "Body" - not its automation id.</param>
/// <param name="Expected">The words this field was asked to hold.</param>
/// <param name="Actual">What was read back out of the field. Empty when the field was not on the screen.</param>
/// <param name="Verdict">One of the constants below.</param>
public sealed record FieldReadback(string Name, string Expected, string Actual, string Verdict)
{
    /// <summary>The field holds the words it was asked for, and none of the other field's words.</summary>
    public const string Right = "right";

    /// <summary>The words are in this field, but the other field's words are here too.</summary>
    public const string BothHere = "both-in-one-field";

    /// <summary>The other field's words are here and this field's own words are elsewhere.</summary>
    public const string Swapped = "swapped";

    /// <summary>The field was on the screen but holds something else.</summary>
    public const string Wrong = "wrong-words";

    /// <summary>The field was not on the screen at all, so nothing can be said about its words.</summary>
    public const string Missing = "no-such-field";
}

/// <summary>
/// What two fields got, read back from the window rather than from the steps the run says it took.
///
/// The one-field case is settled by asking whether the words are there. Two fields are not: a run can type both sets of
/// words into the first field, or put each in the other's field, and a check that only asks "are the words in the
/// window" passes in both cases. On a screen with two fields the question is which field got which words, so the answer
/// has to name both - including when it is wrong, which is the case the check exists for.
/// </summary>
public static class FieldReadbackCheck
{
    /// <summary>
    /// Compare what each field was asked for against what it holds.
    /// </summary>
    /// <param name="asked">The fields, in the order a person would read them, with the words each was asked for.</param>
    /// <param name="actual">
    /// What was read back per field, keyed by the field's name. A name that is absent was not on the screen, which is a
    /// different answer from a field that was there and empty, so the two are not collapsed into "".
    /// </param>
    public static IReadOnlyList<FieldReadback> Compare(
        IReadOnlyList<(string Name, string Expected)> asked,
        IReadOnlyDictionary<string, string> actual)
    {
        var readings = new List<FieldReadback>();
        foreach (var (name, expected) in asked)
        {
            if (!actual.TryGetValue(name, out var got))
            {
                readings.Add(new FieldReadback(name, expected, "", FieldReadback.Missing));
                continue;
            }
            var verdict = VerdictFor(name, asked, actual);
            readings.Add(new FieldReadback(name, expected, got, verdict));
        }
        return readings;
    }

    /// <summary>True when every field holds its own words and nothing of the other field's.</summary>
    public static bool AllRight(IReadOnlyList<FieldReadback> readings) =>
        readings.Count > 0 && readings.All(r => r.Verdict == FieldReadback.Right);

    private static string VerdictFor(
        string name,
        IReadOnlyList<(string Name, string Expected)> asked,
        IReadOnlyDictionary<string, string> actual)
    {
        var mine = asked.First(a => a.Name == name).Expected;
        var others = asked.Where(a => a.Name != name).ToList();
        var holds = actual[name];

        var holdsMine = Holds(holds, mine);
        var holdsTheirs = others.Any(o => Holds(holds, o.Expected));

        if (holdsMine && !holdsTheirs) return FieldReadback.Right;
        if (holdsMine && holdsTheirs) return FieldReadback.BothHere;

        // The other field's words are here and mine are somewhere else: either the two were swapped, or mine landed
        // nowhere. Swapped is a claim about the other field too, so it is only said when that field really holds mine.
        foreach (var other in others)
        {
            if (Holds(holds, other.Expected) && actual.TryGetValue(other.Name, out var there) && Holds(there, mine))
            {
                return FieldReadback.Swapped;
            }
        }

        return FieldReadback.Wrong;
    }

    private static bool Holds(string text, string words) =>
        !string.IsNullOrWhiteSpace(words) && text.Contains(words, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The line a person reads: each field, what it was asked for, and what it holds. Said on every run, not only a
    /// failed one - a line that appears only when something is wrong cannot show that the right case was ever checked.
    /// </summary>
    public static string Said(IReadOnlyList<FieldReadback> readings) =>
        string.Join(" | ", readings.Select(r =>
            r.Verdict == FieldReadback.Missing
                ? r.Name + " was not on the screen"
                : r.Name + " asked for \"" + r.Expected + "\", holds \"" + r.Actual + "\" (" + r.Verdict + ")"));

    /// <summary>
    /// What is wrong, in the terms the check is about: which field got which words. Empty when nothing is wrong.
    ///
    /// This sentence is the whole point of reading two fields back. "the words are not in the window" is true of a
    /// swap and of both sets of words landing in one field, and it tells the next reader nothing about which fault
    /// they are looking at.
    /// </summary>
    public static string Fault(IReadOnlyList<FieldReadback> readings)
    {
        var missing = readings.Where(r => r.Verdict == FieldReadback.Missing).ToList();
        if (missing.Count > 0)
        {
            return "the window has no field called " + string.Join(", ", missing.Select(m => "\"" + m.Name + "\"")) +
                   ", so the words asked for it were never read back: " + Said(readings);
        }
        if (AllRight(readings)) return "";

        var swapped = readings.Where(r => r.Verdict == FieldReadback.Swapped).ToList();
        if (swapped.Count == readings.Count)
        {
            return "the two sets of words are in each other's field: " +
                   string.Join(", ", readings.Select(r => r.Name + " holds \"" + r.Actual + "\"")) +
                   " - asked for " + string.Join(", ", readings.Select(r => r.Name + " = \"" + r.Expected + "\""));
        }

        var bothHere = readings.Where(r => r.Verdict == FieldReadback.BothHere).ToList();
        if (bothHere.Count > 0)
        {
            var empty = readings.Where(r => !Holds(r.Actual, r.Expected) && r.Actual.Trim().Length == 0).ToList();
            return "both sets of words went into " + string.Join(", ", bothHere.Select(b => b.Name)) +
                   (empty.Count > 0 ? " and " + string.Join(", ", empty.Select(e => e.Name)) + " was left empty" : "") +
                   ": " + string.Join(", ", readings.Select(r => r.Name + " holds \"" + r.Actual + "\"")) +
                   " - asked for " + string.Join(", ", readings.Select(r => r.Name + " = \"" + r.Expected + "\""));
        }

        return "the fields do not hold what was asked for: " + Said(readings);
    }
}
