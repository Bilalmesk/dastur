using System.Globalization;
using Dastur.Core.Input;

namespace Dastur.Core.Schedules;

/// <summary>
/// A scheduled run that Windows never started.
///
/// This is the one failure the app cannot learn about from its own records: a run that failed left a record and a
/// reason, and a run that was refused left a line saying so, but a run Windows never started because the machine was
/// off or asleep left nothing at all. The only witness is Windows' own record of the task - the last time it ran it
/// against the time the schedule was due - and it is read here rather than trusted, because the whole fault is that
/// nobody notices.
///
/// An interval schedule is deliberately not judged: a run every hour that was missed is followed by another one
/// within the hour, so there is nothing a person would do differently for being told. A daily or weekly one is a whole
/// day or week away, which is why those two are the shapes worth a sentence.
/// </summary>
public static class MissedRun
{
    /// <summary>
    /// How long after a due time before it is judged. The scheduler fires at the minute and writes its record when the
    /// run ends, so a look taken in the same minute would read a task that had not recorded anything yet and call a run
    /// that is happening a run that never happened.
    /// </summary>
    public static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The most recent time this schedule was due at or before <paramref name="now"/>, or null for a shape that is not
    /// judged (an interval).
    /// </summary>
    public static DateTime? MostRecentDue(ScheduleSpec spec, DateTime now)
    {
        if (spec is null) return null;
        if (!TimeOfDay(spec.At, out var at)) return null;

        switch (spec.Kind)
        {
            case "daily":
                return AtOrBefore(now.Date.Add(at), now);
            case "weekly":
            {
                if (spec.Days is null || spec.Days.Count == 0) return null;
                var days = spec.Days.Select(WeekdayOf).Where(d => d is not null).Select(d => d!.Value).ToHashSet();
                if (days.Count == 0) return null;
                for (var back = 0; back < 7; back++)
                {
                    var day = now.Date.AddDays(-back);
                    if (!days.Contains(day.DayOfWeek)) continue;
                    var due = day.Add(at);
                    if (due <= now) return due;
                }
                return null;
            }
            default:
                return null;
        }
    }

    /// <summary>
    /// The due time that was missed, or null. <paramref name="windowsLastRun"/> is null for a task Windows has never
    /// run; <paramref name="taskStartDate"/> is the day the timetable itself began, from Windows' own record, because
    /// a time earlier today than the timetable is not a run that did not happen - it is the next occurrence.
    /// </summary>
    public static DateTime? Missed(ScheduleSpec spec, DateTime? windowsLastRun, DateTime? taskStartDate, DateTime now)
    {
        var due = MostRecentDue(spec, now);
        if (due is not { } when) return null;

        // A timetable that began on the same day as the due time cannot tell us whether it existed at that time, and
        // guessing wrong here accuses the program of missing a run the person had only just scheduled.
        if (taskStartDate is { } start && when.Date <= start.Date) return null;

        if (now - when < Grace) return null;

        if (windowsLastRun is { } ran && ran >= when) return null;

        return when;
    }

    /// <summary>
    /// What a person is told, in one sentence: which skill, which time, and the only thing it can be. The Arabic is
    /// Bilal's own wording, approved on 24 December: اليوم and أمس for the two days it can name, and the date for
    /// anything older - a weekly timetable can be judged on a day whose name in Arabic nobody has approved yet, and a
    /// date is digits in both languages rather than a word invented here.
    /// </summary>
    public static string Sentence(string skillName, DateTime due, DateTime now, bool arabic = false)
    {
        if (arabic)
        {
            var whenWords = due.Date == now.Date
                ? "اليوم"
                : due.Date == now.Date.AddDays(-1)
                    ? "أمس"
                    : "(" + due.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + ")";
            var who = string.IsNullOrWhiteSpace(skillName) ? "مهارة" : skillName.Trim();
            return $"لم تُشغَّل «{who}» في {due.ToString("HH:mm", CultureInfo.InvariantCulture)} {whenWords}: لم يبدأها ويندوز. "
                 + "يحدث ذلك حين يكون الجهاز مغلقاً أو نائماً، أو حين لا يكون أحدٌ مسجّلاً للدخول.";
        }

        var day = due.Date == now.Date
            ? "today"
            : due.Date == now.Date.AddDays(-1)
                ? "yesterday"
                : "on " + due.ToString("dddd", CultureInfo.InvariantCulture);
        var name = string.IsNullOrWhiteSpace(skillName) ? "a skill" : skillName.Trim();
        return $"{name} did not run at {due.ToString("HH:mm", CultureInfo.InvariantCulture)} {day}: Windows never started it. "
             + "That happens when the machine was off or asleep, or when nobody was signed in.";
    }

    private static bool TimeOfDay(string? at, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(at)) return false;
        var pieces = at.Trim().Split(':');
        if (pieces.Length != 2) return false;
        if (!int.TryParse(pieces[0], out var h) || !int.TryParse(pieces[1], out var m)) return false;
        if (h is < 0 or > 23 || m is < 0 or > 59) return false;
        time = new TimeSpan(h, m, 0);
        return true;
    }

    private static DateTime AtOrBefore(DateTime candidate, DateTime now) =>
        candidate <= now ? candidate : candidate.AddDays(-1);

    private static DayOfWeek? WeekdayOf(string day) => day?.Trim().ToLowerInvariant() switch
    {
        "mon" or "monday" => DayOfWeek.Monday,
        "tue" or "tues" or "tuesday" => DayOfWeek.Tuesday,
        "wed" or "wednesday" => DayOfWeek.Wednesday,
        "thu" or "thur" or "thurs" or "thursday" => DayOfWeek.Thursday,
        "fri" or "friday" => DayOfWeek.Friday,
        "sat" or "saturday" => DayOfWeek.Saturday,
        "sun" or "sunday" => DayOfWeek.Sunday,
        _ => null,
    };
}
