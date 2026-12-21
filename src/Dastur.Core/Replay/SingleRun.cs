using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Dastur.Core.Replay;

/// <summary>
/// One run of one skill at a time.
///
/// A hotkey pressed twice, or a schedule firing while a person is already running that skill, used to start two replays
/// of the same steps against the same window: two Notepads, two sets of keystrokes interleaved, and a card that says
/// whatever the last one to finish happened to find. This is a lease on the skill for the length of the run, and it
/// works across processes because a scheduled run has its own.
///
/// Two guards, because one is not enough: a named system object covers other processes, and a set in this process
/// covers two runs on the same thread, which a named object would hand to both. A run never fails because of this
/// guard: when the system cannot give a lease at all, the run goes ahead.
/// </summary>
public sealed class SingleRun : IDisposable
{
    /// <summary>The names this process is holding, so a second run here is refused even on the same thread.</summary>
    private static readonly ConcurrentDictionary<string, byte> HeldHere = new();

    private readonly Mutex? _mutex;
    private readonly string? _name;
    private bool _released;

    private SingleRun(Mutex? mutex, string? name, bool held)
    {
        _mutex = mutex;
        _name = name;
        Held = held;
    }

    /// <summary>True when this caller owns the skill for the length of its run.</summary>
    public bool Held { get; }

    public static SingleRun TryEnter(string libraryRoot, string skillId)
    {
        var name = NameOf(libraryRoot, skillId);
        if (!HeldHere.TryAdd(name, 0)) return new SingleRun(null, null, false);

        Mutex mutex;
        try { mutex = new Mutex(false, name); }
        catch
        {
            // No system object to be had: the run goes ahead with only this process's guard, which is still better
            // than nothing, and a run is never refused because the lease could not be made.
            return new SingleRun(null, name, true);
        }

        try
        {
            if (mutex.WaitOne(TimeSpan.Zero)) return new SingleRun(mutex, name, true);
            HeldHere.TryRemove(name, out _);
            mutex.Dispose();
            return new SingleRun(null, null, false);
        }
        // The run that held it died without letting go. The lease is this one's now, so a crash does not leave a
        // skill unusable for the rest of the session.
        catch (AbandonedMutexException) { return new SingleRun(mutex, name, true); }
        catch { return new SingleRun(mutex, name, true); }
    }

    /// <summary>
    /// One name per skill per library: the same skill in two different libraries is two different things to run, and
    /// the name is a hash because the system's limit on a name is short and a path is not.
    /// </summary>
    private static string NameOf(string libraryRoot, string skillId)
    {
        var full = Path.GetFullPath(libraryRoot).TrimEnd(Path.DirectorySeparatorChar).ToLowerInvariant()
                   + "|" + skillId.ToLowerInvariant();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(full)))[..16];
        // Local to the session, which is where the person and their scheduled tasks both are.
        return OperatingSystem.IsWindows() ? @"Local\DasturRun-" + hash : "DasturRun-" + hash;
    }

    public void Dispose()
    {
        if (_released) return;
        _released = true;
        try { if (Held) _mutex?.ReleaseMutex(); } catch { }
        _mutex?.Dispose();
        if (_name is not null) HeldHere.TryRemove(_name, out _);
    }
}
