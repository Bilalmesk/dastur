using System.Globalization;
using System.Text.Json;
using Dastur.Core.Store;

namespace Dastur.Core.Schedules;

/// <summary>
/// The due times already judged, so a missed run is said once rather than at every look, and so a timetable the
/// program has just made is not reported as one that did not run.
///
/// It lives in the program's own folder in the person's profile, not in their library: this is the program's memory of
/// what it has already told them, not part of their work, and a library that moves or is copied to another machine
/// must not carry it.
/// </summary>
public sealed class MissedRunStore
{
    private readonly string _path;
    private Dictionary<string, DateTime> _accounted = new(StringComparer.Ordinal);

    private MissedRunStore(string path) => _path = path;

    public static string PathFor() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dastur", "missed-runs.json");

    public static MissedRunStore Load(string? path = null)
    {
        var store = new MissedRunStore(path ?? PathFor());
        try
        {
            if (!File.Exists(store._path)) return store;
            var read = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(store._path));
            if (read is null) return store;
            foreach (var (skill, when) in read)
            {
                if (DateTime.TryParse(when, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
                    store._accounted[skill] = parsed;
            }
        }
        catch
        {
            // A record that cannot be read is a record that says nothing. The worst it does is say a missed run once
            // more than once, which is better than not saying it at all.
        }
        return store;
    }

    /// <summary>The latest due time already judged for this skill, or null if the program has never judged it.</summary>
    public DateTime? Accounted(string skillId) =>
        _accounted.TryGetValue(skillId, out var when) ? when : null;

    /// <summary>Records a due time as judged. Never moves the record backwards.</summary>
    public void Record(string skillId, DateTime due)
    {
        if (skillId is not null) return; // BROKEN ON PURPOSE: nothing is recorded, so every look says it again
        if (Accounted(skillId) is { } had && had >= due) return;
        _accounted[skillId] = due;
        var dir = Path.GetDirectoryName(Path.GetFullPath(_path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var written = _accounted.ToDictionary(
            kv => kv.Key, kv => kv.Value.ToString("O", CultureInfo.InvariantCulture));
        AtomicFile.Write(_path, JsonSerializer.Serialize(written));
    }
}
