using Dastur.Core.Capture;
using Dastur.Core.Model;

namespace Dastur.Core.Learning;

/// <summary>One shape of work, seen more than once, with what changed between the times lifted out.</summary>
public sealed class RepetitionPattern
{
    public string Signature { get; set; } = "";
    public int Seen { get; set; }
    public List<Parameter> Parameters { get; set; } = new();
    /// <summary>The most recent run, with the values that differed replaced by placeholders.</summary>
    public Recording Representative { get; set; } = new();
    public string Describe() => $"{Seen} times: {Signature}";
}

/// <summary>
/// Watches a stream of finished tasks and notices when the same one happens again. Two runs are the same when
/// they touch the same application, the same controls, in the same order, and differ only in the words that
/// were typed - and those differences are exactly the parameters, which is why this and the parameter lifter
/// are the same work.
///
/// It only ever reports a pattern it has actually seen repeat, and it keeps the last run of each pattern
/// rather than a log of everything: an observer that remembers every keystroke is a keylogger.
/// </summary>
public sealed class RepetitionDetector
{
    private readonly int _minimumRepeats;
    private readonly int _keepShapes;
    private readonly Dictionary<string, List<Recording>> _seen = new(StringComparer.Ordinal);
    private readonly List<string> _order = new();

    public RepetitionDetector(int minimumRepeats = 3, int keepShapes = 32)
    {
        if (minimumRepeats < 2) throw new ArgumentOutOfRangeException(nameof(minimumRepeats), "a repetition needs at least two runs");
        _minimumRepeats = minimumRepeats;
        _keepShapes = keepShapes;
    }

    /// <summary>Feeds one finished task in, and returns the patterns that have now been seen enough times.</summary>
    public IReadOnlyList<RepetitionPattern> Observe(Recording recording)
    {
        var shape = Shape(recording);
        if (shape is null) return Array.Empty<RepetitionPattern>();

        if (!_seen.TryGetValue(shape, out var runs))
        {
            runs = new List<Recording>();
            _seen[shape] = runs;
            _order.Add(shape);
            while (_order.Count > _keepShapes)
            {
                var oldest = _order[0];
                _order.RemoveAt(0);
                _seen.Remove(oldest);
            }
        }

        runs.Add(recording);
        if (runs.Count < _minimumRepeats) return Array.Empty<RepetitionPattern>();

        return new[] { Merge(shape, runs) };
    }

    /// <summary>How many times this shape has been seen, without changing anything.</summary>
    public int TimesSeen(Recording recording)
    {
        var shape = Shape(recording);
        return shape is not null && _seen.TryGetValue(shape, out var runs) ? runs.Count : 0;
    }

    /// <summary>
    /// The shape of a task: what it touched, not what it typed. Text is deliberately left out, because the
    /// text is what changes between two runs of the same job.
    /// </summary>
    internal static string? Shape(Recording recording)
    {
        var parts = new List<string>();
        foreach (var e in recording.Events.OrderBy(e => e.TsMs))
        {
            switch (e.Kind)
            {
                case EventKind.Launch:
                    parts.Add("launch:" + (e.Process ?? "").ToLowerInvariant());
                    break;
                case EventKind.Click:
                    if (e.Element is null) break;
                    parts.Add("click:" + Identity(e.Element));
                    break;
                case EventKind.KeyText:
                    if (e.Element is null) break;
                    var last = parts.Count > 0 ? parts[^1] : "";
                    if (!last.StartsWith("text:", StringComparison.Ordinal))
                        parts.Add("text:" + Identity(e.Element));
                    break;
                case EventKind.KeyChord:
                    if (e.Keys is null) break;
                    parts.Add("keys:" + string.Join("+", e.Keys).ToLowerInvariant() + ":" + (e.Element is null ? "" : Identity(e.Element)));
                    break;
            }
        }

        // A shape has to be a task, not just a window coming to the front.
        return parts.Count < 2 ? null : string.Join("|", parts);
    }

    /// <summary>
    /// The same shape, read off a skill that already exists, so a repeat can be recognised as a refinement of it
    /// rather than a second card saying the same thing.
    /// </summary>
    internal static string? ShapeOfSkill(Skill skill)
    {
        var parts = new List<string>();
        foreach (var step in skill.Steps.OrderBy(s => s.Index))
        {
            switch (step.Kind)
            {
                case StepKind.Launch:
                    parts.Add("launch:" + (step.Text ?? "").ToLowerInvariant());
                    break;
                case StepKind.Invoke:
                case StepKind.Focus:
                    if (step.Target is null) break;
                    parts.Add("click:" + Identity(step.Target));
                    break;
                case StepKind.SetText:
                    if (step.Target is null) break;
                    var last = parts.Count > 0 ? parts[^1] : "";
                    if (!last.StartsWith("text:", StringComparison.Ordinal))
                        parts.Add("text:" + Identity(step.Target));
                    break;
                case StepKind.Keys:
                    if (step.Keys is null) break;
                    parts.Add("keys:" + string.Join("+", step.Keys).ToLowerInvariant() + ":" + (step.Target is null ? "" : Identity(step.Target)));
                    break;
            }
        }

        return parts.Count < 2 ? null : string.Join("|", parts);
    }

    private static string Identity(ElementTarget t) =>
        (t.Process ?? "") + "/" + (t.ControlType ?? "") + "/" + (t.AutomationId ?? "") + "/" + (t.Name ?? "");

    private static RepetitionPattern Merge(string shape, List<Recording> runs)
    {
        var representative = Clone(runs[^1]);
        var parameters = new List<Parameter>();
        var slot = 0;

        // Every place a run typed something is a place the value can differ.
        for (var i = 0; i < representative.Events.Count; i++)
        {
            var e = representative.Events[i];
            if (e.Kind != EventKind.KeyText || string.IsNullOrEmpty(e.Text)) continue;

            var values = runs
                .Select(r => r.Events.ElementAtOrDefault(i))
                .Where(x => x is { Kind: EventKind.KeyText } && !string.IsNullOrEmpty(x.Text))
                .Select(x => x!.Text!)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            slot++;
            if (values.Count <= 1) continue;   // the same every time: part of the task, not a parameter

            var name = "value" + slot;
            parameters.Add(new Parameter
            {
                Name = name,
                Sample = values[^1],
                Description = $"what changed between {values.Count} runs of this task",
            });
            e.Text = "{{" + name + "}}";
        }

        return new RepetitionPattern
        {
            Signature = shape,
            Seen = runs.Count,
            Parameters = parameters,
            Representative = representative,
        };
    }

    private static Recording Clone(Recording recording) => new()
    {
        Machine = recording.Machine,
        Windows = recording.Windows,
        Screen = recording.Screen,
        DpiScale = recording.DpiScale,
        StartedAt = recording.StartedAt,
        Events = recording.Events.Select(e => new RecordedEvent
        {
            TsMs = e.TsMs,
            Kind = e.Kind,
            Window = e.Window,
            Element = e.Element,
            Text = e.Text,
            Keys = e.Keys,
            Process = e.Process,
        }).ToList(),
    };
}
