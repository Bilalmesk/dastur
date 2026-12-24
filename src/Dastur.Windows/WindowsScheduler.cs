using System.Diagnostics;
using System.Globalization;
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

    /// <summary>The command a task runs, from the verbose listing schtasks prints. Null when there is none.</summary>
    public static string? CommandIn(string? verbose)
    {
        if (string.IsNullOrWhiteSpace(verbose)) return null;
        foreach (var line in verbose.Split('\n'))
        {
            var text = line.Trim();
            if (!text.StartsWith("Task To Run:", StringComparison.OrdinalIgnoreCase)) continue;
            return text["Task To Run:".Length..].Trim();
        }
        return null;
    }

    /// <summary>The library each of this program's tasks runs against, and whether that folder is still there.</summary>
    public IReadOnlyList<(string SkillId, string? Library, bool Exists)> TaskLibraries()
    {
        var found = new List<(string, string?, bool)>();
        foreach (var id in TaskIds())
        {
            string? library;
            try { library = LibraryIn(CommandIn(QueryVerbose(id))); }
            catch { library = null; }
            var exists = library is not null && Directory.Exists(library);
            found.Add((id, library, exists));
        }
        return found;
    }

    public bool Delete(string skillId, out string detail)
    {
        var (ok, output) = Run(new List<string> { "/Delete", "/F", "/TN", TaskName(skillId) });
        detail = ok ? "removed" : output;
        return ok;
    }

    public string? Query(string skillId)
    {
        var (ok, output) = Run(new List<string> { "/Query", "/TN", TaskName(skillId), "/FO", "LIST" });
        return ok ? output : null;
    }

    /// <summary>
    /// The task in full, including the command it runs. "Task To Run" only appears in the verbose listing, and the
    /// command is the part worth checking: a task pointed at the wrong executable looks created and does nothing.
    /// </summary>
    public string? QueryVerbose(string skillId)
    {
        var (ok, output) = Run(new List<string> { "/Query", "/TN", TaskName(skillId), "/FO", "LIST", "/V" });
        return ok ? output : null;
    }

    /// <summary>
    /// When Windows last ran this skill's task, and whether it could be read at all.
    ///
    /// Windows writes the last run time into the verbose listing, and writes 11/30/1999 for a task it has never run -
    /// a placeholder, not a date, so it is read as "never". The two answers are kept apart: a listing this program
    /// cannot read (Windows' own words are translated on a non-English machine) is not the same fact as a task that
    /// never ran, and calling one the other is how a missed run stays quiet on exactly the machines that need it.
    /// </summary>
    public static bool LastRunIn(string? verbose, out DateTime? when)
    {
        when = null;
        if (string.IsNullOrWhiteSpace(verbose)) return false;
        foreach (var line in verbose!.Split('\n'))
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("Last Run Time", StringComparison.OrdinalIgnoreCase)) continue;
            var parts = trimmed.Split(':', 2);
            if (parts.Length != 2) return false;
            var text = parts[1].Trim();
            if (!DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed) &&
                !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                return false;
            when = parsed.Year < 2000 ? null : parsed;
            return true;
        }
        return false;
    }

    /// <summary>The day the timetable itself began, from Windows' own "Start Date", or null when it is not there.</summary>
    public static DateTime? StartDateIn(string? verbose)
    {
        if (string.IsNullOrWhiteSpace(verbose)) return null;
        foreach (var line in verbose!.Split('\n'))
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("Start Date", StringComparison.OrdinalIgnoreCase)) continue;
            var parts = trimmed.Split(':', 2);
            if (parts.Length != 2) return null;
            var text = parts[1].Trim();
            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed) ||
                DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                return parsed;
            return null;
        }
        return null;
    }

    /// <summary>The same query, with what schtasks said either way: a failed query is a fact worth reporting.</summary>
    public (bool Ok, string Output) QueryVerboseRaw(string skillId) =>
        Run(new List<string> { "/Query", "/TN", TaskName(skillId), "/FO", "LIST", "/V" });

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
