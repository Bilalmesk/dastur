using System.Diagnostics;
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
