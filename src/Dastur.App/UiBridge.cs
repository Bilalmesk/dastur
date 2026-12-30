using Dastur.Core.History;
using Dastur.Core.Library;
using Dastur.Core.Model;

namespace Dastur.App;

/// <summary>
/// The one place the window and the engine meet. The page asks for the state; this reads the library and the
/// history and answers with plain JSON. Nothing here decides anything about a skill: it reports what is on disk.
/// </summary>
public sealed class UiBridge
{
    private readonly SkillLibrary _library;
    private readonly SkillHistory _history;

    /// <summary>How many runs a card's own history keeps in hand: it draws the last one and lists three.</summary>
    private const int RecentForCard = 3;

    /// <summary>
    /// How many runs the window is given. A person scrolls a handful of runs, not a year of them, and every run the
    /// window is handed is drawn into the page on every redraw. What is left out is still on disk, and `dastur history`
    /// shows it. The number was already 50 before this - what changed is that the 50 are now read and parsed, instead of
    /// every run of every skill being parsed so that 50 of them could be kept.
    /// </summary>
    private const int RecentForActivity = 50;

    /// <summary>The state is written in camelCase because the page is JavaScript and reads it by those names.</summary>
    private static readonly System.Text.Json.JsonSerializerOptions CamelCase =
        new() { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };

    /// <summary>
    /// Why a skill's hotkey could not be registered, if it could not. Keyed by skill id.
    ///
    /// Settable, and the bridge is never rebuilt to change it: a new bridge is a bridge with nothing of the old one on
    /// it, and everything the window had already told it - the sentence about a moved library, the fact that the folder a
    /// person named is not there - was thrown away the first time the hotkeys were registered. Two features were dead
    /// for exactly that reason and both looked like a page that ignored its state.
    /// </summary>
    public IReadOnlyDictionary<string, string> HotkeyProblems { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// A run that was asked for and did not happen, keyed by skill id: when it was asked for and what the app said.
    ///
    /// A refused run leaves no history record, so without this the panel shows the run before it - a skill that looks
    /// like it worked when it never started, which is the same shape as a card that says "nothing checked" beside a
    /// count of checks. It is cleared the moment that skill does run, because the next run's record is the answer.
    /// </summary>
    public IReadOnlyDictionary<string, (string At, string Reason)> Refused { get; set; } = new Dictionary<string, (string At, string Reason)>();

    /// <summary>When a scheduled skill next runs, as the system scheduler reports it. Keyed by skill id.</summary>
    public IReadOnlyDictionary<string, string> ScheduleNext { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// When the next run is, as a machine-readable instant rather than as a sentence. The sentence was built here in
    /// English and in this machine's date format, so an Arabic window showed "next 12/28/2026 09:15:00" inside an Arabic
    /// line. The window says it in its own words now, from this.
    /// </summary>
    public IReadOnlyDictionary<string, string> ScheduleNextAt { get; set; } = new Dictionary<string, string>();

    /// <summary>Whether the app is watching for a task worth suggesting. Off unless the person turned it on.</summary>
    public bool Observing { get; set; }

    /// <summary>One sentence about this library, or empty. Set when the window opens, before the page asks for state.</summary>
    public string LibraryNote { get; set; } = "";

    /// <summary>Whether the folder a person named is not there, and which one. The page says so in the app's own face.</summary>
    public bool LibraryMissing { get; set; }

    public string LibraryMissingPath { get; set; } = "";

    /// <summary>
    /// The newest release the app has heard about, or nothing. A function, because the answer arrives after the window
    /// is open and the bridge is rebuilt whenever the hotkeys or the schedule change.
    /// </summary>
    public Func<Dastur.Core.Updates.Release?>? LatestRelease { get; set; }

    /// <summary>
    /// What this build is, as the page shows it. Read from the assembly rather than typed in two places: a version that
    /// says 0.1.0 in the installer and 0.2.0 in the window is a version nobody can talk about.
    /// </summary>
    public static string Running { get; } =
        (System.Windows.Forms.Application.ProductVersion ?? "0.0.0").Split('+')[0].Trim();

    /// <summary>The suggestions waiting for an answer. A function, because they arrive while the window is open.</summary>
    public Func<IReadOnlyList<Dastur.Core.Learning.SkillProposal>>? PendingProposals { get; set; }

    public UiBridge(SkillLibrary library,
        IReadOnlyDictionary<string, string>? hotkeyProblems = null,
        IReadOnlyDictionary<string, string>? scheduleNext = null)
    {
        _library = library;
        _history = new SkillHistory(Path.Combine(library.Root, "history"));
        HotkeyProblems = hotkeyProblems ?? new Dictionary<string, string>();
        ScheduleNext = scheduleNext ?? new Dictionary<string, string>();
    }

    public string State()
    {
        var index = _library.ReadIndex();
        var skills = new List<object>();

        foreach (var skill in _library.List())
        {
            // Only the last few: the card and the panel show three, and parsing a year of runs to take three of them is
            // what made the window slow on a library that had been used for a while.
            var runs = _history.Last(skill.Id, RecentForCard);
            var last = runs.LastOrDefault();
            // The index maps a chord to a skill id, not the other way round: reading it the other way is why a skill
            // with a hotkey showed none on its row.
            var hotkey = index.Hotkeys.FirstOrDefault(kv => kv.Value == skill.Id).Key;
            index.Schedules.TryGetValue(skill.Id, out var schedule);

            skills.Add(new
            {
                id = skill.Id,
                name = skill.Name,
                steps = skill.Steps.Count,
                assertions = skill.Assertions.Count,
                // Where the skill came from: asked for in words, watched while the person worked, or taught. The window
                // does not draw it yet, but it is part of what a skill is, and a check that asks the window whether the
                // thing it just kept came from the Ask view needs the window to have an answer at all - the first version
                // of this projection left it out and the check read an empty string, which looks exactly like a skill
                // whose origin was never written.
                origin = skill.Origin ?? "",
                asked = skill.Asked ?? "",
                hotkey,
                hotkeyProblem = HotkeyProblems.TryGetValue(skill.Id, out var problem) ? problem : "",
                schedule,
                scheduleNext = ScheduleNext.TryGetValue(skill.Id, out var next) ? next : "",
                scheduleNextAt = ScheduleNextAt.TryGetValue(skill.Id, out var nextAt) ? nextAt : "",
                // Whether this skill has ever run, so the panel can tell "nothing decided yet" from "nothing needed
                // deciding": a skill that has run with no decisions is a skill whose steps all did what they say.
                hasRun = last is not null,
                // Whether the last run got as far as a step. A failure that happened before the first step is not a run
                // whose steps did what the skill says, and the panel says nothing about decisions for it.
                stepsRan = last?.Steps.Count ?? 0,
                status = StatusOf(last),
                statusText = StatusText(last),
                lastRun = last is null ? "" : When(last.StartedAt),
                lastRunAt = last?.StartedAt.ToString("o") ?? "",
                // Which run the card is showing, so a check can tell "the shelf caught up" from "the same numbers
                // came up twice". Two runs of 262 ms with "just now" on both read as no change at all.
                lastRunId = last?.RunId ?? "",
                ms = last?.TotalMs ?? 0,
                trigger = last?.Trigger ?? "",
                reason = last?.Reason ?? "",
                // The token the window can say in its own language, with the sentence above as the fallback for a record
                // written before tokens existed.
                reasonCode = last?.ReasonCode ?? "",
                reasonArgs = last?.ReasonInfo,
                failedAt = last?.FailedAt ?? "",
                // The run that did not happen, if the last thing asked of this skill was refused. The panel says it
                // instead of showing the run before it as though it were this one.
                refusedAt = Refused.TryGetValue(skill.Id, out var refused) ? refused.At : "",
                refusedReason = Refused.TryGetValue(skill.Id, out var refusedWhy) ? refusedWhy.Reason : "",
                // Which step stopped it, so the panel can mark that one and show what it was called with. Read from the
                // record's own steps rather than a separate field, so there is one source and it cannot disagree.
                failedStep = last?.Steps.LastOrDefault(r => !r.Ok) is { } badStep ? badStep.Index + 1 : 0,
                // What each step of the last run cost. A card shows the run's total, and a total on its own cannot
                // tell a person whether Dastur was slow or the thing it opened was: the step list can.
                stepDetail = skill.Steps.Select(s => new
                {
                    index = s.Index + 1,
                    // The plain line is what a person reads; the exact one sits under it for whoever needs it.
                    plain = s.Plainly(),
                    // The same step as fields, so the window can say it in the language it is in rather than showing an
                    // English sentence inside an Arabic card. `plain` stays for anything that has no shape.
                    shape = s.Shape(),
                    text = s.Describe(),
                    // A token, not a sentence: the page says it in the language the window is in. The English sentence
                    // used to be built here and printed there, which is how "repaired by the healer" ended up in the
                    // middle of an Arabic panel with its Arabic already sitting in the table, unused.
                    // A token, or the sentence a skill recorded before tokens existed still carries: the page looks a
                    // token up in its table and shows anything it does not know as it is, so an old skill is not worse off.
                    note = s.NoteCode is { Length: > 0 }
                        ? s.NoteCode
                        : s.Destructive ? "changes" : s.Healed is { Count: > 0 } ? "repaired" : s.Note ?? "",
                    state = s.Healed is { Count: > 0 } ? "heal" : "ok",
                    // Zero for a step the last run never reached, and the page draws nothing for it.
                    ms = RunTiming.ByStep(last).TryGetValue(s.Index, out var ms) ? ms : 0,
                    // What the step was called with at that moment: the control it actually resolved and the value it
                    // used. The step's own description says what was asked for; this says what was answered, which is
                    // the only way a person can see that it went to the wrong place and fix that step.
                    found = FoundFields(last, s.Index),
                    used = UsedSaid(last, s.Index),
                    // A value typed into a field that takes a secret is never written down, so the panel says how much
                    // was typed instead. Same rule as the ask list, from the same fact on the record.
                    usedSecret = StepRecordOf(last, s.Index)?.UsedSecret ?? false,
                    usedChars = StepRecordOf(last, s.Index)?.UsedChars ?? 0,
                    // Whether this step kept a picture, so the panel can offer it without asking for every one of them.
                    // The file has to still be there: a history that came back out of an archive points at the pictures
                    // of the machine it was written on, and a button that opens nothing is worse than no button.
                    picture = last?.Steps.FirstOrDefault(r => r.Index == s.Index)?.Evidence is { Length: > 0 } shot
                              && File.Exists(shot),
                    resolution = StepRecordOf(last, s.Index)?.Resolution ?? "not-recorded",
                }),
                healedSteps = skill.Steps.Where(s => s.Healed is { Count: > 0 }).Select(s => s.Index + 1),

                // How the last run decided each step, with the sentence that explains it. This is the one thing no
                // other automation tool can show a person afterwards.
                decisions = (last?.Decisions ?? new List<Dastur.Core.Policy.StepDecision>()).Select(d => new
                {
                    step = d.StepIndex + 1,
                    rule = d.Rule,
                    confidence = d.Confidence,
                    reason = d.Reason,
                    // The same explanation as fields, for a window that is not in English. Old run records have no
                    // shape, and the page falls back to the sentence above - an old run still explains itself.
                    why = d.Why,
                    learned = d.Learned,
                }),

                // What the policy worked out on a screen it did not recognise, so the same screen is never asked twice.
                learned = (skill.Learned ?? new List<LearnedTarget>()).Select(l => new
                {
                    step = l.StepIndex + 1,
                    why = l.Why,
                    consultant = l.Consultant,
                    confidence = l.Confidence,
                }),
                assertionText = skill.Assertions.Select(a => a.Describe()),
                // And the same assertions as fields, for a window that says them in its own language.
                assertionShapes = skill.Assertions.Select(a => a.Shape()),
                history = runs.TakeLast(3).Reverse().Select(r => new
                {
                    at = When(r.StartedAt),
                    atIso = r.StartedAt.ToString("o"),
                    status = StatusOf(r),
                    text = StatusText(r),
                    ms = r.TotalMs,
                }),
            });
        }

        // Everything that has run, newest first, across every skill: the window's answer to "what did it do today".
        var allRuns = _library.List()
            .SelectMany(skill => _history.Last(skill.Id, RecentForActivity).Select(run => new { Skill = skill, Run = run }))
            .OrderByDescending(x => x.Run.StartedAt)
            .Take(RecentForActivity)
            .Select(x => new
            {
                at = When(x.Run.StartedAt),
                atIso = x.Run.StartedAt.ToString("o"),
                skillId = x.Skill.Id,
                skillName = string.IsNullOrWhiteSpace(x.Run.SkillName) ? x.Skill.Name : x.Run.SkillName,
                status = StatusOf(x.Run),
                text = StatusText(x.Run),
                ms = x.Run.TotalMs,
                trigger = string.IsNullOrWhiteSpace(x.Run.Trigger) ? "manual" : x.Run.Trigger,
                reason = x.Run.Reason ?? "",
                reasonCode = x.Run.ReasonCode ?? "",
                reasonArgs = x.Run.ReasonInfo,
                failedAt = x.Run.FailedAt ?? "",
                // The steps, with the sentence that says why each click went where it went. A verdict a person cannot
                // open is a verdict they cannot act on: "Failed" with no step leaves them with nothing to change.
                steps = x.Run.Steps.Select(s => new
                {
                    n = s.Index + 1,
                    name = s.Step,
                    ok = s.Ok,
                    ms = s.ElapsedMs,
                    why = x.Run.Decisions.FirstOrDefault(d => d.StepIndex == s.Index)?.Reason ?? "",
                }).ToList(),
            })
            .ToList();

        // The model a person typed into the window, so the fields can show it back and Ask can say whether it is set up.
        var model = Dastur.Core.Store.ModelSettings.Load(_library.Root);

        // camelCase, and it matters: the anonymous objects below are written in camelCase by hand, but a record's own
        // properties are PascalCase - so a step's shape arrived in the page as {Kind, Program, ...}, the page read
        // shape.kind, found nothing, and fell back to the engine's English sentence. The installed check in an Arabic
        // window is what caught it (bad:5:open notepad); the preview could not, because the preview's shapes are
        // hand-written camelCase in the page itself.
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            library = Path.GetFullPath(_library.Root),
            libraryMissing = LibraryMissing,
            libraryMissingPath = LibraryMissingPath,
            // One line about this library, when there is something a person would otherwise have to guess: it has no
            // settings of its own and the last library opened was somewhere else. Empty the rest of the time, so a
            // first run reads as a first run.
            libraryNote = LibraryNote,
            model = new { url = model.Endpoint, name = model.Model, configured = model.IsConfigured },
            // Watching is a choice a person makes and can see the state of: a switch that says "on" while nothing is
            // listening is worse than no switch.
            observing = Observing,
            evidence = model.Evidence,
            // Only when it is newer: a line about an update that does not exist is noise, and a person who is up to date
            // should never be told anything at all.
            version = Running,
            update = LatestRelease?.Invoke() is { } release && Dastur.Core.Updates.UpdateCheck.IsNewer(release.Version, Running)
                ? new { version = release.Version, download = release.Download, running = Running, notes = release.Notes }
                : null,
            proposals = (PendingProposals?.Invoke() ?? Array.Empty<Dastur.Core.Learning.SkillProposal>())
                .Select(p => new { id = p.Id, name = p.Skill.Name, why = p.Why, seen = p.Seen, steps = p.Skill.Steps.Count, refines = p.RefinesSkillId ?? "" })
                .ToList(),
            skills,
            // The newest runs, and how many there are in all: a list that stops is not a list that ended, and the number
            // is what lets the window say which it is showing. It costs a line count, not a parse.
            runs = allRuns,
        }, CamelCase);
    }

    private static string StatusOf(RunRecord? run)
    {
        if (run is null) return "never";
        // Before healing, and before verified: a run that cannot say the work happened cannot say it was healed either.
        if (string.Equals(run.Status, "unverified", StringComparison.OrdinalIgnoreCase)) return "unverified";
        if (run.Healed || string.Equals(run.Status, "verified-healed", StringComparison.OrdinalIgnoreCase)) return "healed";
        return run.Status.ToLowerInvariant() switch
        {
            "verified" => "verified",
            "paused" => "paused",
            "unverified" => "unverified",
            _ => "failed",
        };
    }

    private static string StatusText(RunRecord? run)
    {
        if (run is null) return "Not run yet";
        return StatusOf(run) switch
        {
            "healed" => "Verified, healed",
            "verified" => "Verified",
            // Not a failure and not a pass: the steps were done and nothing could tell whether they worked.
            "unverified" => "Ran, nothing checked",
            "paused" => "Paused for you",
            _ => string.IsNullOrEmpty(run.FailedAt) ? "Failed" : "Failed at " + run.FailedAt,
        };
    }

    private static string When(DateTimeOffset at)
    {
        var local = at.ToLocalTime();
        var age = DateTimeOffset.Now - local;
        if (age.TotalMinutes < 1) return "just now";
        if (age.TotalMinutes < 60) return $"{Math.Round(age.TotalMinutes)} minutes ago";
        if (local.Date == DateTimeOffset.Now.Date) return "today, " + local.ToString("HH:mm");
        if (local.Date == DateTimeOffset.Now.Date.AddDays(-1)) return "yesterday, " + local.ToString("HH:mm");
        return local.ToString("ddd, HH:mm");
    }
    
    /// <summary>The step's own record from the last run, or null when that run never reached it.</summary>
    private static Dastur.Core.History.StepRecord? StepRecordOf(Dastur.Core.History.RunRecord? run, int index) =>
        run?.Steps.FirstOrDefault(r => r.Index == index);

    /// <summary>
    /// What the step found, in the words a person can check: the control's name, type and program, and where it was.
    /// A step that looked and found nothing says that, because an empty line cannot tell "nothing matched" from
    /// "nothing was recorded".
    /// </summary>
    private static object? FoundFields(Dastur.Core.History.RunRecord? run, int index)
    {
        var record = StepRecordOf(run, index);
        if (record is null) return null;
        if (record.Resolution == "no-control-matched") return new { missing = true };
        var target = record.Found;
        if (target is null) return null;
        // The parts, not a sentence: the name, the type, the program and the geometry are the literals, and the words
        // around them belong to the window's language. "in" and "at" used to be glued on here.
        return new
        {
            name = target.Name ?? "",
            type = target.ControlType ?? "",
            program = target.Process ?? "",
            // The position and the size are two facts, because the words between them belong to the window's language:
            // Arabic says "at 164,207, size 752x437" and English says "164,207 752x437". They used to arrive glued.
            at = target.LastBounds is { } place ? $"{place.X},{place.Y}" : "",
            size = target.LastBounds is { } area ? $"{area.Width}\u00D7{area.Height}" : "",
        };
    }

    /// <summary>What the step typed or pressed, as it was used.</summary>
    private static string UsedSaid(Dastur.Core.History.RunRecord? run, int index)
    {
        var used = StepRecordOf(run, index)?.Used;
        if (string.IsNullOrEmpty(used)) return "";
        return used.Length <= 120 ? used : used[..120] + "...";
    }

}
