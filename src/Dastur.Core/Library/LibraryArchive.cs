using System.IO.Compression;
using System.Text.Json;
using Dastur.Core.Model;
using Dastur.Core.Store;

namespace Dastur.Core.Library;

/// <summary>What an archive says about itself when it is opened again.</summary>
public sealed record ArchiveManifest(int Skills, int Runs, string MadeBy, DateTimeOffset MadeAt);

/// <summary>
/// The library in one file, so a person can carry their skills to another machine - or keep a copy somewhere that is not
/// this disk.
///
/// A skill is something they taught by doing it once, and until now the only copy of it was a folder under their own
/// profile that they had to be told about. This writes the skills, the index and the history into one archive, and reads
/// one back: what comes back is the same skill files, byte for byte, so a round trip cannot quietly change what a step
/// does.
/// </summary>
public static class LibraryArchive
{
    public const string ManifestName = "dastur-archive.json";

    /// <summary>Writes the library's skills, index and history into one file. Returns what it wrote.</summary>
    public static ArchiveManifest Write(SkillLibrary library, string path)
    {
        var full = Path.GetFullPath(path);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var skills = library.List();
        var historyRoot = Path.Combine(library.Root, "history");
        var runs = 0;
        if (Directory.Exists(historyRoot))
            foreach (var file in Directory.GetFiles(historyRoot, "*.jsonl"))
                runs += File.ReadLines(file).Count(line => !string.IsNullOrWhiteSpace(line));

        // Beside the target and then renamed, for the same reason every other file in this program is: a half-written
        // archive that looks like an archive is worse than none.
        var temp = full + ".writing";
        try { if (File.Exists(temp)) File.Delete(temp); } catch { }
        using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
        {
            foreach (var skill in skills)
            {
                var source = library.PathFor(skill.Id);
                if (!File.Exists(source)) continue;
                zip.CreateEntryFromFile(source, "skills/" + Path.GetFileName(source), CompressionLevel.Optimal);
            }

            if (File.Exists(library.IndexPath))
                zip.CreateEntryFromFile(library.IndexPath, "library.json", CompressionLevel.Optimal);

            if (Directory.Exists(historyRoot))
                foreach (var file in Directory.GetFiles(historyRoot, "*.jsonl"))
                    zip.CreateEntryFromFile(file, "history/" + Path.GetFileName(file), CompressionLevel.Optimal);

            var manifest = new ArchiveManifest(skills.Count, runs, "Dastur", DateTimeOffset.UtcNow);
            var entry = zip.CreateEntry(ManifestName, CompressionLevel.Optimal);
            using var stream = entry.Open();
            JsonSerializer.Serialize(stream, manifest);
        }

        File.Move(temp, full, overwrite: true);
        return new ArchiveManifest(skills.Count, runs, "Dastur", DateTimeOffset.UtcNow);
    }

    /// <summary>What an archive holds, without writing anything - including the hotkeys and timetables it carries.</summary>
    public static (ArchiveManifest? Manifest, IReadOnlyList<Skill> Skills, IReadOnlyList<string> Problems, LibraryIndex? Index) Inspect(string path)
    {
        var problems = new List<string>();
        var skills = new List<Skill>();
        ArchiveManifest? manifest = null;
        LibraryIndex? index = null;
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var manifestEntry = zip.GetEntry(ManifestName);
            if (manifestEntry is not null)
            {
                using var stream = manifestEntry.Open();
                manifest = JsonSerializer.Deserialize<ArchiveManifest>(stream);
            }
            if (zip.GetEntry("library.json") is { } indexEntry)
            {
                using var indexStream = indexEntry.Open();
                index = JsonSerializer.Deserialize<LibraryIndex>(indexStream, SkillLibrary.Json);
            }

            foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("skills/", StringComparison.Ordinal) &&
                                                          e.FullName.EndsWith(".json", StringComparison.Ordinal)))
            {
                try
                {
                    using var stream = entry.Open();
                    using var reader = new StreamReader(stream);
                    var skill = SkillStore.FromJson(reader.ReadToEnd());
                    if (string.IsNullOrWhiteSpace(skill.Name)) { problems.Add(entry.FullName + " has no name"); continue; }
                    skills.Add(skill);
                }
                catch (Exception ex)
                {
                    // One unreadable skill in an archive costs that skill, not the archive.
                    problems.Add(entry.FullName + ": " + ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            problems.Add("the archive could not be opened: " + ex.Message);
        }
        return (manifest, skills, problems, index);
    }

    /// <summary>
    /// Puts an archive into a library. A skill that is already there is kept unless <paramref name="overwrite"/> says
    /// otherwise, because importing a copy of what you already have should not change what you have.
    /// </summary>
    public static (int Added, int Skipped, IReadOnlyList<string> Problems) Import(string path, SkillLibrary library,
        bool overwrite = false)
    {
        var (_, skills, problems, _) = Inspect(path);
        var added = 0;
        var skipped = 0;
        foreach (var skill in skills)
        {
            var existing = library.List().Any(s => string.Equals(s.Id, skill.Id, StringComparison.Ordinal));
            if (existing && !overwrite) { skipped++; continue; }
            library.Save(skill);
            added++;
        }

        // The index comes back too: it is where every hotkey and every timetable lives, and without it a person's skills
        // arrive with nothing to start them - the card loses the key and the time it ran on, and the archive carried both
        // the whole way. Merged rather than replaced: a hotkey this library already gives to another skill stays with it,
        // and a timetable already set here is not overwritten by the copy that came in the file.
        try
        {
            using var zip = ZipFile.OpenRead(path);
            if (zip.GetEntry("library.json") is { } indexEntry)
            {
                using var stream = indexEntry.Open();
                // The index is written camelCase by the library, so it is read with the library's own options: the
                // default ones match property names exactly and quietly read an empty index, which is what a merge
                // that does nothing looks like.
                var theirs = JsonSerializer.Deserialize<LibraryIndex>(stream, SkillLibrary.Json);
                if (theirs is not null)
                {
                    var known = library.List().Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
                    // Inside the library's lock: an import while the window is open must not write back a snapshot
                    // taken before the key the person just set, which would take their key away.
                    library.UpdateIndex(mine =>
                    {
                        var chordsTaken = mine.Hotkeys.Keys.ToHashSet(StringComparer.Ordinal);
                        var idsWithChords = mine.Hotkeys.Values.ToHashSet(StringComparer.Ordinal);
                        foreach (var (chord, id) in theirs.Hotkeys)
                        {
                            if (!known.Contains(id) || chordsTaken.Contains(chord) || idsWithChords.Contains(id)) continue;
                            mine.Hotkeys[chord] = id;
                        }
                        foreach (var (id, when) in theirs.Schedules)
                            if (known.Contains(id) && !mine.Schedules.ContainsKey(id)) mine.Schedules[id] = when;
                    });
                }
            }
        }
        catch (Exception ex)
        {
            problems = problems.Concat(new[] { "the hotkeys and timetables could not be read out of the archive: " + ex.Message }).ToList();
        }

        // The history comes back too: it is the record of what the person's skills did, and an archive without it makes
        // a machine that has never run anything out of one that has.
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var historyRoot = Path.Combine(library.Root, "history");
            foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("history/", StringComparison.Ordinal) &&
                                                          e.FullName.EndsWith(".jsonl", StringComparison.Ordinal)))
            {
                Directory.CreateDirectory(historyRoot);
                var target = Path.Combine(historyRoot, Path.GetFileName(entry.FullName));
                if (File.Exists(target) && !overwrite) continue;
                entry.ExtractToFile(target, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            problems = problems.Concat(new[] { "the history could not be read out of the archive: " + ex.Message }).ToList();
        }

        return (added, skipped, problems);
    }
}
