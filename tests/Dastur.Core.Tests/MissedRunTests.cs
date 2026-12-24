using Dastur.Core.Input;
using Dastur.Core.Schedules;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A scheduled run Windows never started is the one failure with no record of its own: nothing failed, nothing was
/// refused, nothing ran. The only witness is Windows' own record of the task, so the judgement is made of the facts it
/// gives - when it last ran the task, and when the task began - against the schedule the library holds.
///
/// Each test names the fact it is about, because the two ways to get this wrong are opposite and both silent: a missed
/// run nobody hears about, and a run that is happening right now being called a run that never happened.
/// </summary>
public class MissedRunTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 18, 0, 0);

    [Fact]
    public void A_daily_run_that_passed_while_the_machine_was_off_is_the_run_to_report()
    {
        var spec = ScheduleSpec.Parse("daily 09:00");
        var due = MissedRun.Missed(spec, Now.AddDays(-1).Date.AddHours(9), Now.AddDays(-30), Now);
        Assert.Equal(Now.Date.AddHours(9), due);
    }

    [Fact]
    public void A_daily_run_windows_did_start_is_not_reported()
    {
        var spec = ScheduleSpec.Parse("daily 09:00");
        var due = MissedRun.Missed(spec, Now.Date.AddHours(9).AddMinutes(1), Now.AddDays(-30), Now);
        Assert.Null(due);
    }

    [Fact]
    public void The_same_minute_a_task_fires_is_too_soon_to_judge()
    {
        // The scheduler fires at the minute and writes its record when the run ends. Judging at 09:05 would read a task
        // that had recorded nothing yet and call a run that is happening a run that never happened.
        var spec = ScheduleSpec.Parse("daily 09:00");
        var at0905 = Now.Date.AddHours(9).AddMinutes(5);
        Assert.Null(MissedRun.Missed(spec, null, Now.AddDays(-30), at0905));
        Assert.Equal(Now.Date.AddHours(9), MissedRun.Missed(spec, null, Now.AddDays(-30), at0905.AddMinutes(6)));
    }

    [Fact]
    public void A_timetable_that_began_that_day_is_not_a_run_that_did_not_happen()
    {
        // A person sets "every day at 09:00" at half past nine. Today's 09:00 was never going to run, so telling them it
        // did not run accuses the program of missing something they had not asked for yet.
        var spec = ScheduleSpec.Parse("daily 09:00");
        var due = MissedRun.Missed(spec, null, Now.Date, Now);
        Assert.Null(due);
    }

    [Fact]
    public void A_timetable_from_before_today_is_judged_on_todays_time()
    {
        var spec = ScheduleSpec.Parse("daily 09:00");
        var due = MissedRun.Missed(spec, null, Now.Date.AddDays(-1), Now);
        Assert.Equal(Now.Date.AddHours(9), due);
    }

    [Fact]
    public void Before_its_time_today_a_daily_schedule_is_judged_on_yesterdays_run()
    {
        var spec = ScheduleSpec.Parse("daily 09:00");
        var morning = Now.Date.AddHours(8);
        var due = MissedRun.Missed(spec, null, Now.Date.AddDays(-3), morning);
        Assert.Equal(Now.Date.AddDays(-1).AddHours(9), due);
    }

    [Fact]
    public void A_weekly_schedule_is_judged_on_the_day_it_names_not_on_the_last_weekday()
    {
        // 24 December 2026 is a Thursday. A Monday-and-Thursday timetable was due this morning, and Wednesday's silence
        // says nothing about it.
        var spec = ScheduleSpec.Parse("weekly mon,thu 09:00");
        Assert.Equal(Now.Date.AddHours(9), MissedRun.Missed(spec, null, Now.AddDays(-60), Now));

        var wednesday = Now.Date.AddDays(-1).AddHours(18);
        Assert.Equal(Now.Date.AddDays(-3).AddHours(9), MissedRun.Missed(spec, null, Now.AddDays(-60), wednesday));
    }

    [Fact]
    public void An_interval_schedule_is_not_judged_because_the_next_one_is_minutes_away()
    {
        var spec = ScheduleSpec.Parse("every 30");
        Assert.Null(MissedRun.MostRecentDue(spec, Now));
        Assert.Null(MissedRun.Missed(spec, null, Now.AddDays(-30), Now));
    }

    [Fact]
    public void The_sentence_names_the_skill_the_time_and_the_day()
    {
        var sentence = MissedRun.Sentence("notepad note", Now.Date.AddHours(9), Now);
        Assert.Contains("notepad note", sentence);
        Assert.Contains("09:00 today", sentence);
        Assert.Contains("never started it", sentence);

        var yesterday = MissedRun.Sentence("notepad note", Now.Date.AddDays(-1).AddHours(9), Now);
        Assert.Contains("09:00 yesterday", yesterday);

        // A weekly timetable whose run was three days ago names the day rather than saying "yesterday" about it.
        var monday = MissedRun.Sentence("notepad note", Now.Date.AddDays(-3).AddHours(9), Now);
        Assert.Contains("09:00 on Monday", monday);
    }

    [Fact]
    public void The_arabic_sentence_is_the_approved_wording_and_names_the_day()
    {
        // Bilal approved this sentence on 24 December. اليوم and أمس for the two days it can name; anything older is a
        // date, because a weekly timetable can be judged on a day whose Arabic name nobody has approved.
        var today = MissedRun.Sentence("notepad note", Now.Date.AddHours(9), Now, arabic: true);
        Assert.Contains("لم تُشغَّل", today);
        Assert.Contains("notepad note", today);
        Assert.Contains("09:00 اليوم", today);
        Assert.Contains("ويندوز", today);

        var yesterday = MissedRun.Sentence("notepad note", Now.Date.AddDays(-1).AddHours(9), Now, arabic: true);
        Assert.Contains("09:00 أمس", yesterday);

        var older = MissedRun.Sentence("notepad note", Now.Date.AddDays(-3).AddHours(9), Now, arabic: true);
        Assert.Contains("21/12/2026", older);
        Assert.DoesNotContain("أمس", older);

        // The English is unchanged by any of it.
        Assert.Contains("did not run at 09:00 today", MissedRun.Sentence("notepad note", Now.Date.AddHours(9), Now));
    }

    [Fact]
    public void A_due_time_already_judged_is_not_recorded_twice()
    {
        var path = Path.Combine(Path.GetTempPath(), "dastur-missed-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var due = Now.Date.AddHours(9);
            var store = MissedRunStore.Load(path);
            Assert.Null(store.Accounted("notepad-note"));

            store.Record("notepad-note", due);
            Assert.Equal(due, MissedRunStore.Load(path).Accounted("notepad-note"));

            // Recording an older due time does not move the record backwards: a schedule edited to an earlier time must
            // not make a run that was already judged news again.
            MissedRunStore.Load(path).Record("notepad-note", due.AddDays(-1));
            Assert.Equal(due, MissedRunStore.Load(path).Accounted("notepad-note"));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
