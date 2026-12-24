using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Reflection;
using Dastur.Core.Schedules;
using Dastur.Core.Input;

namespace Dastur.Windows;

/// <summary>
/// Puts a skill on Windows' own scheduler, so a scheduled run is a real run of the real executable and not a
/// background thread inside something else. Everything it creates can be removed by the same name.
/// </summary>
public sealed class WindowsScheduler
{
    private const string Folder = "Dastur";

    public static string TaskName(string skillId) => $"{Folder}\\{skillId}";

    /// <summary>Builds the command a scheduled task runs. Kept separate so it can be tested without a scheduler.</summary>
    public static string CommandLine(string executable, string skillId, string libraryRoot) =>
        $"\"{executable}\" run \"{skillId}\" --library \"{libraryRoot}\" --trigger schedule";

    public bool Create(string skillId, ScheduleSpec spec, string executable, string libraryRoot, out string detail)
    {
        var arguments = new List<string>
        {
            "/Create", "/F",
            "/TN", TaskName(skillId),
            "/TR", CommandLine(executable, skillId, libraryRoot),
        };

        if (spec.Kind == "daily")
        {
            arguments.AddRange(new[] { "/SC", "DAILY", "/ST", spec.At });
        }
        else if (spec.Kind == "weekly")
        {
            // A set of days, which is what "every Monday and Thursday" means: /SC WEEKLY with the days listed.
            arguments.AddRange(new[] { "/SC", "WEEKLY", "/D", string.Join(",", spec.Days.Select(d => d.ToUpperInvariant())), "/ST", spec.At });
        }
        else
        {
            arguments.AddRange(new[] { "/SC", "MINUTE", "/MO", spec.EveryMinutes.ToString() });
        }

        var (ok, output) = Run(arguments);
        detail = ok ? $"scheduled {spec.Describe()}" : output;
        return ok;
    }

    /// <summary>
    /// The skills this program has a task for, read from Windows rather than from the library. A task outlives the
    /// skill it runs - deleted by hand, in a library that has moved, or left behind by an uninstall - and Windows goes on
    /// firing it at a program or a skill that is not there. Nothing on the machine connects that failure to the thing
    /// that caused it, so the list has to come from the scheduler.
    /// </summary>
    public IReadOnlyList<string> TaskIds()
    {
        var (ok, output) = Run(new List<string> { "/Query", "/FO", "CSV", "/NH" });
        return ok ? TaskIdsIn(output) : Array.Empty<string>();
    }

    /// <summary>
    /// The skill ids in schtasks' CSV, kept apart from the call so the shapes schtasks really writes can be held to it.
    /// The first version read the name from the start of the line, which is where it is until /V is added and HostName
    /// comes first - and then the sweep found nothing, said nothing, and reported "0 tasks" while a task was plainly
    /// there. It was caught by the installed check, which is what the check is for; this is the test that would have
    /// caught it sooner.
    /// </summary>
    public static IReadOnlyList<string> TaskIdsIn(string csv)
    {
        var ids = new List<string>();
        if (string.IsNullOrWhiteSpace(csv)) return ids;
        var marker = Folder + "\\";

        foreach (var line in csv.Split('\n'))
        {
            // The name is one cell of the line: first in the plain listing, second when /V puts HostName ahead of it.
            // The rest of the line is the command, the author and the times, and none of those is a task's name.
            foreach (var cell in line.Trim().TrimEnd('\r').Split("\",\""))
            {
                var text = cell.Trim().Trim('"').TrimStart('\\');
                if (!text.StartsWith(marker, StringComparison.OrdinalIgnoreCase)) continue;
                var name = text[marker.Length..].Trim();
                if (name.Length == 0 || name.Contains('\\') || name.Contains(' ') || ids.Contains(name)) continue;
                ids.Add(name);
                break;
            }
        }
        return ids;
    }

    /// <summary>
    /// The library a task runs against, out of the command line schtasks keeps for it. A timetable is created with
    /// <c>--library "&lt;dir&gt;"</c>, so the folder is in the task and nowhere else - move the folder and the task goes on
    /// naming the old one, which is the quiet breakage this reads for.
    /// </summary>
    public static string? LibraryIn(string? commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine)) return null;
        var at = commandLine.IndexOf("--library", StringComparison.OrdinalIgnoreCase);
        if (at < 0) return null;
        var rest = commandLine[(at + "--library".Length)..].TrimStart();
        if (rest.Length == 0) return null;
        if (rest[0] == '"')
        {
            var end = rest.IndexOf('"', 1);
            return end > 1 ? rest[1..end] : null;
        }
        var space = rest.IndexOf(' ');
        return space < 0 ? rest : rest[..space];
    }

    /// <summary>The library each of this program's tasks runs against, and whether that folder is still there.</summary>
    public IReadOnlyList<(string SkillId, string? Library, bool Exists)> TaskLibraries()
    {
        var found = new List<(string, string?, bool)>();
        foreach (var id in TaskIds())
        {
            string? library;
            try { library = LibraryIn(Facts(id).CommandLine); }
            catch { library = null; }
            var exists = library is not null && Directory.Exists(library);
            found.Add((id, library, exists));
        }
        return found;
    }

    /// <summary>
    /// Everything this program needs to know about one timetable, read from the scheduler's own object model rather than
    /// from anything Windows prints.
    ///
    /// <c>schtasks</c> translates its field names, so a program that matches "Last Run Time" is a program that stops
    /// working on a machine that says it in another language - and stops silently, because a fact it could not read
    /// looks exactly like a task that never ran. Here the definition comes from the task's own XML (element names are
    /// fixed) and the state from properties that hand back dates as dates. One mechanism, so there is no second route
    /// for the next person to wonder about.
    ///
    /// A task that is not there and a task that could not be read are kept apart: the first is <see
    /// cref="TaskFacts.Missing"/>, the second carries a <see cref="TaskFacts.Problem"/> in the program's own words.
    /// </summary>
    public TaskFacts Facts(string skillId)
    {
        try
        {
            var type = Type.GetTypeFromProgID("Schedule.Service");
            if (type is null) return TaskFacts.Missing with { Problem = "this Windows has no task scheduler object to ask" };
            dynamic? service = Activator.CreateInstance(type);
            if (service is null) return TaskFacts.Missing with { Problem = "the task scheduler object could not be made" };

            try
            {
                service!.Connect();
                dynamic folder = service.GetFolder("\\" + Folder);
                dynamic task;
                try { task = folder.GetTask(skillId); }
                catch (Exception ex) when (IsNotFound(ex)) { return TaskFacts.Missing; }

                var problems = new List<string>();

                // The definition: the task's own XML, with fixed element names whatever the machine says.
                var facts = TaskFacts.Missing;
                try
                {
                    string xml = task.Definition.XmlText;
                    if (!string.IsNullOrWhiteSpace(xml)) facts = TaskFacts.FromDefinition(xml);
                    else problems.Add("the task has no definition to read");
                }
                catch (Exception ex) { problems.Add("definition: " + ex.GetBaseException().Message); }

                // The state: dates, not sentences. Each on its own, because a task Windows has never run and a date the
                // object model refuses are different facts and only one of them is a reason to tell the person something.
                var lastKnown = false;
                var nextKnown = false;
                DateTime? last = null, next = null;
                try { last = TaskFacts.RanAt(task.LastRunTime as DateTime?); lastKnown = true; }
                catch (Exception ex) { problems.Add("last run: " + ex.GetBaseException().Message); }
                try { next = TaskFacts.RanAt(task.NextRunTime as DateTime?); nextKnown = true; }
                catch (Exception ex) { problems.Add("next run: " + ex.GetBaseException().Message); }

                return facts with
                {
                    Found = true,
                    LastRunKnown = lastKnown,
                    LastRun = last,
                    NextRunKnown = nextKnown,
                    NextRun = next,
                    Problem = problems.Count == 0 ? facts.Problem : string.Join("; ", problems),
                };
            }
            finally
            {
                try { if (service is not null && Marshal.IsComObject(service)) Marshal.ReleaseComObject(service); } catch { }
            }
        }
        catch (Exception ex)
        {
            return TaskFacts.Missing with { Problem = ex.GetBaseException().Message };
        }
    }

    /// <summary>The scheduler's own answer for "there is no such task", which is not a fault to report.</summary>
    private static bool IsNotFound(Exception ex)
    {
        var hresult = (uint)ex.GetBaseException().HResult;
        return hresult is 0x80070002 or 0x8004130F or 0x80070003;
    }

    public bool Delete(string skillId, out string detail)
    {
        var (ok, output) = Run(new List<string> { "/Delete", "/F", "/TN", TaskName(skillId) });
        detail = ok ? "removed" : output;
        return ok;
    }

    /// <summary>Asks Windows to run the task now, as the scheduler would, and returns what it said.</summary>
    public (bool Ok, string Output) RunNow(string skillId, bool fullName = false) =>
        Run(new List<string> { "/Run", "/TN", fullName ? "\\" + TaskName(skillId) : TaskName(skillId) });

    private static (bool Ok, string Output) Run(IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo("schtasks.exe")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in arguments) start.ArgumentList.Add(a);

        try
        {
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            process.WaitForExit(20000);
            return (process.ExitCode == 0, output.Trim());
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}
