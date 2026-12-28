using Dastur.Core.Model;

namespace Dastur.Core.Ask;

/// <summary>
/// What the app had to stop and ask about, written down where the person can find it.
///
/// The safe list is the half of the words list that says "the app knows what this press does". It will be wrong for a
/// while, and it will be wrong in the direction of asking too much. A list grown from imagination stays bad; a list grown
/// from what the app actually asked about converges, and this is the record it grows from: one line per question, in the
/// library the person already has, saying which control, what the app could read about it, and which rule asked.
///
/// It is not a log of the person's work: it is a list of the app's own gaps, and a person reading it can see exactly what
/// their app did not know.
/// </summary>
public static class AskLedger
{
    public const string FileName = "asks.log";

    /// <summary>One line, fields in a fixed order, so a person can read it and a script can count it.</summary>
    public static string Line(DateTimeOffset at, string code, string action, ElementTarget? target)
    {
        var name = string.IsNullOrWhiteSpace(target?.Name) ? "(nothing written on it)" : target!.Name!;
        var id = string.IsNullOrWhiteSpace(target?.AutomationId) ? "" : target!.AutomationId!;
        var help = string.IsNullOrWhiteSpace(target?.HelpText) ? "" : target!.HelpText!;
        var type = string.IsNullOrWhiteSpace(target?.ControlType) ? "" : target!.ControlType!;
        return string.Join(" | ",
            at.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"),
            code,
            $"{type} \"{name}\"",
            id.Length == 0 ? "" : "#" + id,
            help.Length == 0 ? "" : "help \"" + help + "\"",
            action);
    }

    /// <summary>Appends one line, and never throws: a record of a gap is not worth stopping a run for.</summary>
    public static void Append(string? libraryRoot, string code, string action, ElementTarget? target)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(libraryRoot)) return;
            Directory.CreateDirectory(libraryRoot!);
            File.AppendAllText(Path.Combine(libraryRoot!, FileName),
                Line(DateTimeOffset.UtcNow, code, action, target) + Environment.NewLine);
        }
        catch
        {
            // A read-only library is not a reason to fail a run that is asking the person a question.
        }
    }
}
