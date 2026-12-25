namespace Dastur.Core.Replay;

/// <summary>
/// Runs a skill under a ceiling.
///
/// A run that gets stuck on a window the skill did not expect does not fail: it waits, writes nothing, and the
/// window goes on showing the last run that worked. A person who pressed the hotkey then cannot tell whether it
/// ran, is still running, or broke, and that is the one failure that costs them the app. The ceiling is what turns
/// that silence into a sentence: the run ends, and what happened is written down and shown.
/// </summary>
public static class RunCeiling
{
    /// <summary>
    /// Five minutes. A run that has to ask a model for its words took 66,694 ms on the slowest machine measured
    /// (a 3B model on the Windows runner), and a person would rather wait than lose the work, so this sits far
    /// above a slow run. It is here to catch a run that will never finish, not to rush one that will.
    /// </summary>
    public const int DefaultMs = 300_000;

    /// <summary>
    /// Runs <paramref name="work"/> and gives up waiting after <paramref name="ceilingMs"/>.
    /// <paramref name="lastStep"/> says what the run last finished, so the sentence can name it;
    /// <paramref name="windowsOpen"/> says what was on the screen, which is the reason a person can check;
    /// <paramref name="stopWhenPossible"/> asks the run to end at its next step boundary, because a thread driving
    /// another application's window cannot be unwound safely.
    /// </summary>
    public static RunResult Run(
        Func<RunResult> work,
        int ceilingMs = DefaultMs,
        Func<string?>? lastStep = null,
        Func<IReadOnlyList<string>>? windowsOpen = null,
        Action? stopWhenPossible = null)
    {
        if (ceilingMs <= 0) return work();

        RunResult? finished = null;
        Exception? crashed = null;
        var thread = new Thread(() =>
        {
            try { finished = work(); }
            catch (Exception ex) { crashed = ex; }
        })
        {
            IsBackground = true,
            Name = "dastur-run",
        };
        thread.Start();

        if (thread.Join(ceilingMs))
            return crashed is null ? finished! : Crashed(crashed.Message);

        stopWhenPossible?.Invoke();

        string? step = null;
        try { step = lastStep?.Invoke(); } catch { }
        IReadOnlyList<string>? open = null;
        try { open = windowsOpen?.Invoke(); } catch { }

        return Stopped(ceilingMs, step, open);
    }

    private static RunResult Stopped(int ceilingMs, string? step, IReadOnlyList<string>? open)
    {
        var what = step is null
            ? $"it stopped responding after {Spell(ceilingMs)}, before it finished its first step, so the run was ended"
            : $"it stopped responding after {Spell(ceilingMs)}, after {step} finished, so the run was ended";

        var screen = List(open);
        if (screen is not null) what += $". {screen} were open at the time";

        return new RunResult
        {
            Verified = false, TimedOut = true, ReasonCode = "ceiling", Reason = what, TotalMs = ceilingMs,
        };
    }

    private static RunResult Crashed(string message) => new()
    {
        Verified = false,
        TimedOut = true,
        Reason = $"it stopped with an unexpected error: {message}",
    };

    /// <summary>The windows a person had open, as they would name them, or nothing when there is nothing to say.</summary>
    private static string? List(IReadOnlyList<string>? open)
    {
        var named = (open ?? Array.Empty<string>())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            // A name with a path in it is a window title, not a program: printing "C:\ProgramData\GitHub\Hosted..."
            // at a person names a folder rather than the thing they were looking at, so it is left out rather than
            // shortened. A name that runs long is cut, because a document title is not a program name either.
            .Where(t => !t.Contains('\\') && !t.Contains('/'))
            .Select(t => t.Length <= 32 ? t : t[..32].TrimEnd() + "...")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(4)
            .ToList();
        if (named.Count == 0) return null;
        return named.Count == 1 ? named[0] : string.Join(", ", named.Take(named.Count - 1)) + " and " + named[^1];
    }

    private static string Spell(int ms)
    {
        if (ms < 1000) return "under a second";
        if (ms < 60_000) return $"{Math.Round(ms / 1000.0)} seconds";
        var minutes = ms / 60_000.0;
        return minutes < 2 ? "a minute" : $"{Math.Round(minutes)} minutes";
    }
}
