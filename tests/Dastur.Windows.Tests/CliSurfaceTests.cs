using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The command line's own surface, held to what it promises: every command the help names runs, every option the help
/// names is one the program reads, and an option it does not read is refused instead of ignored.
///
/// This is the test that was missing when the help offered "export" and the dispatch had never heard of it. The
/// library's tests called the export method directly, so they were green; the first thing to touch the command surface
/// was the installer run, minutes later, on main. A promise the program cannot keep is worse than a missing feature,
/// because a person reads the help and trusts it.
///
/// It drives the built dastur.exe as a process, the way a person does, rather than calling the code: what a person
/// types goes in and what the program says comes back. Each command is given the argument that makes it explain
/// itself, against an empty library in a temporary directory, so nothing here can touch the person's own skills.
/// "record" is left out on purpose - it starts a recording and waits for a keypress, so the only harmless way to run
/// it is not to. It is in the "desktop" collection so that the one command here which touches the desktop (listen,
/// which asks for the hotkeys) cannot run beside a test that is recording a task and listening for the same key.
/// </summary>
[Collection("desktop")]
public class CliSurfaceTests
{
    private readonly ITestOutputHelper _out;

    public CliSurfaceTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public void EveryCommandTheHelpNamesRunsAndAnswers()
    {
        var named = NamedInHelp();
        _out.WriteLine($"the help names {named.Length} commands: {string.Join(", ", named)}");
        Assert.True(named.Length >= 15, $"the help named only {named.Length} commands, so this check would prove almost nothing");

        var library = NewLibrary();
        try
        {
            var ran = 0;
            foreach (var command in named)
            {
                if (command == "record") continue;
                var (code, output) = Run(CliPath.Value, [command, "--library", library]);
                _out.WriteLine($"dastur {command} -> {code}: {Flatten(output)}");
                Assert.DoesNotContain("unknown command", output);
                Assert.DoesNotContain("unknown option", output);
                ran++;
            }
            Assert.Equal(named.Length - 1, ran);
        }
        finally
        {
            Clean(library);
        }
    }

    [Fact]
    public void EveryOptionTheHelpNamesIsOneTheProgramReads()
    {
        var named = FlagsInHelp();
        _out.WriteLine($"the help names {named.Length} options: {string.Join(", ", named)}");
        Assert.True(named.Length >= 10, $"the help named only {named.Length} options, so this check would prove almost nothing");

        var library = NewLibrary();
        try
        {
            foreach (var flag in named)
            {
                // list reads none of them but must accept them all: the refusal happens before a command is chosen.
                var (code, output) = Run(CliPath.Value, ["list", "--library", library, flag]);
                _out.WriteLine($"dastur list {flag} -> {code}: {Flatten(output)}");
                Assert.DoesNotContain("unknown option", output);
                Assert.Equal(0, code);
            }
        }
        finally
        {
            Clean(library);
        }
    }

    [Fact]
    public void EveryCommandInTheDispatchIsInTheHelp()
    {
        var help = NamedInHelp();
        var table = DispatchTable();
        Assert.True(table.Length >= 15, $"read only {table.Length} commands out of the dispatch table, so this check is broken, not the help");
        var undocumented = table.Where(n => !help.Contains(n)).ToArray();
        Assert.True(undocumented.Length == 0,
            $"the dispatch has {string.Join(", ", undocumented)} and the help never mentions it, so nobody can find it");
    }

    /// <summary>
    /// The other direction, which nothing ran until now. The test above holds the help to the program: what the help
    /// names has to work. This one holds the program to the help, and it is the direction that was missing -
    /// <c>--allow-coordinates</c> was read by <c>dastur run</c>, named in no help line, and every check here was green,
    /// while it is the only way through for a program that shows Windows nothing about its controls. A person looking
    /// for that way out reads <c>--help</c> and finds nothing, which is the same as the option not existing.
    ///
    /// The options the program passes to itself are named in one place, with the reason each is not a person's option.
    /// A new option is therefore either in the help or in that list; there is no third place to leave it.
    /// </summary>
    [Fact]
    public void EveryOptionTheProgramReadsIsInTheHelp()
    {
        var read = OptionsInTheSource();
        _out.WriteLine($"the CLI source reads {read.Length} options: {string.Join(", ", read)}");
        Assert.True(read.Length >= 20, $"read only {read.Length} options out of the CLI source, so this check would prove almost nothing");

        var help = FlagsInHelp();
        // Passed by the program to itself, never typed by a person: --trigger says in the history what started a run
        // (the window, a hotkey, a timetable) and --write-heal is how the healing flow writes a healed skill back.
        var internalOnes = new[] { "--trigger", "--write-heal" };
        var hidden = read.Where(o => !help.Contains(o) && !internalOnes.Contains(o)).ToArray();
        Assert.True(hidden.Length == 0,
            $"the program reads {string.Join(", ", hidden)} and no line of the help names {(hidden.Length == 1 ? "it" : "them")}, so a person who needs {(hidden.Length == 1 ? "it" : "them")} cannot find {(hidden.Length == 1 ? "it" : "them")}");
    }

    /// <summary>
    /// An option the program accepts and never reads is worse than one it refuses: a person who types it is told
    /// nothing, gets exit code 0, and believes it happened. <c>--schedule</c> was exactly that - accepted by every
    /// command, read by none, while <c>dastur schedule</c> is the real one - so <c>dastur run x --schedule "daily
    /// 09:00"</c> scheduled nothing and said nothing. The allow-list is the set of options the program accepts; each
    /// one has to be read somewhere in the CLI that is not the list itself.
    /// </summary>
    [Fact]
    public void EveryOptionTheProgramAcceptsIsOneItReads()
    {
        var accepted = SwitchesInTheAllowList();
        _out.WriteLine($"the program accepts {accepted.Length} options: {string.Join(", ", accepted)}");
        Assert.True(accepted.Length >= 10, $"read only {accepted.Length} options out of the allow-list, so this check is broken, not the program");

        // The help text and the allow-list itself are taken out before the search, so an option that is only written
        // down in either of them counts as read nowhere: an option that appears in the help and the list and in no
        // line of code is exactly the silent no-op this is looking for.
        var code = string.Join("\n", CliSource());
        code = Regex.Replace(code, "UsageText = \"\"\".*?\"\"\"", "", RegexOptions.Singleline);
        code = Regex.Replace(code, "SwitchFlags = new\\(\\)\\s*\\{.*?\\};", "", RegexOptions.Singleline);
        var unread = accepted.Where(o =>
            !code.Contains($"\"{o}\"", StringComparison.Ordinal)).ToArray();
        Assert.True(unread.Length == 0,
            $"the program accepts {string.Join(", ", unread)} and reads {(unread.Length == 1 ? "it" : "them")} nowhere, so a person who types {(unread.Length == 1 ? "it" : "them")} is told nothing and gets exit code 0");
    }

    /// <summary>Every option the CLI source mentions, as a string literal.</summary>
    private static string[] OptionsInTheSource()
    {
        var found = new List<string>();
        foreach (var file in CliSource())
        {
            foreach (Match match in Regex.Matches(file, "\"(?<!-)(--[a-z][a-z0-9-]*)\""))
                found.Add(match.Groups[1].Value);
        }
        return found.Distinct().OrderBy(o => o, StringComparer.Ordinal).ToArray();
    }

    /// <summary>The options the program accepts: the allow-list the refusal is written from.</summary>
    private static string[] SwitchesInTheAllowList()
    {
        var program = CliSource().FirstOrDefault(text => text.Contains("SwitchFlags", StringComparison.Ordinal));
        Assert.True(program is not null, "no file in the CLI names SwitchFlags, so the allow-list cannot be read");
        var block = Regex.Match(program!, "SwitchFlags = new\\(\\)\\s*\\{(.*?)\\};", RegexOptions.Singleline);
        Assert.True(block.Success, "the allow-list could not be read out of SwitchFlags, so this check is broken");
        return Regex.Matches(block.Groups[1].Value, "--[a-z][a-z0-9-]*")
            .Select(m => m.Value).Distinct().OrderBy(o => o, StringComparer.Ordinal).ToArray();
    }

    private static List<string> CliSource()
    {
        var dir = Path.Combine(RepoRoot(), "src", "Dastur.Cli");
        Assert.True(Directory.Exists(dir), $"no {dir} to read the command line from");
        return Directory.GetFiles(dir, "*.cs").OrderBy(f => f, StringComparer.Ordinal).Select(File.ReadAllText).ToList();
    }

    [Fact]
    public void AMistypedOptionIsRefusedByNameRatherThanIgnored()
    {
        var library = NewLibrary();
        try
        {
            var (code, output) = Run(CliPath.Value, ["import", "nowhere.dastur", "--overwite", "--library", library]);
            _out.WriteLine($"dastur import --overwite -> {code}: {Flatten(output)}");
            Assert.Equal(2, code);
            Assert.Contains("unknown option \"--overwite\"", output);
        }
        finally
        {
            Clean(library);
        }
    }

    /// <summary>Every word the help puts straight after "dastur".</summary>
    private string[] NamedInHelp()
    {
        var (_, help) = Run(CliPath.Value, []);
        var names = new List<string>();
        foreach (var line in help.Split('\n'))
        {
            var text = line.Trim();
            if (!text.StartsWith("dastur ", StringComparison.Ordinal)) continue;
            var word = text["dastur ".Length..].Split(' ', '\t')[0];
            if (word.Length > 0 && char.IsLetter(word[0])) names.Add(word);
        }
        return names.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
    }

    /// <summary>Every option the help names, whether it takes a value or not.</summary>
    private string[] FlagsInHelp()
    {
        var (_, help) = Run(CliPath.Value, []);
        var flags = new List<string>();
        for (var i = 0; i < help.Length - 1; i++)
        {
            if (help[i] != '-' || help[i + 1] != '-') continue;
            if (i > 0 && !char.IsWhiteSpace(help[i - 1]) && help[i - 1] != '[') continue;
            var end = i;
            while (end < help.Length && (char.IsLetterOrDigit(help[end]) || help[end] == '-')) end++;
            flags.Add(help[i..end]);
            i = end - 1;
        }
        return flags.Distinct().OrderBy(f => f, StringComparer.Ordinal).ToArray();
    }

    /// <summary>
    /// The commands the dispatch actually offers, read out of its table. A source check rather than a call, because
    /// the question is "is this one documented", and a command that exists but is never named in the help cannot be
    /// reached by a person to notice.
    /// </summary>
    private static string[] DispatchTable()
    {
        var program = Path.Combine(RepoRoot(), "src", "Dastur.Cli", "Program.cs");
        Assert.True(File.Exists(program), $"no {program} to read the dispatch table from");
        var text = File.ReadAllText(program);
        return Regex.Matches(text, @"\(""([a-z][a-z-]*)"", [A-Z][A-Za-z]*\)")
            .Select(m => m.Groups[1].Value)
            .Distinct()
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Dastur.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException(
            $"no Dastur.sln above {AppContext.BaseDirectory}, so the repository cannot be found from the test");
    }

    /// <summary>
    /// The command line as built, from the solution build that ran before these tests. It is looked up loudly: a
    /// missing exe is a check that never ran, which is worse than a check that failed.
    /// </summary>
    private static readonly Lazy<string> CliPath = new(Cli);

    private static string Cli()
    {
        var bin = Path.Combine(RepoRoot(), "src", "Dastur.Cli", "bin");
        var found = Directory.Exists(bin)
            ? Directory.GetFiles(bin, "dastur.exe", SearchOption.AllDirectories)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault()
            : null;
        return found ?? throw new InvalidOperationException(
            $"no dastur.exe under {bin}. Build the solution first: dotnet build Dastur.sln");
    }

    private static string NewLibrary()
    {
        var path = Path.Combine(Path.GetTempPath(), "dastur-cli-surface-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void Clean(string path)
    {
        try { Directory.Delete(path, true); } catch (IOException) { }
    }

    private static string Flatten(string output) => output.Replace("\r", "").Replace("\n", " / ");

    /// <summary>Run dastur.exe and bring back its exit code and everything it said, or fail saying what it was doing.</summary>
    private static (int Code, string Output) Run(string exe, string[] args)
    {
        var info = new ProcessStartInfo(exe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(exe)!,
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);

        using var process = Process.Start(info) ?? throw new InvalidOperationException($"could not start {exe}");
        var said = new StringBuilder();
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) said.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) said.AppendLine(e.Data); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit(60_000))
        {
            process.Kill(true);
            Assert.Fail($"dastur {string.Join(" ", args)} was still running after 60 seconds and had said: {Flatten(said.ToString())}");
        }
        process.WaitForExit();
        return (process.ExitCode, said.ToString());
    }

    /// <summary>
    /// The scheduler's own listing, in the two shapes it comes in. This is here because the first version read the name
    /// from the start of the line: true of the plain listing, false of the one with /V where HostName comes first, and
    /// the sweep then found no tasks at all and reported "0" while a task was plainly there. The installed check caught
    /// it; this catches it in a second instead of in a run.
    /// </summary>
    [Fact]
    public void TheSchedulersListingIsReadInBothOfItsShapes()
    {
        // schtasks /Query /FO CSV /NH: the name first.
        var plain = "\"\\Dastur\\save-a-note\",\"12/25/2026 7:30:00 AM\",\"Ready\"\r\n" +
                    "\"\\Dastur\\the-other-one\",\"N/A\",\"Disabled\"\r\n" +
                    "\"\\Microsoft\\Windows\\Defrag\\ScheduledDefrag\",\"N/A\",\"Ready\"\r\n";
        Assert.Equal(new[] { "save-a-note", "the-other-one" }, WindowsScheduler.TaskIdsIn(plain));

        // The same with /V: HostName first, the name second, and a command line further along that contains the program's
        // own path - which must not be mistaken for a task's name.
        var verbose = "\"RUNNER\",\"\\Dastur\\save-a-note\",\"N/A\",\"Ready\",\"Interactive/Background\",\"N/A\"," +
                      "\"C:\\Users\\runneradmin\\AppData\\Local\\Programs\\Dastur\\cli\\dastur.exe\" run \"save-a-note\"\r\n";
        Assert.Equal(new[] { "save-a-note" }, WindowsScheduler.TaskIdsIn(verbose));

        Assert.Empty(WindowsScheduler.TaskIdsIn(""));
        Assert.Empty(WindowsScheduler.TaskIdsIn("\"\\Microsoft\\Windows\\Something\",\"N/A\",\"Ready\"\r\n"));
    }
}
