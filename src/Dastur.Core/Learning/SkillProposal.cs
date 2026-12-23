using System.Text.Json;
using System.Text.Json.Serialization;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Store;

namespace Dastur.Core.Learning;

public enum ProposalState
{
    Pending,
    Accepted,
    Dismissed,
}

/// <summary>
/// A skill the app is suggesting, not one it made. The skill inside is a real, compiled skill that replays and
/// checks itself; nothing about it becomes part of the library until the person says yes.
/// </summary>
public sealed class SkillProposal
{
    public string Id { get; set; } = "";
    public string Signature { get; set; } = "";
    public int Seen { get; set; }
    /// <summary>One sentence, in plain words, for the card the person reads.</summary>
    public string Why { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public ProposalState State { get; set; } = ProposalState.Pending;
    /// <summary>Set when this repeat is a task the library already has: accepting it updates that skill.</summary>
    public string? RefinesSkillId { get; set; }
    public Skill Skill { get; set; } = new();

    public string Describe() => RefinesSkillId is null
        ? $"{Skill.Name} - {Why}"
        : $"{Skill.Name} - {Why} (updates an existing skill)";
}

/// <summary>Turns what was observed into something that can actually be run again.</summary>
public static class ProposalBuilder
{
    public static SkillProposal Build(RepetitionPattern pattern, IEnumerable<Skill>? existing = null, string? name = null)
    {
        var library = existing?.ToList() ?? new List<Skill>();
        var refines = library.FirstOrDefault(s => RepetitionDetector.ShapeOfSkill(s) == pattern.Signature);

        var skill = new SkillCompiler().Compile(pattern.Representative, new CompileOptions
        {
            Name = name ?? SuggestName(pattern),
            Parameters = pattern.Parameters,
        });

        // A suggestion that cannot tell success from a blank screen is not a skill, it is a guess.
        var problems = SkillStore.Validate(skill);
        if (problems.Count > 0)
            throw new InvalidOperationException(
                "this repeat cannot be turned into a skill that checks itself: " + string.Join("; ", problems));

        // Where it came from, kept on the skill: a person looking at their shelf should be able to tell a skill they
        // taught by hand from one the app noticed them repeating.
        skill.Origin = "observed";

        var id = skill.Id;
        for (var n = 2; library.Any(s => s.Id == id); n++) id = skill.Id + "-" + n;
        skill.Id = id;

        var app = AppOf(skill);
        var why = $"you did this {pattern.Seen} times" + (string.IsNullOrEmpty(app) ? "" : " in " + app);
        if (pattern.Parameters.Count > 0)
            why += ", and only " + string.Join(", ", pattern.Parameters.Select(p => p.Name)) + " changed";

        return new SkillProposal
        {
            Id = id,
            Signature = pattern.Signature,
            Seen = pattern.Seen,
            Why = why,
            CreatedAt = DateTimeOffset.UtcNow,
            State = ProposalState.Pending,
            RefinesSkillId = refines?.Id,
            Skill = skill,
        };
    }

    /// <summary>"Save in notepad" rather than "skill-1": the person has to recognise their own work in the name.</summary>
    internal static string SuggestName(RepetitionPattern pattern)
    {
        var events = pattern.Representative.Events.OrderBy(e => e.TsMs).ToList();
        var app = events.FirstOrDefault(e => e.Kind == EventKind.Launch)?.Process ?? "";
        app = System.IO.Path.GetFileNameWithoutExtension(app);

        var action = events.LastOrDefault(e => e.Kind == EventKind.Click && e.Element is not null)?.Element?.Name
                     ?? events.LastOrDefault(e => e.Element is not null)?.Element?.Name
                     ?? "task";

        return string.IsNullOrEmpty(app) ? action : action + " in " + app;
    }

    private static string AppOf(Skill skill)
    {
        var launch = skill.Steps.FirstOrDefault(s => s.Kind == StepKind.Launch)?.Text;
        return string.IsNullOrEmpty(launch) ? "" : System.IO.Path.GetFileNameWithoutExtension(launch);
    }
}

/// <summary>
/// The pending suggestions on this machine. One file each, so a person can read them, and nothing is written
/// anywhere but this folder.
/// </summary>
public sealed class ProposalStore
{
    private readonly string _dir;

    public ProposalStore(string dir) => _dir = dir;

    public string Directory => _dir;

    private string PathFor(string id) => Path.Combine(_dir, id + ".json");

    public IReadOnlyList<SkillProposal> All()
    {
        if (!System.IO.Directory.Exists(_dir)) return Array.Empty<SkillProposal>();
        return System.IO.Directory.EnumerateFiles(_dir, "*.json")
            .Select(f => JsonSerializer.Deserialize<SkillProposal>(File.ReadAllText(f), SkillStore.Options))
            .Where(p => p is not null)
            .Select(p => p!)
            .OrderByDescending(p => p.CreatedAt)
            .ToList();
    }

    public IReadOnlyList<SkillProposal> Pending() => All().Where(p => p.State == ProposalState.Pending).ToList();

    public string Save(SkillProposal proposal)
    {
        System.IO.Directory.CreateDirectory(_dir);
        var path = PathFor(proposal.Id);
        Dastur.Core.Store.AtomicFile.Write(path, JsonSerializer.Serialize(proposal, SkillStore.Options));
        return path;
    }

    public SkillProposal? Load(string id)
    {
        var path = PathFor(id);
        return File.Exists(path)
            ? JsonSerializer.Deserialize<SkillProposal>(File.ReadAllText(path), SkillStore.Options)
            : null;
    }

    public SkillProposal Dismiss(string id)
    {
        var proposal = Load(id) ?? throw new InvalidOperationException($"no suggestion {id}");
        proposal.State = ProposalState.Dismissed;
        Save(proposal);
        return proposal;
    }

    /// <summary>
    /// Turns a suggestion into a skill in the library. When it refines an existing skill the existing id is kept,
    /// so that skill's hotkey and schedule still point at it.
    /// </summary>
    public Skill Accept(string id, SkillLibrary library)
    {
        var proposal = Load(id) ?? throw new InvalidOperationException($"no suggestion {id}");
        var skill = proposal.Skill;

        if (proposal.RefinesSkillId is { } target)
        {
            skill.Id = target;
            var previous = library.List().FirstOrDefault(s => s.Id == target);
            if (previous is not null) skill.Name = previous.Name;
        }

        library.Save(skill);
        proposal.State = ProposalState.Accepted;
        Save(proposal);
        return skill;
    }
}
