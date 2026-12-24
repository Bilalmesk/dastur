using Dastur.Core.Library;

namespace Dastur.Windows;

/// <summary>
/// Taking a skill off the machine. One definition of what that means, because it was two: the window removed the file,
/// the hotkey and the timetable and then asked Windows to remove the task in a try whose answer nobody read, and the
/// command line had no way to do it at all. A person who deleted the file by hand kept the hotkey and kept the task -
/// and a task whose skill is gone is a failure Windows repeats on a timetable, with nothing anywhere connecting it to
/// the skill somebody deleted last week.
/// </summary>
public static class SkillRemoval
{
    /// <summary>
    /// Removes the skill's file, its hotkey and timetable in the index, and its task in Windows. Each is reported
    /// separately: a skill whose file went and whose task did not is a half-removed skill, and saying "deleted" over
    /// that is how it stays half-removed.
    /// </summary>
    public static (bool Skill, bool Task, string Detail) Delete(SkillLibrary library, string id)
    {
        var removed = library.Delete(id);
        bool task;
        string detail;
        try
        {
            task = new WindowsScheduler().Delete(id, out detail);
        }
        catch (Exception ex)
        {
            task = false;
            detail = ex.Message;
        }
        return (removed, task, detail);
    }

    /// <summary>
    /// The tasks this program has for skills that are no longer in the library: the orphans a delete by hand, a moved
    /// library or an uninstall leaves behind. Windows is the list's source, not the index - an index that says a task is
    /// gone is not the scheduler agreeing.
    /// </summary>
    public static IReadOnlyList<string> Orphans(SkillLibrary library)
    {
        var orphans = new List<string>();
        foreach (var id in new WindowsScheduler().TaskIds())
        {
            bool there;
            try
            {
                library.Load(id);
                there = true;
            }
            catch (FileNotFoundException)
            {
                there = false;
            }
            catch
            {
                // A skill file that cannot be read is still a skill the person has: removing its timetable would be
                // taking away something they set because of a fault in reading it.
                continue;
            }
            if (!there) orphans.Add(id);
        }
        return orphans;
    }
}
