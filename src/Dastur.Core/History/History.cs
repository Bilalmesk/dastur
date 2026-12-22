using System.Text.Json;
using System.Text.Json.Serialization;
using Dastur.Core.Healing;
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

    public SkillHistory(string root) => _root = root;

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
                Resolution = s.Resolution,
            }).ToList(),
            Assertions = result.Assertions,
            Healing = result.Healing,
            Decisions = result.Decisions,
            Learned = result.Learned,
            SlotsFilled = result.SlotsFilled,
        };

        Directory.CreateDirectory(_root);
        File.AppendAllText(FileFor(skill.Id), JsonSerializer.Serialize(record, Options) + Environment.NewLine);
        return record;
    }

    public IReadOnlyList<RunRecord> Read(string skillId)
    {
        var path = FileFor(skillId);
        if (!File.Exists(path)) return Array.Empty<RunRecord>();
        return File.ReadAllLines(path)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonSerializer.Deserialize<RunRecord>(line, Options))
            .Where(r => r is not null)
            .Select(r => r!)
            .ToList();
    }

    public IReadOnlyList<RunRecord> ReadAll()
    {
        if (!Directory.Exists(_root)) return Array.Empty<RunRecord>();
        return Directory.GetFiles(_root, "*.jsonl")
            .SelectMany(f => File.ReadAllLines(f))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonSerializer.Deserialize<RunRecord>(line, Options))
            .Where(r => r is not null)
            .Select(r => r!)
            .OrderByDescending(r => r.StartedAt)
            .ToList();
    }

    private static string Safe(string id)
    {
        var chars = id.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray();
        return new string(chars);
    }
}
