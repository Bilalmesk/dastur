using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Dastur.Core.Replay;

/// <summary>
/// One run at a time for the whole library - the screen, not one skill.
///
/// <see cref="SingleRun"/> stops the same skill running twice. It does not stop two different skills running at once, and
/// that is the worse fault: a skill that types into Notepad and a skill that clicks Save in another window are both
/// driving one keyboard and one focus. Whichever window happens to be in front gets the keystrokes, both runs can end
/// saying "verified", and neither of them did what its record says it did. A hotkey pressed while a scheduled skill is
/// going is enough to do it.
///
/// So this is a second lease, on the library rather than on a skill, and it carries the name of the skill that holds it
/// so a refused run can say whose it is. The refusal is only made when the holder is known: the guard never refuses a run
/// it cannot explain, because "another run is going" with no name is the kind of message that teaches people to ignore
/// messages.
/// </summary>
public sealed class ScreenLease : IDisposable
{
    /// <summary>Where the holder says who it is, so another process can name it.</summary>
    public const string RecordName = "running.json";

    /// <summary>A record older than this is from a run that died without letting go, and is not worth naming.</summary>
    private static readonly TimeSpan Stale = TimeSpan.FromHours(12);

    private static readonly ConcurrentDictionary<string, byte> HeldHere = new();

    private readonly Mutex? _mutex;
    private readonly string? _name;
    private readonly string _recordPath;
    private readonly string _skillId;
    private bool _released;

    private ScreenLease(Mutex? mutex, string? name, string recordPath, string skillId, bool held, string heldBy)
    {
        _mutex = mutex;
        _name = name;
        _recordPath = recordPath;
        _skillId = skillId;
        Held = held;
        HeldBy = heldBy;
    }

    /// <summary>True when this run owns the screen for the length of its run.</summary>
    public bool Held { get; }

    /// <summary>
    /// When <see cref="Held"/> is false, the skill that is running, as a person would read it - or empty when the guard
    /// could not say, which is the case where the run goes ahead.
    /// </summary>
    public string HeldBy { get; }

    public static ScreenLease TryEnter(string libraryRoot, string skillId, string skillName)
    {
        var root = Path.GetFullPath(libraryRoot);
        var record = Path.Combine(root, RecordName);
        var name = NameOf(root);
        if (!HeldHere.TryAdd(name, 0)) return new ScreenLease(null, null, record, skillId, false, WhoIsRunning(record));

        Mutex mutex;
        try { mutex = new Mutex(false, name); }
        catch
        {
            // No system object to be had: the run goes ahead with only this process's guard, the same rule SingleRun
            // follows - a run is never refused because the lease could not be made.
            return new ScreenLease(null, name, record, skillId, true, "");
        }

        try
        {
            if (mutex.WaitOne(TimeSpan.Zero))
            {
                var lease = new ScreenLease(mutex, name, record, skillId, true, "");
                lease.Record(skillId, skillName);
                return lease;
            }

            HeldHere.TryRemove(name, out _);
            mutex.Dispose();
            return new ScreenLease(null, null, record, skillId, false, WhoIsRunning(record));
        }
        catch (AbandonedMutexException)
        {
            // The run that held it died without letting go. This one owns it now, so a crash does not lock the app out.
            var lease = new ScreenLease(mutex, name, record, skillId, true, "");
            lease.Record(skillId, skillName);
            return lease;
        }
        catch
        {
            return new ScreenLease(null, name, record, skillId, true, "");
        }
    }

    private void Record(string skillId, string skillName)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_recordPath)!);
            Store.AtomicFile.Write(_recordPath, JsonSerializer.Serialize(new Running
            {
                SkillId = skillId,
                SkillName = skillName,
                StartedAt = DateTimeOffset.UtcNow,
            }));
        }
        catch
        {
            // The record is for whoever is refused, and a refused run that cannot name the holder goes ahead. It is not
            // a reason to stop this run.
        }
    }

    private sealed class Running
    {
        public string SkillId { get; set; } = "";
        public string SkillName { get; set; } = "";
        public DateTimeOffset StartedAt { get; set; }
    }

    /// <summary>The name of the skill that is running, or nothing when the record is missing, unreadable or old.</summary>
    private static string WhoIsRunning(string recordPath)
    {
        try
        {
            if (!File.Exists(recordPath)) return "";
            var running = JsonSerializer.Deserialize<Running>(File.ReadAllText(recordPath));
            if (running is null || string.IsNullOrWhiteSpace(running.SkillName)) return "";
            if (DateTimeOffset.UtcNow - running.StartedAt > Stale) return "";
            return running.SkillName;
        }
        catch
        {
            return "";
        }
    }

    private static string NameOf(string libraryRoot)
    {
        var full = libraryRoot.TrimEnd(Path.DirectorySeparatorChar).ToLowerInvariant();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(full)))[..16];
        return OperatingSystem.IsWindows() ? @"Local\DasturScreen-" + hash : "DasturScreen-" + hash;
    }

    public void Dispose()
    {
        if (_released) return;
        _released = true;
        // The record goes only if it is this run's: another run may have taken the lease in the moment between.
        try
        {
            if (Held && File.Exists(_recordPath))
            {
                var running = JsonSerializer.Deserialize<Running>(File.ReadAllText(_recordPath));
                if (running is not null && string.Equals(running.SkillId, _skillId, StringComparison.Ordinal))
                    File.Delete(_recordPath);
            }
        }
        catch { }
        try { if (Held) _mutex?.ReleaseMutex(); } catch { }
        _mutex?.Dispose();
        if (_name is not null) HeldHere.TryRemove(_name, out _);
    }
}
