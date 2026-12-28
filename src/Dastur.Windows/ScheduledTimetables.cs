using Dastur.Core.Input;
using Dastur.Core.Library;

namespace Dastur.Windows;

/// <summary>One timetable that could not be put back: which skill it was for, and what Windows said.</summary>
public sealed record TimetableProblem(string SkillId, string Detail);

/// <summary>What one pass over the library's timetables found and did.</summary>
public sealed class TimetableCheck
{
    /// <summary>How many timetables the library names, which is what the pass looked at.</summary>
    public int Examined { get; init; }

    /// <summary>The ones Windows did not have, put back, each with the time it was given.</summary>
    public IReadOnlyList<string> PutBack { get; init; } = Array.Empty<string>();

    /// <summary>
    /// The ones that could not be put back, which skill each was for, and what Windows said. The skill is a field rather
    /// than the first word of a sentence because the notification's headline names it, and a headline that has to cut a
    /// string apart to find the name is a headline that breaks the first time a detail has a colon in it.
    /// </summary>
    public IReadOnlyList<TimetableProblem> Problems { get; init; } = Array.Empty<TimetableProblem>();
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
        var problems = new List<TimetableProblem>();
        var examined = 0;

        foreach (var (id, when) in library.ReadIndex().Schedules)
        {
            examined++;
            if (scheduler.Facts(id).Found) continue;
            try
            {
                var spec = ScheduleSpec.FromProse(when);
                if (scheduler.Create(id, spec, executable, root, out var detail))
                    putBack.Add($"{id}: {spec.Describe()}");
                else
                    problems.Add(new TimetableProblem(id, detail));
            }
            catch (Exception ex)
            {
                problems.Add(new TimetableProblem(id, ex.Message));
            }
        }

        // And the other direction: a task naming a folder that is no longer there. Moving a library leaves every task
        // it created pointing at the old path, and Windows goes on firing them at a folder that has nothing in it. When
        // this library names the same timetable and has the skill, the task is repointed here - the library is a library
        // wherever it is, and there is nothing to ask. When it does not, the task is reported rather than touched:
        // guessing which library a stray task belongs to is how a person's timetable ends up running the wrong skill.
        foreach (var (id, libraryPath, exists) in scheduler.TaskLibraries())
        {
            if (exists || libraryPath is null) continue;
            if (string.Equals(Path.GetFullPath(libraryPath), root, StringComparison.OrdinalIgnoreCase)) continue;
            var here = false;
            try { library.Load(id); here = true; } catch { here = false; }
            if (!here || !library.ReadIndex().Schedules.TryGetValue(id, out var when))
            {
                problems.Add(new TimetableProblem(id, $"its timetable points at {libraryPath}, which is not there"));
                continue;
            }
            try
            {
                var spec = ScheduleSpec.FromProse(when);
                if (scheduler.Create(id, spec, executable, root, out var detail))
                    putBack.Add($"{id}: moved from {libraryPath} to {root}");
                else
                    problems.Add(new TimetableProblem(id, $"its timetable points at {libraryPath}, which is not there, and it could not be repointed: {detail}"));
            }
            catch (Exception ex)
            {
                problems.Add(new TimetableProblem(id, $"its timetable points at {libraryPath}, which is not there: {ex.Message}"));
            }
        }

        return new TimetableCheck { Examined = examined, PutBack = putBack, Problems = problems };
    }
}
