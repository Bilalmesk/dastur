using Dastur.Core.Input;
using Dastur.Core.Library;

namespace Dastur.Windows;

/// <summary>What one pass over the library's timetables found and did.</summary>
public sealed class TimetableCheck
{
    /// <summary>How many timetables the library names, which is what the pass looked at.</summary>
    public int Examined { get; init; }

    /// <summary>The ones Windows did not have, put back, each with the time it was given.</summary>
    public IReadOnlyList<string> PutBack { get; init; } = Array.Empty<string>();

    /// <summary>The ones that could not be put back, and what Windows said.</summary>
    public IReadOnlyList<string> Problems { get; init; } = Array.Empty<string>();
}

/// <summary>
/// The library says a skill runs on a timetable; Windows is what actually runs it. They are two records of one fact, and
/// they can come apart: a skill deleted by hand keeps its task, a task removed (by an uninstall sweep, by Windows' own
/// task editor, by a person tidying up) leaves a card that promises a run nothing will make.
///
/// The rule, and it is the one that needs no guessing: <b>the index decides which timetables exist; Windows decides when
/// one runs, once it is there.</b> A timetable the index names and Windows has lost is put back, because the card
/// promises it. A timetable Windows already has is left exactly as it is, because a person who changed its time in
/// Windows' own task editor should not find it changed back the next time Dastur opens - and the window and
/// <c>dastur schedule</c> both write the time when they are told to, which is where a change is meant to come from.
/// </summary>
public static class ScheduledTimetables
{
    public static TimetableCheck Reconcile(SkillLibrary library, string executable, string? libraryRoot = null)
    {
        var scheduler = new WindowsScheduler();
        var root = Path.GetFullPath(libraryRoot ?? library.Root);
        var putBack = new List<string>();
        var problems = new List<string>();
        var examined = 0;

        foreach (var (id, when) in library.ReadIndex().Schedules)
        {
            examined++;
            if (scheduler.Query(id) is not null) continue;
            try
            {
                var spec = ScheduleSpec.FromProse(when);
                if (scheduler.Create(id, spec, executable, root, out var detail))
                    putBack.Add($"{id}: {spec.Describe()}");
                else
                    problems.Add($"{id}: {detail}");
            }
            catch (Exception ex)
            {
                problems.Add($"{id}: {ex.Message}");
            }
        }

        return new TimetableCheck { Examined = examined, PutBack = putBack, Problems = problems };
    }
}
