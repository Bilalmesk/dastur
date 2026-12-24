using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dastur.Core.Model;
using Dastur.Core.Store;

namespace Dastur.Core.Library;

/// <summary>The small amount of state that is about the collection rather than about one skill.</summary>
public sealed class LibraryIndex
{
    /// <summary>key chord (lower case, "+"-joined) to skill id.</summary>
    public Dictionary<string, string> Hotkeys { get; set; } = new();
    public Dictionary<string, string> Schedules { get; set; } = new();
}

/// <summary>
/// A folder of skills, plus the hotkeys and schedules that point at them. Everything here is a file the
/// person can read, edit and put in git; nothing is a database.
/// </summary>
public sealed class SkillLibrary
{
    private readonly string _root;

    public SkillLibrary(string root) => _root = root;

    /// <summary>
    /// Where a person's skills live when nobody says otherwise: their own profile, not wherever the program happened
    /// to be started from. The window used a relative "skills", so a copy launched from a shortcut kept its shelf in
    /// the shortcut's working directory - a different shelf depending on how it was opened, which is the kind of thing
    /// nobody discovers until their skills "disappear".
    /// </summary>
    public static string DefaultRoot()
    {
        var said = Environment.GetEnvironmentVariable("DASTUR_LIBRARY");
        if (!string.IsNullOrWhiteSpace(said)) return said;
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(profile)) profile = Environment.CurrentDirectory;
        return Path.Combine(profile, "Dastur", "skills");
    }

    public string Root => _root;
    public string IndexPath => Path.Combine(_root, "library.json");

    /// <summary>
    /// Files in the library that hold something the app could not read as a skill, with the file's name. A skill that
    /// cannot be read used to disappear from the shelf with nothing said, which reads as the app having lost it - so the
    /// count and the names are kept here for whatever wants to say them out loud.
    /// </summary>
    public IReadOnlyList<string> Unreadable { get; private set; } = Array.Empty<string>();

    public IReadOnlyList<Skill> List()
    {
        Unreadable = Array.Empty<string>();
        if (!Directory.Exists(_root)) return Array.Empty<Skill>();
        var unreadable = new List<string>();
        var listed = Directory.GetFiles(_root, "*.json")
            .Where(f => !string.Equals(Path.GetFileName(f), "library.json", StringComparison.OrdinalIgnoreCase))
            .Select(f =>
            {
                // A folder of skills is also a folder a person may keep other things in, and a file that does not hold
                // a skill with a name is not one: listing it put a card on the shelf with no name and no steps, which
                // looks like a skill that is broken rather than a file that is not a skill.
                try
                {
                    var skill = SkillStore.Load(f);
                    if (string.IsNullOrWhiteSpace(skill.Name))
                    {
                        unreadable.Add(Path.GetFileName(f));
                        return null;
                    }
                    return skill;
                }
                catch
                {
                    unreadable.Add(Path.GetFileName(f));
                    return null;
                }
            })
            .Where(s => s is not null)
            .Select(s => s!)
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Unreadable = unreadable;
        return listed;
    }

    public Skill Load(string id)
    {
        var path = FindPath(id);
        if (path is null) throw new FileNotFoundException($"no skill \"{id}\" in {_root}", PathFor(id));
        return SkillStore.Load(path);
    }

    /// <summary>
    /// Where a skill's file is. The file is normally named after the skill's id, but a file a person copied in, or
    /// renamed, still holds a skill: the shelf lists it, so everything that acts on it has to find it too. Reading
    /// only the id-shaped name is why a skill could appear in the window and then fail to open.
    /// </summary>
    private string? FindPath(string id)
    {
        var named = PathFor(id);
        if (File.Exists(named)) return named;
        if (!Directory.Exists(_root)) return null;

        foreach (var file in Directory.GetFiles(_root, "*.json"))
        {
            if (string.Equals(Path.GetFileName(file), "library.json", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                if (string.Equals(SkillStore.Load(file).Id, id, StringComparison.Ordinal)) return file;
            }
            catch { }
        }

        return null;
    }

    public string Save(Skill skill)
    {
        Directory.CreateDirectory(_root);
        // A skill that already lives in a file of another name is written back to that file. Writing a second copy
        // under the id-shaped name is how one skill became two after a rename: the shelf showed both, and deleting
        // the skill left the other one behind.
        var path = FindPath(skill.Id) ?? PathFor(skill.Id);
        SkillStore.Save(skill, path);
        return path;
    }

    /// <summary>
    /// Takes a skill off the shelf: the file goes, and so do the hotkey and schedule that pointed at it, because a
    /// chord that runs nothing is worse than no chord. The run history stays: what happened happened, and a person
    /// reading the record later should still be able to see it.
    /// </summary>
    public bool Delete(string id)
    {
        // Every file that holds this skill goes, not only the one the id-shaped name points at: an older copy is
        // still the same skill, and leaving it would put the card straight back on the shelf.
        var files = new List<string>();
        if (Directory.Exists(_root))
        {
            foreach (var file in Directory.GetFiles(_root, "*.json"))
            {
                if (string.Equals(Path.GetFileName(file), "library.json", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    if (string.Equals(SkillStore.Load(file).Id, id, StringComparison.Ordinal)) files.Add(file);
                }
                catch { }
            }
        }

        if (files.Count == 0) return false;
        foreach (var file in files) File.Delete(file);

        UpdateIndex(index =>
        {
            foreach (var chord in index.Hotkeys.Where(kv => kv.Value == id).Select(kv => kv.Key).ToList())
                index.Hotkeys.Remove(chord);
            index.Schedules.Remove(id);
        });

        return true;
    }

    public Skill Rename(string id, string newName)
    {
        var skill = Load(id);
        skill.Name = newName;
        Save(skill);
        return skill;
    }

    /// <summary>The index that was written before the current one, for a file that cannot be read.</summary>
    public string BackupIndexPath => IndexPath + ".bak";

    /// <summary>Set when the index on disk could not be read and the backup was used instead, so a caller can say so
    /// rather than leaving a person to wonder why their hotkeys came back a version older.</summary>
    public bool IndexRecovered { get; private set; }

    public LibraryIndex ReadIndex()
    {
        IndexRecovered = false;
        if (!File.Exists(IndexPath)) return new LibraryIndex();
        try
        {
            return JsonSerializer.Deserialize<LibraryIndex>(File.ReadAllText(IndexPath), Json) ?? new LibraryIndex();
        }
        catch
        {
            // The index holds the hotkeys and the schedules. Reading it as empty used to be the end of the story: the
            // next write put the empty one in its place, and every key and every time a person had set was gone with
            // nothing said. The previous version is kept beside it for exactly this, and the unreadable file is kept
            // too, because it is the only copy of what they set and somebody may be able to read it.
            try { if (File.Exists(IndexPath)) File.Copy(IndexPath, IndexPath + ".bad", overwrite: true); } catch { }
            try
            {
                if (File.Exists(BackupIndexPath))
                {
                    var recovered = JsonSerializer.Deserialize<LibraryIndex>(File.ReadAllText(BackupIndexPath), Json);
                    if (recovered is not null)
                    {
                        IndexRecovered = true;
                        return recovered;
                    }
                }
            }
            catch { }
            return new LibraryIndex();
        }
    }

    public void WriteIndex(LibraryIndex index)
    {
        // The write is one of two halves of a change, so it holds the library: another program's read must not land
        // between this one's read and this write, which is how a key or a time disappeared.
        using var _ = LibraryLock.Enter(_root);
        Directory.CreateDirectory(_root);
        // Atomic, and the version it replaces kept: the index is every hotkey and every schedule in the library.
        AtomicFile.WriteKeepingBackup(IndexPath, JsonSerializer.Serialize(index, Json), BackupIndexPath);
    }

    /// <summary>
    /// Changes the index with the library to itself: read, change, write, and no other program writing in between.
    /// Every change to a hotkey or a timetable goes through here. Writing back a snapshot read earlier is the fault
    /// this exists to prevent - the other program's change is in neither file afterwards and nothing is said.
    /// </summary>
    public void UpdateIndex(Action<LibraryIndex> change)
    {
        using var _ = LibraryLock.Enter(_root);
        var index = ReadIndex();
        // Only the check sets this: a window wide enough for two programs to be inside it at once, so the check proves
        // the lock rather than hoping for a collision.
        var hold = LibraryLock.HoldMilliseconds;
        if (hold > 0) Thread.Sleep(hold);
        change(index);
        WriteIndex(index);
    }

    public void SetHotkey(string skillId, string chord) =>
        UpdateIndex(index =>
        {
            foreach (var existing in index.Hotkeys.Where(kv => kv.Value == skillId).Select(kv => kv.Key).ToList())
                index.Hotkeys.Remove(existing);
            index.Hotkeys[Normalise(chord)] = skillId;
        });

    public void ClearHotkey(string skillId) =>
        UpdateIndex(index =>
        {
            foreach (var existing in index.Hotkeys.Where(kv => kv.Value == skillId).Select(kv => kv.Key).ToList())
                index.Hotkeys.Remove(existing);
        });

    public string? HotkeyFor(string skillId) =>
        ReadIndex().Hotkeys.FirstOrDefault(kv => kv.Value == skillId).Key;

    public string? SkillForHotkey(string chord)
    {
        var index = ReadIndex();
        return index.Hotkeys.TryGetValue(Normalise(chord), out var id) ? id : null;
    }

    /// <summary>Puts a step's target back the way it was before the last time a healer rewrote it.</summary>
    public bool Revert(Skill skill, int stepIndex)
    {
        var step = skill.Steps.FirstOrDefault(s => s.Index == stepIndex);
        if (step?.Healed is not { Count: > 0 }) return false;
        var last = step.Healed[^1];
        step.Target = last.Before;
        step.Healed.RemoveAt(step.Healed.Count - 1);
        if (step.Healed.Count == 0) step.Healed = null;
        return true;
    }

    public bool RevertAll(Skill skill)
    {
        var any = false;
        foreach (var step in skill.Steps) any |= Revert(skill, step.Index);
        return any;
    }

    /// <summary>Where a skill's file is. Public so a copy of the library can find the same files the app reads.</summary>
    public string PathFor(string id)
    {
        var safe = new string(id.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray());
        return Path.Combine(_root, safe + ".json");
    }

    private static readonly string[] ModifierOrder = { "ctrl", "control", "alt", "shift", "win", "windows", "meta" };

    /// <summary>"Ctrl+Alt+1" and "alt+ctrl+1" are the same chord, and it is stored in one order.</summary>
    private static string Normalise(string chord)
    {
        var parts = chord.ToLowerInvariant()
            .Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        var mods = parts.Where(p => ModifierOrder.Contains(p))
            .Distinct()
            .OrderBy(p => Array.IndexOf(ModifierOrder, p))
            .ToList();
        var keys = parts.Where(p => !ModifierOrder.Contains(p)).ToList();
        return string.Join("+", mods.Concat(keys));
    }

    /// <summary>The options every file in a library is written with. Internal so the archive reads an index the same way
    /// the library wrote it: the default options match property names exactly and would read an empty index.</summary>
    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
