using System.Text.Json;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Healing;
using Dastur.Core.History;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Windows;

namespace Dastur.Cli;

public static partial class Program
{
    /// <summary>
    /// Every command the command line takes, in one place: the help is checked against this table and a command is
    /// looked up in it, so the two cannot drift apart. They did - the help promised "export" for a day while the
    /// dispatch had never heard of it, and only a person typing it found out.
    /// </summary>
    private static readonly (string Name, Func<string[], int> Handler)[] Commands =
    {
        ("record", Record), ("run", Run), ("verify", Verify), ("inspect", Inspect), ("list", List),
        ("rename", Rename), ("hotkey", Hotkey), ("history", History), ("revert", Revert), ("listen", Listen),
        ("schedule", Schedule), ("schedules", Schedules), ("ask", Ask), ("suggestions", Suggestions),
        ("observe", Observe), ("tree", Tree), ("sample", Sample), ("export", Export), ("import", Import),
        ("delete", Delete), ("tasks", Tasks),
    };

    /// <summary>The command names, for the test that holds the help and this table to each other.</summary>
    public static IReadOnlyList<string> CommandNames { get; } = Commands.Select(c => c.Name).ToArray();

    /// <summary>
    /// Options that take a value, so the argument after one is a value and never a positional argument.
    /// </summary>
    private static readonly HashSet<string> ValueFlags = new()
    {
        "--set", "--name", "--out", "--param", "--assert-file", "--library", "--limit", "--step",
        // --trigger and --write-heal are the program's own: the window and the scheduler pass them to a run, so the
        // history says what started it, and the healing flow writes the healed skill back. They are not a person's
        // options and the help does not offer them - the test below keeps that list honest.
        "--model", "--heal-url", "--trigger", "--against", "--goal", "--keep",
        "--slot-model", "--slot-url", "--key", "--base-url", "--max-steps", "--after",
        // How long a pause ends one task while watching. It is a person's setting for the same reason the window has
        // one: ninety seconds is right for a hand and impossible for a check, and a number that decides where one task
        // ends should not be a special case only a check knows about.
        "--gap-ms",
    };

    /// <summary>Options that are a yes or a no.</summary>
    private static readonly HashSet<string> SwitchFlags = new()
    {
        "--remember", "--heal", "--json", "--evidence", "--write-heal", "--overwrite", "--save", "--no-save",
        "--on", "--list", "--allow-coordinates", "--prune", "--all", "--help", "-h",
    };

    /// <summary>
    /// Every option the command line reads. An option that is not here is refused by name instead of being
    /// ignored: a mistyped --overwite used to import over nothing and say it had.
    /// </summary>
    public static IReadOnlyList<string> KnownFlags { get; } =
        ValueFlags.Concat(SwitchFlags).OrderBy(f => f, StringComparer.Ordinal).ToArray();

    public static int Main(string[] args)
    {
        if (args.Length == 0) return Usage();
        try
        {
            if (UnknownOption(args) is { } option)
            {
                Console.Error.WriteLine($"dastur: unknown option \"{option}\". Try: dastur help");
                return 2;
            }

            var name = args[0];
            if (name is "--help" or "-h" or "help") return Usage();
            foreach (var (known, handler) in Commands)
                if (known == name) return handler(args.Skip(1).ToArray());
            return Unknown(name);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"dastur: {ex.Message}");
            return 2;
        }
    }

    /// <summary>The first option on the line that this program does not read, or null when it reads them all.</summary>
    private static string? UnknownOption(string[] args)
    {
        foreach (var arg in args)
            if (arg.StartsWith("--") && !ValueFlags.Contains(arg) && !SwitchFlags.Contains(arg))
                return arg;
        return null;
    }

    private static int Usage()
    {
        Console.WriteLine(UsageText);
        return 0;
    }

    /// <summary>
    /// What the program says it does. Every command named here is checked against the dispatch table by a test,
    /// and so is every option, so this page cannot promise something the program does not have.
    /// </summary>
    public const string UsageText = """
            dastur - teach a Windows task once, replay it forever
                     dastur --help (or any command with no arguments) prints this

            THE SKILL
              dastur tree <process>
                  Print the controls of a window: what a step is written from when one does not find its target.

              dastur export <file> [--library <dir>]
                  Write the whole library - every skill, the index and the history - into one archive, so a copy of it
                  can live somewhere that is not this disk.

              dastur import <file> [--library <dir>] [--overwrite] [--list]
                  Put an archive back. A skill that is already there is left alone unless --overwrite is given.
                  --list says what the archive holds and which of it is already here, and writes nothing.

              dastur sample [--library <dir>] [--overwrite]
                  Write the first skill for the Notepad that is on this machine, if the shelf is empty. The installer
                  runs this, so a fresh install has one card that runs rather than an empty shelf.

              dastur record --name "Save a note" --out skills/save-a-note.json [--param path=C:\notes.txt] [--assert-file path]
                           [--keep first-run.json] [--against earlier-run.json] [--goal "what it is for"]
                  Do the task once. Ctrl+Alt+Q ends the recording and compiles it into a skill.
                  Record the same task twice and pass the first recording with --against: anything that came out
                  different the second time, and is not a path or a number, becomes a slot a model fills at run time.
              dastur run <skill-file-or-id> [--set path=D:\other.txt] [--remember] [--heal [--model NAME]] [--evidence] [--json]
                           [--allow-coordinates] [--slot-model NAME] [--slot-url URL]
                  Replay it. Exit code 0 only when every step ran and every assertion held.
                  A step whose control the program tells Windows nothing about stops rather than clicking blind.
                  --allow-coordinates lets such a step click where it was recorded: it is the way through for a
                  program with no accessibility tree, and it is the one thing here that can touch the wrong control,
                  so it is never on unless you ask for it.
                  A slot is filled by the configured model (DASTUR_MODEL, or --slot-model); --set wins over it, and
                  --remember keeps a value you typed as the slot's own so it needs no model again. --slot-url points
                  the slot model at an endpoint of your own.
              dastur verify <skill-file-or-id> [--set k=v]
                  Check the assertions only, without touching anything.
              dastur inspect <skill-file-or-id>
                  Print the steps, parameters and assertions.

            LEARNING
              dastur ask "save this note" [--save "Save a note"] [--model NAME] [--base-url URL] [--key K]
                         [--max-steps N] [--no-save]
                  Say what you want in words. It takes one action at a time, stops before anything that changes
                  something, and stops and tells you when it loses its place. --save keeps what it did as a skill,
                  --no-save is the default and says so out loud. --max-steps caps how many actions it may take
                  before it stops and tells you where it got to.
              dastur suggestions
                  Tasks it has seen you repeat, offered once each. accept <id> or dismiss <id>.
              dastur observe --on [--after N] [--gap-ms N]
                  Watch for a task you repeat three times and offer to make it a skill. Off unless you ask.
                  --after N says how many times counts as a repeat, if three is not your answer.

            THE LIBRARY  (--library <dir>, default %LOCALAPPDATA%\Dastur\skills - the same shelf the window uses)
              dastur list
                  Every skill with its hotkey and how its last run went.
              dastur rename <id> "a better name"
              dastur hotkey <id> ctrl+alt+1        (or "none" to clear it)
              dastur history <id> [--limit 10]
                  What happened last time, including every healing event.
              dastur revert <id> [--step 2]
                  Put back the target a healer rewrote.
              dastur listen [--heal [--model NAME]]
                  Run a skill when its hotkey is pressed. The window starts this for you; run it yourself when you
                  want the hotkeys without the window.
              dastur schedule <id> "daily 09:00"    (or "every 60", or "off")
                  Have Windows run a skill on a timetable, whether or not Dastur is open.
              dastur schedules
                  What is on a timetable.
              dastur delete <id>
                  Take the skill off the machine: its file, its hotkey, its timetable and its task in Windows.
              dastur tasks [--prune] [--all]
                  What Windows is still set to run, including timetables whose skill is gone. --prune removes those;
                  --all removes every task in Dastur's own folder, which is what the uninstaller asks for.

            HEALING
              --heal needs an endpoint and a key, and a model named either way:
                --heal-url URL         the endpoint, when you would rather type it than set it
                DASTUR_HEAL_BASE_URL   default http://localhost:11434/v1 (a local Ollama)
                DASTUR_HEAL_KEY        only for a hosted endpoint
                DASTUR_HEAL_MODEL      or --model on the command line
              A healed step is never applied silently when it is destructive or lands on a different kind of
              control: the run pauses and the window is yours.
            """;

    private static int Unknown(string cmd)
    {
        Console.Error.WriteLine($"dastur: unknown command \"{cmd}\"");
        return Usage();
    }

    private static SkillLibrary Library(string[] args) => new(Arg(args, "--library") ?? SkillLibrary.DefaultRoot());

    private static int Record(string[] args)
    {
        var name = Arg(args, "--name") ?? "untitled";
        var outPath = Arg(args, "--out") ?? $"skills/{name.ToLowerInvariant().Replace(' ', '-')}.json";
        var parameters = new List<Parameter>();
        foreach (var p in Args(args, "--param"))
        {
            var i = p.IndexOf('=');
            if (i <= 0) throw new ArgumentException($"--param expects name=value, got \"{p}\"");
            parameters.Add(new Parameter { Name = p[..i], Sample = p[(i + 1)..] });
        }
        var assertions = new List<Assertion>();
        foreach (var f in Args(args, "--assert-file"))
            assertions.Add(new Assertion { Kind = AssertionKind.FileExists, Value = f });

        Console.WriteLine("Recording. Do the task once, then press Ctrl+Alt+Q.");
        using var recorder = new HookRecorder();
        recorder.Start();
        // Low-level hooks are delivered on the thread that installed them, so this thread has to keep
        // pumping messages or no keystroke would ever be seen.
        while (recorder.IsRecording)
        {
            System.Windows.Forms.Application.DoEvents();
            Thread.Sleep(10);
        }
        recorder.Stop();

        var events = recorder.Events;
        Console.WriteLine($"Captured {events.Count} events.");

        if (Arg(args, "--keep") is { } keep)
        {
            RecordingStore.Save(recorder.Recording, keep);
            Console.WriteLine($"kept the recording itself: {keep}");
        }

        var compileOptions = new CompileOptions
        {
            Name = name,
            Parameters = parameters,
            Assertions = assertions,
            Goal = Arg(args, "--goal"),
        };

        // Record the same task a second time and hand in the first recording: what changed between the two is a
        // value that has to be written fresh on every run, and it becomes a slot rather than a hard-coded word.
        var runs = new List<Recording>();
        if (Arg(args, "--against") is { } against)
        {
            runs.Add(RecordingStore.Load(against));
            Console.WriteLine($"comparing with {against}");
        }
        runs.Add(recorder.Recording);

        var skill = new SkillCompiler().Compile(runs, compileOptions);

        var problems = SkillStore.Validate(skill);
        if (problems.Count > 0)
        {
            Console.WriteLine("This recording does not compile into a replayable skill:");
            foreach (var p in problems) Console.WriteLine($"  - {p}");
            return 1;
        }

        SkillStore.Save(skill, outPath);
        Console.WriteLine($"Saved {outPath}");
        Print(skill);
        return 0;
    }

    private static int Run(string[] args)
    {
        var reference = Positional(args) ?? throw new ArgumentException("give the skill to run");
        var library = Library(args);
        var skill = ResolveSkill(args, reference);
        var problems = SkillStore.Validate(skill);
        if (problems.Count > 0)
        {
            Console.Error.WriteLine("refusing to run a skill that cannot verify itself:");
            foreach (var p in problems) Console.Error.WriteLine($"  - {p}");
            return 1;
        }

        var values = Values(args, skill);
        var result = RunSkill(library, skill, values, new RunSettings
        {
            Heal = Has(args, "--heal"),
            Model = Arg(args, "--model"),
            HealUrl = Arg(args, "--heal-url"),
            SlotModel = Arg(args, "--slot-model"),
            SlotBaseUrl = Arg(args, "--slot-url"),
            Evidence = Has(args, "--evidence"),
            AllowCoordinates = Has(args, "--allow-coordinates"),
            Trigger = Arg(args, "--trigger") ?? "manual",
        });

        if (result is null) return 2;

        // What the policy worked out from a consultant is written back at once, so the same screen never has to be
        // asked about again. This is the difference between a tool that helps once and one that gets faster.
        if (result.Learned.Count > 0)
        {
            foreach (var learned in result.Learned)
                Console.WriteLine($"learned: step {learned.StepIndex + 1} is {learned.Target.Describe()} on this screen ({learned.Confidence:0.00}) - {learned.Why}");
            SkillStore.Save(skill, PathFor(args, reference));
            Console.WriteLine($"saved what it learned into {PathFor(args, reference)}");
        }

        // A value a person typed for this run is remembered only when they say so, and once remembered the slot
        // needs no model at all.
        if (Has(args, "--remember"))
        {
            var pinned = 0;
            foreach (var slot in skill.Parameters.Where(p => p.IsSlot))
            {
                if (!values.TryGetValue(slot.Name, out var chosen) || string.IsNullOrWhiteSpace(chosen)) continue;
                slot.Sample = chosen;
                slot.Pinned = true;
                pinned++;
                Console.WriteLine($"remembered {slot.Name} = \"{chosen}\"");
            }
            if (pinned > 0) SkillStore.Save(skill, PathFor(args, reference));
        }

        if (result.Healed)
        {
            // A healed skill is written back only when the person asked for it, so a rewrite can be reviewed.
            if (Has(args, "--write-heal")) SkillStore.Save(skill, PathFor(args, reference));
            else Console.WriteLine("(healed in this run; pass --write-heal to save the rewrite into the skill)");
        }

        if (Has(args, "--json"))
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        else
            PrintResult(result);

        // A run that stood aside for one already going is not a failure: the skill is running, which is what was asked.
        return result.Busy ? 0 : result.Verified ? 0 : result.Paused ? 3 : 1;
    }

    /// <summary>
    /// What a window's controls actually are, as the automation tree sees them. A step that does not find its control
    /// is a question about this list, not a mystery: the control type, name, automation id and class are the four
    /// things a step is written from.
    /// </summary>
    private static int Tree(string[] args)
    {
        var what = Positional(args) ?? throw new ArgumentException("say which window: a process name such as notepad");
        using var resolver = new UiaResolver();
        var lines = resolver.Describe(what);
        if (lines.Count == 0)
        {
            Console.Error.WriteLine($"no window matched \"{what}\"");
            return 1;
        }

        foreach (var line in lines) Console.WriteLine(line);
        return 0;
    }

    private static int Verify(string[] args)
    {
        var reference = Positional(args) ?? throw new ArgumentException("give the skill to verify");
        var skill = ResolveSkill(args, reference);
        var values = Values(args, skill);

        using var resolver = new UiaResolver();
        var outcomes = AssertionEvaluator.Evaluate(skill, values, resolver, new WinDesktop());
        var ok = outcomes.All(o => o.Ok);
        foreach (var o in outcomes)
            Console.WriteLine($"{(o.Ok ? "ok  " : "FAIL")} {o.Assertion}  {o.Detail}");
        return ok ? 0 : 1;
    }

    private static int Inspect(string[] args)
    {
        var reference = Positional(args) ?? throw new ArgumentException("give the skill to inspect");
        var skill = ResolveSkill(args, reference);
        Print(skill);
        var problems = SkillStore.Validate(skill);
        foreach (var p in problems) Console.WriteLine($"problem: {p}");
        return problems.Count == 0 ? 0 : 1;
    }

    private static int List(string[] args)
    {
        var library = Library(args);
        var skills = library.List();
        if (skills.Count == 0)
        {
            Console.WriteLine($"no skills in {Path.GetFullPath(library.Root)}");
            return 0;
        }

        // A file that cannot be read as a skill is not on the shelf, and it is not nothing either: it is in the folder
        // and it is named here, because a skill that vanishes without a word reads as the app having lost it.
        if (library.Unreadable.Count > 0)
            Console.WriteLine($"{library.Unreadable.Count} file(s) in the library could not be read as a skill: " +
                              string.Join(", ", library.Unreadable));

        var history = new SkillHistory(Path.Combine(library.Root, "history"));
        Console.WriteLine($"{"skill",-32} {"hotkey",-14} {"steps",5}  last run");
        foreach (var skill in skills)
        {
            var last = history.Read(skill.Id).LastOrDefault();
            var lastRun = last is null ? "never run" : $"{last.Status} {last.TotalMs} ms {last.StartedAt:yyyy-MM-dd HH:mm}";
            Console.WriteLine($"{Truncate(skill.Name, 32),-32} {library.HotkeyFor(skill.Id) ?? "",-14} {skill.Steps.Count,5}  {lastRun}");
        }
        return 0;
    }

    private static int Rename(string[] args)
    {
        var id = Positional(args) ?? throw new ArgumentException("give the skill id");
        var newName = args.SkipWhile(a => a != id).Skip(1).FirstOrDefault(a => !a.StartsWith("--"))
                      ?? throw new ArgumentException("give the new name");
        var skill = Library(args).Rename(id, newName);
        Console.WriteLine($"{skill.Id} is now \"{skill.Name}\"");
        return 0;
    }

    /// <summary>
    /// Off the machine, not just off the shelf: the file, the hotkey, the timetable, and the task in Windows. The
    /// command line could not do this at all, so the only way to remove a skill from it was to delete the file by hand -
    /// which left the hotkey in the index and the task firing in Windows, at a skill that was not there.
    /// </summary>
    private static int Delete(string[] args)
    {
        var id = Positional(args) ?? throw new ArgumentException("give the skill id");
        var library = Library(args);
        var (removed, task, detail) = SkillRemoval.Delete(library, id);
        if (!removed)
        {
            Console.Error.WriteLine($"dastur: there is no skill \"{id}\" in {library.Root}");
            return 1;
        }
        Console.WriteLine($"{id}: removed from the library");
        Console.WriteLine($"{id}: {(task ? "its timetable is off Windows' scheduler" : "its timetable is still there: " + detail)}");
        if (!task) return 1;
        return 0;
    }

    /// <summary>
    /// What Windows is still set to run. A task outlives the skill it runs - deleted by hand, in a library that has
    /// moved, or left behind by an uninstall - and the failure it makes every day is connected to nothing a person can
    /// see. --prune takes those away and says which.
    /// </summary>
    private static int Tasks(string[] args)
    {
        var library = Library(args);
        var scheduler = new Dastur.Windows.WindowsScheduler();
        var prune = args.Contains("--prune");
        // --all is for the uninstaller: the program is going away, so every task in its own namespace goes with it,
        // including the ones whose skill was deleted by hand and which therefore have no index entry to be matched
        // against. That orphan is the one a sweep driven by the index would leave behind in the one place a person is
        // most entitled to expect none.
        var everything = args.Contains("--all");
        var orphans = SkillRemoval.Orphans(library);
        var all = scheduler.TaskIds();
        var doomed = everything ? all.ToList() : orphans;
        Console.WriteLine($"{all.Count} task(s) under Dastur's own folder, {orphans.Count} of them for a skill this library does not have");
        var libraries = scheduler.TaskLibraries().ToDictionary(t => t.SkillId, t => (t.Library, t.Exists));
        foreach (var id in all)
        {
            var facts = scheduler.Facts(id);
            var when = facts.NextRunKnown && facts.NextRun is { } next
                ? "Next Run Time: " + next.ToString("G", System.Globalization.CultureInfo.CurrentCulture)
                : "";
            var (libraryPath, exists) = libraries.TryGetValue(id, out var known) ? known : (null, true);
            var where = libraryPath is null ? "" : $"   in {libraryPath}{(exists ? "" : "   (that folder is not there)")}";
            Console.WriteLine($"  {id}{(orphans.Contains(id) ? "   (the skill is gone)" : "")}{(when.Length > 0 ? "   " + when : "")}{where}");
        }
        if (!prune) return 0;

        var removed = 0;
        foreach (var id in doomed)
        {
            if (scheduler.Delete(id, out var detail)) removed++;
            else Console.Error.WriteLine($"  {id}: could not be removed: {detail}");
        }
        Console.WriteLine($"{removed} of {doomed.Count} timetable(s) taken off Windows' scheduler");
        return removed == doomed.Count ? 0 : 1;
    }

    private static int Hotkey(string[] args)
    {
        var id = Positional(args) ?? throw new ArgumentException("give the skill id");
        var chord = args.SkipWhile(a => a != id).Skip(1).FirstOrDefault(a => !a.StartsWith("--"))
                    ?? throw new ArgumentException("give a chord such as ctrl+alt+1, or \"none\"");
        var library = Library(args);
        if (chord.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            library.ClearHotkey(id);
            Console.WriteLine($"{id} has no hotkey");
        }
        else
        {
            library.SetHotkey(id, chord);
            Console.WriteLine($"{id} is on {library.HotkeyFor(id)}");
        }
        return 0;
    }

    private static int History(string[] args)
    {
        var id = Positional(args) ?? throw new ArgumentException("give the skill id");
        var library = Library(args);
        var history = new SkillHistory(Path.Combine(library.Root, "history"));
        var limit = int.TryParse(Arg(args, "--limit"), out var n) ? n : 10;
        var runs = history.Read(id).TakeLast(limit).Reverse().ToList();
        if (runs.Count == 0)
        {
            Console.WriteLine("no runs recorded");
            return 0;
        }

        // A history file can lose a line without losing the rest - a run cut off mid-write, a file edited by hand. The
        // number is said out loud here rather than left as a short list that looks complete.
        if (history.Skipped > 0)
            Console.WriteLine($"{history.Skipped} line(s) in the history could not be read and were skipped");
        // How many runs there are in all, because the list below stops at --limit and a list that stops is not a list
        // that ended. It costs a line count, not a parse.
        var total = history.Count();
        if (total > runs.Count)
            Console.WriteLine($"showing the newest {runs.Count} of {total} run(s) recorded");

        foreach (var run in runs)
        {
            Console.WriteLine($"{run.StartedAt:yyyy-MM-dd HH:mm}  {run.Status,-16} {run.TotalMs,6} ms  {run.Machine}");
            foreach (var step in run.Steps)
                Console.WriteLine($"    {(step.Ok ? "ok  " : "FAIL")} {step.Index}. {step.Step} {step.ElapsedMs} ms" +
                                  (step.Evidence is null ? "" : $"  [{step.Evidence}]"));
            foreach (var decision in run.Decisions)
                Console.WriteLine($"    decided {decision.StepIndex + 1}. {decision.Rule} ({decision.Confidence:0.00}): {decision.Reason}");
            foreach (var filled in run.SlotsFilled)
                Console.WriteLine($"    slot {filled}");
            foreach (var heal in run.Healing)
                Console.WriteLine($"    heal step {heal.StepIndex}: {heal.Decision} {heal.Confidence:0.00} " +
                                  $"{heal.Wanted} -> {heal.Proposed ?? "nothing"}{(heal.Applied ? " (applied)" : "")}");
            if (run.Reason is not null) Console.WriteLine($"    reason: {run.Reason}");
        }
        return 0;
    }

    private static int Revert(string[] args)
    {
        var id = Positional(args) ?? throw new ArgumentException("give the skill id");
        var library = Library(args);
        var skill = library.Load(id);
        var stepArg = Arg(args, "--step");

        var changed = stepArg is not null
            ? library.Revert(skill, int.Parse(stepArg))
            : library.RevertAll(skill);

        if (!changed)
        {
            Console.WriteLine("nothing to revert: no step in this skill was rewritten by a healer");
            return 0;
        }

        library.Save(skill);
        Console.WriteLine("reverted; the skill is back to the targets it was recorded with");
        Print(skill);
        return 0;
    }

    private static Skill ResolveSkill(string[] args, string reference)
    {
        if (File.Exists(reference)) return SkillStore.Load(reference);
        return Library(args).Load(reference);
    }

    private static string PathFor(string[] args, string reference) =>
        File.Exists(reference) ? reference : Path.Combine(Library(args).Root, reference + ".json");

    private static void Print(Skill skill)
    {
        Console.WriteLine($"{skill.Name}  (recorded on {skill.RecordedOn.Machine}, {skill.RecordedOn.Windows})");
        Console.WriteLine($"{skill.Steps.Count} steps, {skill.Parameters.Count} parameters, {skill.Assertions.Count} assertions");
        foreach (var p in skill.Parameters) Console.WriteLine($"  parameter {{{{{p.Name}}}}} = \"{p.Sample}\"");
        foreach (var s in skill.Steps)
        {
            var healed = s.Healed is { Count: > 0 } ? $"  (healed {s.Healed.Count}x)" : "";
            var destructive = s.Destructive ? "  [destructive]" : "";
            Console.WriteLine($"  {s.Index}. {s.Describe()}{(s.Text is not null && s.Kind == StepKind.SetText ? $" \"{s.Text}\"" : "")}{healed}{destructive}");
        }
        foreach (var a in skill.Assertions) Console.WriteLine($"  assert {a.Describe()}");
    }

    private static void PrintResult(RunResult result)
    {
        // A run that stood aside for one already going has nothing to report about steps, and printing "stopped at:"
        // with nothing after it would read as a broken run rather than as a run that never started.
        if (result.Busy)
        {
            Console.WriteLine($"{result.Reason} (another run of it is going, so nothing was touched)");
            return;
        }

        foreach (var s in result.Steps)
            Console.WriteLine($"{(s.Ok ? "ok  " : "FAIL")} {s.Index}. {s.Step}  {s.ElapsedMs} ms  {s.Detail}");
        foreach (var a in result.Assertions)
            Console.WriteLine($"{(a.Ok ? "ok  " : "FAIL")} assert {a.Assertion}  {a.Detail}");
        foreach (var decision in result.Decisions)
            Console.WriteLine($"decided {decision.StepIndex + 1}. {decision.Rule} ({decision.Confidence:0.00}): {decision.Reason}");
        foreach (var slot in result.SlotsFilled)
            Console.WriteLine($"slot {slot}");
        foreach (var h in result.Healing)
            Console.WriteLine($"heal {h.StepIndex}: {h.Decision} {h.Confidence:0.00} {h.Wanted} -> {h.Proposed ?? "nothing"}{(h.Applied ? " (applied)" : "")}  {h.Reason}");
        Console.WriteLine($"{result.Status.ToUpperInvariant()} in {result.TotalMs} ms");
        if (!result.Verified)
        {
            Console.WriteLine($"stopped at: {result.FailedAt}");
            Console.WriteLine($"reason: {result.Reason}");
        }
    }

    private static Dictionary<string, string> Values(string[] args, Skill skill)
    {
        var values = ReplayEngine.DefaultValues(skill);
        foreach (var kv in Args(args, "--set"))
        {
            var i = kv.IndexOf('=');
            if (i <= 0) throw new ArgumentException($"--set expects name=value, got \"{kv}\"");
            values[kv[..i]] = kv[(i + 1)..];
        }
        return values;
    }

    private static bool Has(string[] args, string flag) => args.Contains(flag);

    private static string? Arg(string[] args, string flag)
    {
        var i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static IEnumerable<string> Args(string[] args, string flag)
    {
        for (var i = 0; i < args.Length; i++)
            if (args[i] == flag && i + 1 < args.Length) yield return args[++i];
    }

    private static string? Positional(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (ValueFlags.Contains(args[i])) { i++; continue; }
            if (args[i].StartsWith("--")) continue;
            return args[i];
        }
        return null;
    }

    private static string Truncate(string s, int width) => s.Length <= width ? s : s[..(width - 1)] + "…";
}
