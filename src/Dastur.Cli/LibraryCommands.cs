using Dastur.Core.Ask;
using Dastur.Core.Healing;
using Dastur.Core.History;
using Dastur.Core.Input;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Windows;

namespace Dastur.Cli;

/// <summary>
/// The parts of the command line that are about running a skill the same way whatever started it: a person,
/// a hotkey, or Windows' own scheduler. One code path, so a scheduled run is as honest as a manual one.
/// </summary>
public static partial class Program
{
    internal sealed class RunSettings
    {
        public bool Heal { get; init; }
        public string? Model { get; init; }
        public string? HealUrl { get; init; }
        public bool Evidence { get; init; }
        public bool AllowCoordinates { get; init; }
        /// <summary>Overrides the model used to fill a generative slot, when it is not the one in the environment.</summary>
        public string? SlotModel { get; init; }
        public string? SlotBaseUrl { get; init; }
        /// <summary>manual, hotkey or schedule. Written into the history, so a run never pretends to be a person.</summary>
        public string Trigger { get; init; } = "manual";
        public bool Quiet { get; init; }
    }

    private static RunResult? RunSkill(SkillLibrary library, Skill skill, Dictionary<string, string> values, RunSettings settings)
    {
        IHealer? healer = null;
        if (settings.Heal)
        {
            var healOptions = HealOptions.FromEnvironment();
            if (settings.Model is { } model) healOptions.Model = model;
            if (settings.HealUrl is { } url) healOptions.BaseUrl = url;
            if (!healOptions.IsConfigured)
            {
                Console.Error.WriteLine("healing was asked for but no model was named: pass --model <name> or set DASTUR_HEAL_MODEL.");
                return null;
            }
            healer = new ModelHealer(healOptions);
        }

        // A slot is filled by whatever model is configured. Without one the run stops before it touches anything
        // and says which value it needed, which is better than replaying last week's words.
        var slotOptions = AskModelOptions.FromEnvironment();
        if (settings.SlotModel is { } slotModel) slotOptions.Model = slotModel;
        if (settings.SlotBaseUrl is { } slotUrl) slotOptions.BaseUrl = slotUrl;

        var options = new RunOptions
        {
            AllowCoordinateFallback = settings.AllowCoordinates,
            CaptureEvidence = settings.Evidence,
            SlotFiller = slotOptions.IsConfigured ? new ModelSlotFiller(slotOptions) : null,
            Consultant = ModelPolicyConsultant.FromEnvironment(),
        };

        // The same lease the window takes. A schedule fires on its own process and does not know a person just pressed
        // the hotkey; the second run says so instead of driving the same window at the same time.
        using var lease = SingleRun.TryEnter(library.Root, skill.Id);
        if (!lease.Held)
        {
            var busy = new RunResult
            {
                Busy = true,
                Reason = $"\"{skill.Name}\" is already running, so this one did not start",
            };
            Console.WriteLine($"{DateTimeOffset.Now:HH:mm:ss} {skill.Name} ({settings.Trigger}): {busy.Reason}");
            return busy;
        }

        // One run at a time for the whole library, not only for this skill: two different skills at once are two runs
        // driving one keyboard and one focus. A scheduled run is exactly where this happens - it fires while the person
        // is running something else.
        using var screen = ScreenLease.TryEnter(library.Root, skill.Id, skill.Name);
        if (!screen.Held && screen.HeldBy.Length > 0)
        {
            var busy = new RunResult
            {
                Busy = true,
                Reason = $"\"{screen.HeldBy}\" is already running, so this one did not start",
            };
            Console.WriteLine($"{DateTimeOffset.Now:HH:mm:ss} {skill.Name} ({settings.Trigger}): {busy.Reason}");
            return busy;
        }

        var startedAt = DateTimeOffset.UtcNow;
        var history = new SkillHistory(Path.Combine(library.Root, "history"));
        var timedOut = false;
        var lastStep = "";
        using var recorder = new LibraryRecorder(history, Path.Combine(library.Root, "runs"), startedAt, settings.Trigger,
            () => !timedOut);
        using var resolver = new UiaResolver();
        var desktop = new WinDesktop();
        // The same door the window uses: a skill whose window is not open says so before anything is typed, whether it
        // was started by hand, by a key or by Windows' scheduler.
        var refused = Dastur.Core.Replay.Preflight.Stop(skill, resolver, desktop);
        if (refused is not null)
        {
            history.Append(skill, refused, startedAt, Environment.MachineName, null, null, settings.Trigger);
            if (settings.Quiet)
                Console.WriteLine($"{DateTimeOffset.Now:HH:mm:ss} {skill.Name} ({settings.Trigger}): {refused.Status} in {refused.TotalMs} ms - {refused.Reason}");
            return refused;
        }
        var engine = new ReplayEngine(resolver, new WinInput(), desktop, null, healer,
            options.CaptureEvidence || healer is not null ? new ScreenCapture() : null, recorder);

        // The same ceiling the window uses: a run that stops responding has to end and say so wherever it was started,
        // because a hotkey or a schedule is exactly where nobody is watching a spinner.
        var runOptions = options;
        runOptions.ShouldStop = () => timedOut;
        runOptions.OnStep = step => lastStep = $"step {step.Index + 1} ({step.Step})";
        var result = RunCeiling.Run(
            () => engine.Run(skill, values, runOptions),
            RunCeiling.DefaultMs,
            () => lastStep.Length > 0 ? lastStep : null,
            OpenWindows.Names,
            () => timedOut = true);

        if (result.TimedOut)
            history.Append(skill, result, startedAt, Environment.MachineName, null, null, settings.Trigger);
        if (settings.Quiet)
            Console.WriteLine($"{DateTimeOffset.Now:HH:mm:ss} {skill.Name} ({settings.Trigger}): {result.Status} in {result.TotalMs} ms" +
                              (result.Verified ? "" : $" - {result.Reason}"));
        return result;
    }

    /// <summary>
    /// Writes the sample skill for the Notepad on this machine. Returns zero whether or not it wrote one: the installer
    /// runs this at the end of a silent install, and an install must not fail because a machine's Notepad is unusual.
    /// What happened is printed either way.
    /// </summary>
    /// <summary>The whole library in one file, so a person can carry it or keep a copy somewhere else.</summary>
    private static int Export(string[] args)
    {
        var path = Positional(args) ?? throw new ArgumentException("give the file to write, such as Dastur-skills.zip");
        var library = Library(args);
        var skills = library.List();
        if (skills.Count == 0)
        {
            Console.WriteLine($"there is nothing to export: no skills in {Path.GetFullPath(library.Root)}");
            return 1;
        }

        var manifest = LibraryArchive.Write(library, path);
        Console.WriteLine($"wrote {manifest.Skills} skill(s) and {manifest.Runs} run(s) into {Path.GetFullPath(path)}");
        foreach (var skill in skills) Console.WriteLine($"  {skill.Name}");
        return 0;
    }

    /// <summary>An archive back into a library, leaving what is already there alone unless asked to replace it.</summary>
    private static int Import(string[] args)
    {
        var path = Positional(args) ?? throw new ArgumentException("give the archive to read, such as Dastur-skills.zip");
        if (!File.Exists(path)) throw new FileNotFoundException($"there is no archive at {Path.GetFullPath(path)}", path);
        var library = Library(args);
        var overwrite = Has(args, "--overwrite");

        // An import writes into what a person has. Before it does, they can look: what the archive holds, and which of
        // it is already here - the difference between "this adds a skill" and "this replaces one".
        if (Has(args, "--list")) return LookInside(path, library);

        var (added, skipped, problems) = LibraryArchive.Import(path, library, overwrite);
        Console.WriteLine($"added {added} skill(s), left {skipped} that were already there");
        foreach (var problem in problems) Console.WriteLine($"  not read: {problem}");

        // A timetable is a task in Windows, not a line in the index. A library that came from another machine says "every
        // day at 09:00" on the card while nothing on this machine will ever run it, which is the one thing a person
        // moving their work cannot check for themselves. Say which ones, with the line that puts each back.
        var index = library.ReadIndex();
        var scheduler = new WindowsScheduler();
        var missing = library.List()
            .Where(s => index.Schedules.ContainsKey(s.Id))
            .Where(s => !scheduler.Facts(s.Id).Found)
            .ToList();
        if (missing.Count > 0)
        {
            Console.WriteLine($"{missing.Count} skill(s) are on a timetable this machine does not have yet:");
            foreach (var skill in missing)
                Console.WriteLine($"  {skill.Name}: dastur schedule {skill.Id} \"{ScheduleSpec.FromProse(index.Schedules[skill.Id]).ToInput()}\"");
        }

        return added > 0 || skipped > 0 ? 0 : 1;
    }

    /// <summary>
    /// What an archive holds, said without writing anything: the manifest it carries, each skill in it, and whether
    /// that skill is already in this library. Reading is the whole of it - the library is only ever read.
    /// </summary>
    private static int LookInside(string path, SkillLibrary library)
    {
        var (manifest, skills, problems, theirs) = LibraryArchive.Inspect(path);
        var here = library.List().Select(s => s.Id).ToHashSet(StringComparer.Ordinal);

        if (manifest is not null)
            Console.WriteLine($"{Path.GetFullPath(path)}: {manifest.Skills} skill(s) and {manifest.Runs} run(s), " +
                              $"written by {manifest.MadeBy} on {manifest.MadeAt:yyyy-MM-dd HH:mm} UTC");
        else
            Console.WriteLine($"{Path.GetFullPath(path)}: {skills.Count} skill(s), and the archive says nothing about itself");

        foreach (var skill in skills)
            Console.WriteLine($"  {skill.Name}{(here.Contains(skill.Id) ? "  (already on this machine)" : "")}");
        foreach (var problem in problems) Console.WriteLine($"  not read: {problem}");

        // A timetable in an archive is a line in a file, not a task in Windows. Saying so before anything is written is
        // the point of looking: a person deciding whether to import wants to know what this machine will not have.
        // The timetable is the archive's, the task is this machine's: a person deciding whether to import wants to know
        // what this machine will not have afterwards.
        var scheduler = new WindowsScheduler();
        var timetables = skills
            .Where(s => theirs is not null && theirs.Schedules.ContainsKey(s.Id) && !scheduler.Facts(s.Id).Found)
            .ToList();
        if (timetables.Count > 0)
        {
            Console.WriteLine($"{timetables.Count} of them are on a timetable this machine does not have; the import says how to put each back:");
            foreach (var skill in timetables)
                Console.WriteLine($"  {skill.Name}: {theirs!.Schedules[skill.Id]}");
        }

        Console.WriteLine("nothing was written. The same command without --list puts these in the library.");
        return skills.Count > 0 ? 0 : 1;
    }

    private static int Sample(string[] args)
    {
        var library = Library(args);
        var (wrote, said) = SampleSeeder.Seed(library, Has(args, "--overwrite"), language:
            Dastur.Core.Store.ModelSettings.ResolveLanguage(
                null,
                Dastur.Core.Store.ModelSettings.Load(library.Root).Language,
                System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName));
        Console.WriteLine($"{DateTimeOffset.Now:HH:mm:ss} {said}");
        if (wrote)
            Console.WriteLine($"{DateTimeOffset.Now:HH:mm:ss} shelf: {Path.GetFullPath(library.Root)}");
        return 0;
    }

    private static int Listen(string[] args)
    {
        var library = Library(args);
        var settings = new RunSettings
        {
            Heal = Has(args, "--heal"),
            Model = Arg(args, "--model"),
            HealUrl = Arg(args, "--heal-url"),
            Trigger = "hotkey",
            Quiet = true,
        };

        using var hotkeys = new GlobalHotkeys();
        if (!hotkeys.IsPrimary)
        {
            Console.Error.WriteLine("another Dastur is already listening, so this one will not register the hotkeys.");
            return 1;
        }

        var index = library.ReadIndex();
        if (index.Hotkeys.Count == 0)
        {
            Console.WriteLine($"no hotkeys in {Path.GetFullPath(library.IndexPath)}; set one with: dastur hotkey <id> ctrl+alt+1");
            return 0;
        }

        var registered = 0;
        foreach (var (chord, skillId) in index.Hotkeys)
        {
            Skill skill;
            try { skill = library.Load(skillId); }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"{chord}: no skill \"{skillId}\"");
                continue;
            }

            var ok = hotkeys.Register(chord, () =>
            {
                // Loaded again at press time, so editing a skill does not need a restart.
                var live = library.Load(skillId);
                RunSkill(library, live, ReplayEngine.DefaultValues(live), settings);
            });

            Console.WriteLine(ok ? $"{chord} -> {skill.Name}" : $"{chord}: Windows refused it, another program owns that chord");
            if (ok) registered++;
        }

        if (registered == 0) return 1;

        Console.WriteLine("listening; Ctrl+C to stop");
        var quit = new ManualResetEventSlim();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; quit.Set(); };
        quit.Wait();
        return 0;
    }

    private static int Schedule(string[] args)
    {
        var id = Positional(args) ?? throw new ArgumentException("give the skill id");
        var when = args.SkipWhile(a => a != id).Skip(1).FirstOrDefault(a => !a.StartsWith("--"))
                   ?? throw new ArgumentException("give \"daily 09:00\", \"every 60\" or \"off\"");

        var library = Library(args);
        var scheduler = new WindowsScheduler();

        if (when.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            scheduler.Delete(id, out var removed);
            library.UpdateIndex(index => index.Schedules.Remove(id));
            Console.WriteLine($"{id}: {removed}");
            return 0;
        }

        var spec = ScheduleSpec.Parse(when);
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("cannot tell what executable to schedule");
        if (!scheduler.Create(id, spec, exe, Path.GetFullPath(library.Root), out var detail))
        {
            Console.Error.WriteLine($"could not schedule: {detail}");
            return 1;
        }

        library.UpdateIndex(index => index.Schedules[id] = spec.Describe());
        // Made a moment ago: its most recent due time is the next occurrence, not a run that did not happen, and the
        // window must not tell the person about a run they scheduled a second ago.
        if (Dastur.Core.Schedules.MissedRun.MostRecentDue(spec, DateTime.Now) is { } made)
        {
            try { Dastur.Core.Schedules.MissedRunStore.Load().Record(id, made); } catch { }
        }
        Console.WriteLine($"{id}: {detail}");
        return 0;
    }

    private static int Schedules(string[] args)
    {
        var library = Library(args);
        var index = library.ReadIndex();
        if (index.Schedules.Count == 0)
        {
            Console.WriteLine("nothing is scheduled");
            return 0;
        }

        foreach (var (id, when) in index.Schedules.OrderBy(kv => kv.Key))
            Console.WriteLine($"{id,-32} {when}");
        return 0;
    }
}
