using System.Text.Json;
using System.Text.Json.Serialization;
using Dastur.Core.Healing;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Replay;

namespace Dastur.Core.History;

public sealed class StepRecord
{
    public int Index { get; set; }
    public string Kind { get; set; } = "";
    public string Step { get; set; } = "";
    public bool Ok { get; set; }
    public long ElapsedMs { get; set; }
    public string? Detail { get; set; }
    /// <summary>Where the screenshot for this step is, when evidence was captured.</summary>
    public string? Evidence { get; set; }

    /// <summary>The control this step resolved at the moment it ran, and what it used: the two things a person needs
    /// to compare against the step's own description before deciding it went to the wrong place.</summary>
    public ElementTarget? Found { get; set; }
    public string? Used { get; set; }

    /// <summary>
    /// Whether what this step typed was a secret, and so was never written down. The count is kept: "typed nothing" and
    /// "typed nine characters" are different diagnoses of the same wrong field.
    /// </summary>
    public bool UsedSecret { get; set; }
    public int UsedChars { get; set; }
    public string Resolution { get; set; } = "not-a-control-step";
}

public sealed class RunRecord
{
    public string RunId { get; set; } = "";
    public string SkillId { get; set; } = "";
    public string SkillName { get; set; } = "";
    public string Machine { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }
    public long TotalMs { get; set; }
    /// <summary>verified, verified-healed, failed or paused. A healed run is never recorded as a clean one.</summary>
    public string Status { get; set; } = "";
    public bool Healed { get; set; }
    /// <summary>Ended by the ceiling rather than by a step failing. The reason says what it was on.</summary>
    public bool TimedOut { get; set; }
    /// <summary>manual, hotkey or schedule. A run on a schedule says so rather than looking like a person did it.</summary>
    public string Trigger { get; set; } = "manual";
    public string? FailedAt { get; set; }
    public string? Reason { get; set; }

    /// <summary>
    /// The same reason as a token, so the window can say it in the language it is in. Absent on every record written
    /// before tokens existed, which is why the sentence above is still what the window falls back to.
    /// </summary>
    public string? ReasonCode { get; set; }

    /// <summary>What the failure needs in order to be said in the window's language: our numbers, the target's words.</summary>
    public Dastur.Core.Replay.FailureReason? ReasonInfo { get; set; }
    public List<StepRecord> Steps { get; set; } = new();
    public List<AssertionOutcome> Assertions { get; set; } = new();
    public List<HealRecord> Healing { get; set; } = new();

    /// <summary>
    /// How every step was decided: which rule of the table, how sure it was, and the sentence explaining it. This is
    /// what lets a person read a run afterwards and see why it clicked where it clicked.
    /// </summary>
    public List<Policy.StepDecision> Decisions { get; set; } = new();

    /// <summary>What the policy learned from a consultant during the run, ready to be read months later.</summary>
    public List<LearnedTarget> Learned { get; set; } = new();

    /// <summary>The values written for generative slots, and which model wrote them.</summary>
    public List<string> SlotsFilled { get; set; } = new();

    /// <summary>How many times the run asked a model anything. Zero on a replay that needed no help.</summary>
    public int ModelCalls { get; set; }
}

/// <summary>
/// Append-only run history, one JSONL file per skill. Append-only because a history a program can rewrite
/// is not evidence.
/// </summary>
public sealed class SkillHistory
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly string _root;

    /// <summary>
    /// How many runs of one skill are kept. A skill on a schedule every ten minutes writes a hundred and forty a day, and
    /// the window reads every run of every skill each time it redraws - so an unbounded file is a program that gets slower
    /// every day somebody uses it, and one that eventually cannot be read at all.
    /// </summary>
    public const int KeepRuns = 500;

    /// <summary>
    /// The file is rewritten only once it has grown well past the bound. Pruning on every append would rewrite the whole
    /// history on every run, which is the cost this is meant to avoid.
    /// </summary>
    private const int PruneAt = KeepRuns + 100;


    /// <summary>Where a run's pictures live. Only folders directly under it are ever removed, and only for a run that
    /// was just dropped from the history.</summary>
    private readonly string? _evidenceRoot;

    /// <summary>How many lines were dropped because they did not parse, so a person can be told their history lost
    /// something rather than being shown a short history that looks complete.</summary>
    public int Skipped { get; private set; }

    /// <summary>
    /// The library the history belongs to, which is the folder this one sits in. The history is appended to on every
    /// run and rewritten when it grows past what it keeps, and both of those happen under that library's lock: an
    /// append that lands between another process's read and its rewrite is a run that disappears from the record.
    /// </summary>
    private readonly string _lockRoot;

    public SkillHistory(string root, string? evidenceRoot = null)
    {
        _root = root;
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)));
        _evidenceRoot = evidenceRoot ?? (parent is null ? null : Path.Combine(parent, "runs"));
        _lockRoot = string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))), "history",
            StringComparison.OrdinalIgnoreCase) && parent is not null
            ? parent
            : root;
    }

    public string FileFor(string skillId) => Path.Combine(_root, Safe(skillId) + ".jsonl");

    public RunRecord Append(Skill skill, RunResult result, DateTimeOffset startedAt, string machine,
        IReadOnlyDictionary<int, string>? evidence = null, string? runId = null, string trigger = "manual")
    {
        var record = new RunRecord
        {
            RunId = runId ?? $"{startedAt:yyyyMMddTHHmmss}-{skill.Id}",
            SkillId = skill.Id,
            SkillName = skill.Name,
            Machine = machine,
            StartedAt = startedAt,
            TotalMs = result.TotalMs,
            Status = result.Status,
            Healed = result.Healed,
            TimedOut = result.TimedOut,
            Trigger = trigger,
            FailedAt = result.FailedAt,
            Reason = result.Reason,
            ReasonCode = result.ReasonCode,
            ReasonInfo = result.ReasonInfo,
            Steps = result.Steps.Select(s => new StepRecord
            {
                Index = s.Index,
                Kind = s.Step.Split(' ').FirstOrDefault() ?? "",
                Step = s.Step,
                Ok = s.Ok,
                ElapsedMs = s.ElapsedMs,
                Detail = s.Detail,
                Evidence = evidence is not null && evidence.TryGetValue(s.Index, out var path) ? path : null,
                Found = s.Found,
                Used = s.Used,
                UsedSecret = s.UsedSecret,
                UsedChars = s.UsedChars,
                Resolution = s.Resolution,
            }).ToList(),
            Assertions = result.Assertions,
            Healing = result.Healing,
            Decisions = result.Decisions,
            Learned = result.Learned,
            SlotsFilled = result.SlotsFilled,
            ModelCalls = result.ModelCalls,
        };

        // Append and prune under one hold of the library's lock: the prune rewrites the whole file, so an append from
        // another process landing inside it is taken away by the rewrite, and a run that never happened is worse than
        // a run recorded late.
        using var _ = LibraryLock.Enter(_lockRoot);
        Directory.CreateDirectory(_root);
        File.AppendAllText(FileFor(skill.Id), JsonSerializer.Serialize(record, Options) + Environment.NewLine);
        Prune(skill.Id);
        return record;
    }

    /// <summary>
    /// Keeps the newest <see cref="KeepRuns"/> runs of a skill and takes the pictures of the ones it drops. A history is
    /// for the recent past: what a person needs is the run that just happened and the few before it, not every run since
    /// the skill was taught.
    /// </summary>
    private void Prune(string skillId)
    {
        var path = FileFor(skillId);
        string[] lines;
        try { lines = File.ReadAllLines(path); } catch { return; }
        if (lines.Length <= PruneAt) return;

        var drop = lines.Take(lines.Length - KeepRuns).ToList();
        var keep = lines.Skip(lines.Length - KeepRuns).ToList();
        var temp = path + ".tmp";
        try
        {
            File.WriteAllLines(temp, keep);
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            // A history that cannot be rewritten is left as it was: losing the old runs is not worth losing the new one.
            try { File.Delete(temp); } catch { }
            return;
        }

        // Only after the file is safely rewritten: the pictures of runs nobody can read about any more.
        foreach (var line in drop) DeleteEvidence(RunIdIn(line));
    }

    private static string? RunIdIn(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<RunRecord>(line, Options)?.RunId;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Removes one run's folder of pictures. Nothing outside the evidence folder is ever touched, and a run id that
    /// could point somewhere else is refused: this deletes files, so it does not take an id's word for it.
    /// </summary>
    private void DeleteEvidence(string? runId)
    {
        if (string.IsNullOrWhiteSpace(runId) || _evidenceRoot is null) return;
        if (runId.IndexOfAny(new[] { '/', '\\' }) >= 0 || runId.Contains("..")) return;

        var root = Path.GetFullPath(_evidenceRoot);
        var dir = Path.GetFullPath(Path.Combine(root, runId));
        if (!dir.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;
        if (!Directory.Exists(dir)) return;
        try { Directory.Delete(dir, recursive: true); } catch { }
    }

    public IReadOnlyList<RunRecord> Read(string skillId)
    {
        var path = FileFor(skillId);
        if (!File.Exists(path)) return Array.Empty<RunRecord>();
        return Parse(File.ReadAllLines(path));
    }

    /// <summary>
    /// Reads a history file, dropping a line that does not parse instead of failing the whole read. A run that was cut
    /// off mid-write - the machine lost power, the disk filled - used to take the entire history with it, and with it the
    /// window: every skill's card and the panel are drawn from this. One unreadable line costs that run, not the rest.
    /// </summary>
    private List<RunRecord> Parse(IEnumerable<string> lines)
    {
        var runs = new List<RunRecord>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                var run = JsonSerializer.Deserialize<RunRecord>(line, Options);
                if (run is null) { Skipped++; continue; }
                runs.Add(run);
            }
            catch (JsonException)
            {
                Skipped++;
            }
        }
        return runs;
    }

    /// <summary>
    /// The newest <paramref name="count"/> runs of a skill, parsing only those. The window needs the last run of every
    /// skill on every redraw; reading and parsing the whole history to take the last line of it is the cost that made a
    /// library with a year of runs slow.
    /// </summary>
    public IReadOnlyList<RunRecord> Last(string skillId, int count)
    {
        if (count <= 0) return Array.Empty<RunRecord>();
        var path = FileFor(skillId);
        if (!File.Exists(path)) return Array.Empty<RunRecord>();

        string[] lines;
        try { lines = File.ReadAllLines(path); }
        catch { return Array.Empty<RunRecord>(); }

        var tail = lines.Where(line => !string.IsNullOrWhiteSpace(line)).TakeLast(count);
        return Parse(tail);
    }

    /// <summary>The newest runs across every skill, parsing only what it returns.</summary>
    public IReadOnlyList<RunRecord> Recent(int count)
    {
        if (count <= 0 || !Directory.Exists(_root)) return Array.Empty<RunRecord>();
        var runs = new List<RunRecord>();
        foreach (var file in Directory.GetFiles(_root, "*.jsonl"))
        {
            string[] lines;
            try { lines = File.ReadAllLines(file); }
            catch { continue; }
            runs.AddRange(Parse(lines.Where(line => !string.IsNullOrWhiteSpace(line)).TakeLast(count)));
        }
        return runs.OrderByDescending(r => r.StartedAt).Take(count).ToList();
    }

    /// <summary>
    /// How many records were written, without parsing one of them: a line count is enough to say "the newest 100 of
    /// 4,000" without reading four thousand records. A damaged line counts, because it was written - it just cannot be
    /// read, and <see cref="Skipped"/> is where that shows.
    /// </summary>
    public int Count()
    {
        if (!Directory.Exists(_root)) return 0;
        var total = 0;
        foreach (var file in Directory.GetFiles(_root, "*.jsonl"))
        {
            try
            {
                foreach (var line in File.ReadLines(file))
                    if (!string.IsNullOrWhiteSpace(line)) total++;
            }
            catch { }
        }
        return total;
    }

    public IReadOnlyList<RunRecord> ReadAll()
    {
        if (!Directory.Exists(_root)) return Array.Empty<RunRecord>();
        var lines = Directory.GetFiles(_root, "*.jsonl")
            .SelectMany(f =>
            {
                try { return File.ReadAllLines(f); }
                catch { return Array.Empty<string>(); }
            });
        return Parse(lines).OrderByDescending(r => r.StartedAt).ToList();
    }

    private static string Safe(string id)
    {
        var chars = id.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray();
        return new string(chars);
    }
}
