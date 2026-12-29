namespace Dastur.Core.Notify;

/// <summary>
/// What the tray says, in the language the window is in.
///
/// These sentences are drawn by Windows, not by the page, so there is no table to ask: the window has already been
/// minimised or is not the thing the person is looking at when one of them appears. The missed-run sentence has been
/// bilingual here since its Arabic was approved, and these follow it rather than inventing a second way.
///
/// A notification in English on an Arabic machine is worse than an English panel, because the panel at least has Arabic
/// around it saying whose program this is. So the title and the sentence both come from here, and the words that belong
/// to the target application - a window title, a control's name - are never translated: they stay as they came, which
/// is why the Arabic failure sentence names the skill and points at the window instead of repeating the engine's English.
/// </summary>
public static class TrayText
{
    public static string StillRunningTitle(bool arabic) => arabic ? "دستور ما زال يعمل" : "Dastur is still running";

    public static string StillRunningBody(bool arabic) => arabic
        ? "مفاتيحك ما زالت تعمل. اضغط بزر الفأرة الأيمن على هذه الأيقونة لتفتح دستور من جديد أو لتخرجه."
        : "Your keys still work. Right-click this icon to open Dastur again or to quit.";

    /// <summary>
    /// A timetable Windows would not take back. The headline names the skill when there is one, because "a timetable"
    /// on its own is the one place a person has no context to fill in: the toast appears over whatever they were doing,
    /// it is gone in seconds, and the only way to act on it is to know which skill it was about.
    /// </summary>
    public static string TimetableTitle(bool arabic, IReadOnlyList<string> skills)
    {
        var names = skills.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
        if (names.Count == 0)
            return arabic ? "تعذّرت إعادة موعد إلى ويندوز" : "A timetable could not be put back";
        if (names.Count == 1)
            return arabic
                ? $"تعذّرت إعادة موعد «{names[0]}» إلى ويندوز"
                : $"The timetable for «{names[0]}» could not be put back";
        return arabic
            ? $"تعذّرت إعادة {names.Count} مواعيد إلى ويندوز"
            : $"{names.Count} timetables could not be put back";
    }

    public static string RunFailedTitle(bool arabic) => arabic ? "لم تنجح مهارة" : "A skill did not work";

    /// <summary>
    /// What goes under the timetable headline. In English it is the engine's own detail, which is what the person reads
    /// and what a bug report should quote. In Arabic it is not: the detail is a sentence the engine built in English -
    /// '"whenever it feels like it" is not a schedule this can read' - and putting it inside an Arabic notification is
    /// the fault this class exists to end. The Arabic body says what the person can do instead, and the window has the
    /// rest.
    /// </summary>
    public static string TimetableBody(bool arabic, int count, string englishDetail) => arabic
        ? (count > 1 ? "افتح دستور لترى أي موعد لم يُعَد ولماذا." : "افتح دستور لترى السبب.")
        : englishDetail;

    /// <summary>
    /// A run that failed while nobody was looking. The English sentence carries the engine's reason; the Arabic one does
    /// not, because the reason is a sentence the engine built in English and putting it inside an Arabic line is the
    /// fault this exists to end. It names the skill, says when it ran, and points at the window where the reason is.
    /// </summary>
    public static string RunFailed(string skillName, string trigger, bool arabic)
    {
        var name = string.IsNullOrWhiteSpace(skillName) ? (arabic ? "مهارة" : "a skill") : skillName.Trim();
        if (!arabic)
        {
            var how = trigger switch
            {
                "hotkey" => "when you pressed its key",
                "schedule" => "on its schedule",
                _ => "when it was run",
            };
            return $"{name} did not work {how}";
        }

        var when = trigger switch
        {
            "hotkey" => "عندما ضغطت مفتاحها",
            "schedule" => "عند موعدها",
            _ => "عند تشغيلها",
        };
        return $"لم تنجح «{name}» {when}. افتح دستور لترى أين توقّفت.";
    }
}
