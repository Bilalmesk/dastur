using Dastur.Core.Capture;
using Dastur.Core.Model;

namespace Dastur.Core.Learning;

public sealed class ObserverOptions
{
    /// <summary>Off unless someone turns it on. Nothing watches a person by default.</summary>
    public bool Enabled { get; set; }

    /// <summary>How many times the same task has to happen before it is worth mentioning.</summary>
    public int MinimumRepeats { get; set; } = 3;

    /// <summary>A pause this long ends one task and starts the next, so two tasks are not read as one.</summary>
    public int IdleGapMs { get; set; } = 90_000;

    /// <summary>How many different task shapes are remembered at all.</summary>
    public int KeepShapes { get; set; } = 32;
}

public sealed class ObserverOutcome
{
    public bool Proposed { get; init; }
    public SkillProposal? Proposal { get; init; }
    /// <summary>Why nothing was suggested, in plain words. Null when something was.</summary>
    public string? Skipped { get; init; }

    public static ObserverOutcome Nothing(string reason) => new() { Skipped = reason };
}

/// <summary>
/// Cuts a stream of activity into tasks. A long enough pause ends one and starts the next; a task that is only a
/// window coming to the front is not a task.
/// </summary>
public sealed class SessionSegmenter
{
    private readonly int _idleGapMs;
    private readonly Func<long> _now;
    private readonly List<RecordedEvent> _current = new();
    private readonly Recording _carrier;

    public SessionSegmenter(int idleGapMs = 90_000, Func<long>? now = null)
    {
        _idleGapMs = idleGapMs;
        _now = now ?? (() => Environment.TickCount64);
        _carrier = new Recording { Machine = Environment.MachineName, StartedAt = DateTimeOffset.UtcNow };
    }

    public int Pending => _current.Count;

    /// <summary>Adds one event, and returns the task it just finished, if the gap ended one.</summary>
    public Recording? Accept(RecordedEvent e)
    {
        Recording? finished = null;
        if (_current.Count > 0 && e.TsMs - _current[^1].TsMs > _idleGapMs)
            finished = Take();

        _current.Add(e);
        return finished;
    }

    /// <summary>
    /// Ends the task in progress when the person has gone quiet for longer than the gap.
    ///
    /// Without this a task only ends when the next event arrives, so a person who does the same thing three times and
    /// then stops is never offered anything: the third task sits unfinished until they do something else. The window
    /// learned this first and has a timer for it; the command line did not, and its watch stayed silent for exactly the
    /// case it exists for.
    /// </summary>
    public Recording? Idle()
    {
        if (_current.Count == 0) return null;
        if (_now() - _current[^1].TsMs <= _idleGapMs) return null;
        return Take();
    }

    /// <summary>Ends whatever is in progress, for when the person stops or the app closes.</summary>
    public Recording? Flush() => _current.Count > 0 ? Take() : null;

    private Recording Take()
    {
        var events = new List<RecordedEvent>(_current);
        _current.Clear();
        return new Recording
        {
            Machine = _carrier.Machine,
            Windows = _carrier.Windows,
            Screen = _carrier.Screen,
            DpiScale = _carrier.DpiScale,
            StartedAt = _carrier.StartedAt,
            Events = events,
        };
    }
}

/// <summary>
/// Watches what a person does, and says something only when the same task has happened enough times to be worth
/// automating. It is off by default, it writes nothing anywhere but the suggestion folder, and it keeps the last
/// run of a repeated task rather than a log of the day.
/// </summary>
public sealed class Observer
{
    private readonly ObserverOptions _options;
    private readonly RepetitionDetector _detector;
    private readonly ProposalStore _store;
    private readonly Func<IReadOnlyList<Skill>> _library;
    private readonly HashSet<string> _alreadySuggested = new(StringComparer.Ordinal);

    public Observer(ObserverOptions options, ProposalStore store, Func<IReadOnlyList<Skill>> library)
    {
        _options = options;
        _store = store;
        _library = library;
        _detector = new RepetitionDetector(options.MinimumRepeats, options.KeepShapes);
        foreach (var suggestion in store.All())
            _alreadySuggested.Add(suggestion.Signature);
    }

    public bool Enabled => _options.Enabled;

    public SessionSegmenter NewSession(Func<long>? now = null) => new(_options.IdleGapMs, now);

    /// <summary>Feeds one finished task in. Returns a suggestion only the first time a task becomes worth one.</summary>
    public ObserverOutcome Observe(Recording task)
    {
        if (!_options.Enabled)
            return ObserverOutcome.Nothing("the observer is off");

        var patterns = _detector.Observe(task);
        if (patterns.Count == 0)
            return ObserverOutcome.Nothing($"not the same task {_options.MinimumRepeats} times yet");

        var pattern = patterns[0];
        if (_alreadySuggested.Contains(pattern.Signature))
            return ObserverOutcome.Nothing("already suggested this one");

        SkillProposal proposal;
        try
        {
            proposal = ProposalBuilder.Build(pattern, _library());
        }
        catch (InvalidOperationException ex)
        {
            _alreadySuggested.Add(pattern.Signature);
            return ObserverOutcome.Nothing(ex.Message);
        }

        _store.Save(proposal);
        _alreadySuggested.Add(pattern.Signature);
        return new ObserverOutcome { Proposed = true, Proposal = proposal };
    }
}
