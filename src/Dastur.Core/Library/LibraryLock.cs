using System.Security.Cryptography;
using System.Text;

namespace Dastur.Core.Library;

/// <summary>
/// One writer at a time to one library.
///
/// The index is a single JSON file holding every hotkey and every timetable a person has set, and it is written by
/// read-modify-write: read the file, change one entry, write the whole thing back. Two programs doing that at the same
/// moment - the window setting a key while a scheduled run, a command line or an import sets a time - each wrote back a
/// snapshot taken before the other's change, and the loser's change was gone with nothing said. Nobody reports that: the
/// key simply does not work the next morning.
///
/// The same lock covers a run's history: it is appended to on every run and rewritten when it grows past what it keeps,
/// and a rewrite that lands between another process's read and its append takes the run with it.
///
/// It is a named system object, so it covers other processes, and it is re-entrant on one thread, so the write inside
/// an update does not wait for the update that called it. A library that cannot get the lock is never a reason to
/// refuse a person's change: the lock is here to stop silent loss, and failing their edit is not better than losing it.
/// </summary>
public static class LibraryLock
{
    /// <summary>The names this thread already holds, so a write inside an update does not deadlock against itself.</summary>
    [ThreadStatic] private static HashSet<string>? _heldOnThisThread;

    /// <summary>How long to wait for another program's write before giving up and writing anyway.</summary>
    public const int TimeoutMs = 10_000;

    /// <summary>
    /// The fault this prevents, made available to the installed check: with the lock off, two writers at once lose one
    /// change. Only the check sets this, and it is read per call rather than once, so it is the check's own child
    /// processes that decide - a program in a person's hands never has it set.
    /// </summary>
    private static bool Disabled =>
        string.Equals(Environment.GetEnvironmentVariable("DASTUR_LIBRARY_LOCK"), "off", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// How long to hold the lock between reading and writing, for the check. A race that has to be caught by luck is a
    /// check that passes on a quiet machine and misses the fault on a busy one, so the check widens the window on
    /// purpose. Zero everywhere else.
    /// </summary>
    public static int HoldMilliseconds =>
        int.TryParse(Environment.GetEnvironmentVariable("DASTUR_LIBRARY_HOLD_MS"), out var ms) && ms > 0
            ? Math.Min(ms, 10_000)
            : 0;

    public static IDisposable Enter(string libraryRoot)
    {
        if (Disabled || string.IsNullOrWhiteSpace(libraryRoot)) return new Held(null, null);

        var name = NameOf(libraryRoot);
        var held = _heldOnThisThread ??= new HashSet<string>(StringComparer.Ordinal);
        if (held.Contains(name)) return new Held(null, null);

        Mutex? mutex;
        try { mutex = new Mutex(false, name); }
        catch { return new Held(null, null); }

        try
        {
            if (!mutex.WaitOne(TimeSpan.FromMilliseconds(TimeoutMs)))
            {
                // Somebody has held it for ten seconds, which means a writer is stuck rather than busy. Writing anyway
                // risks exactly the loss this exists to stop, but refusing the change a person just asked for is the
                // worse of the two: they would have to notice and do it again.
                mutex.Dispose();
                return new Held(null, null);
            }
        }
        catch
        {
            try { mutex.Dispose(); } catch { }
            return new Held(null, null);
        }

        held.Add(name);
        return new Held(mutex, name);
    }

    /// <summary>
    /// One name per library: the same folder is the same index whatever program opens it. A hash because the system's
    /// limit on a name is short and a path is not, and the name is local to the session, which is where the person and
    /// their scheduled tasks both are - the same choice <see cref="Replay.SingleRun"/> makes for a run.
    /// </summary>
    private static string NameOf(string libraryRoot)
    {
        var full = Path.GetFullPath(libraryRoot).TrimEnd(Path.DirectorySeparatorChar).ToLowerInvariant();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(full)))[..16];
        return OperatingSystem.IsWindows() ? @"Local\DasturLibrary-" + hash : "DasturLibrary-" + hash;
    }

    private sealed class Held : IDisposable
    {
        private readonly Mutex? _mutex;
        private readonly string? _name;

        public Held(Mutex? mutex, string? name)
        {
            _mutex = mutex;
            _name = name;
        }

        public void Dispose()
        {
            if (_name is not null) _heldOnThisThread?.Remove(_name);
            try { _mutex?.ReleaseMutex(); } catch { }
            _mutex?.Dispose();
        }
    }
}
