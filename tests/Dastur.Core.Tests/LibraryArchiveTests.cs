using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A skill is something a person taught by doing the task once, and until this existed the only copy of it was a folder
/// under their own profile. The archive is that folder in one file; what matters is that a round trip gives back the same
/// skill, byte for byte, and that importing never quietly replaces what is already there.
/// </summary>
public class LibraryArchiveTests
{
    private static string Dir(string what) =>
        Path.Combine(Path.GetTempPath(), "dastur-archive-" + what + "-" + Guid.NewGuid().ToString("n")[..8]);

    private static Skill ASkill(string id = "save-a-note", string name = "save a note") => new()
    {
        Id = id,
        Name = name,
        Steps =
        {
            new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe" },
            new Step { Index = 1, Kind = StepKind.Keys, Keys = new List<string> { "ctrl", "s" } },
        },
        Assertions = { new Assertion { Kind = AssertionKind.ProcessRunning, Value = "notepad" } },
    };

    [Fact]
    public void A_library_goes_into_one_file_and_comes_back_the_same()
    {
        var here = Dir("here");
        var there = Dir("there");
        try
        {
            var source = new SkillLibrary(here);
            source.Save(ASkill());
            var before = File.ReadAllText(source.PathFor("save-a-note"));

            var archive = Path.Combine(Dir("file"), "skills.zip");
            var manifest = LibraryArchive.Write(source, archive);

            Assert.Equal(1, manifest.Skills);
            Assert.True(File.Exists(archive));

            var target = new SkillLibrary(there);
            var (added, skipped, problems) = LibraryArchive.Import(archive, target);

            Assert.Equal(1, added);
            Assert.Equal(0, skipped);
            Assert.Empty(problems);
            // Byte for byte: an archive that changed what a step does on the way through would be worse than no archive.
            Assert.Equal(before, File.ReadAllText(target.PathFor("save-a-note")));
            Assert.Equal("save a note", target.Load("save-a-note").Name);
        }
        finally
        {
            try { Directory.Delete(here, recursive: true); } catch { }
            try { Directory.Delete(there, recursive: true); } catch { }
        }
    }

    [Fact]
    public void Importing_a_skill_that_is_already_there_leaves_what_is_there_alone()
    {
        var here = Dir("here");
        var there = Dir("there");
        try
        {
            var source = new SkillLibrary(here);
            source.Save(ASkill(name: "the archived name"));
            var archive = Path.Combine(Dir("file"), "skills.zip");
            LibraryArchive.Write(source, archive);

            var target = new SkillLibrary(there);
            target.Save(ASkill(name: "the name this machine has"));

            var (added, skipped, _) = LibraryArchive.Import(archive, target);

            Assert.Equal(0, added);
            Assert.Equal(1, skipped);
            Assert.Equal("the name this machine has", target.Load("save-a-note").Name);
        }
        finally
        {
            try { Directory.Delete(here, recursive: true); } catch { }
            try { Directory.Delete(there, recursive: true); } catch { }
        }
    }

    [Fact]
    public void The_history_comes_back_with_the_skills()
    {
        var here = Dir("here");
        var there = Dir("there");
        try
        {
            var source = new SkillLibrary(here);
            var skill = ASkill();
            source.Save(skill);
            new Dastur.Core.History.SkillHistory(Path.Combine(here, "history"))
                .Append(skill, new Dastur.Core.Replay.RunResult { Verified = true, TotalMs = 12 }, DateTimeOffset.UtcNow, "a Windows PC");

            var archive = Path.Combine(Dir("file"), "skills.zip");
            LibraryArchive.Write(source, archive);

            var target = new SkillLibrary(there);
            LibraryArchive.Import(archive, target);

            var runs = new Dastur.Core.History.SkillHistory(Path.Combine(there, "history")).Read(skill.Id);
            Assert.Single(runs);
            Assert.Equal(12, runs[0].TotalMs);
        }
        finally
        {
            try { Directory.Delete(here, recursive: true); } catch { }
            try { Directory.Delete(there, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// A skill without its key and its time is a skill a person has to set up again. The archive carries the index - the
    /// hotkeys and the timetables - and the import used to drop it, so a library that came back on another machine had
    /// every skill on the shelf and nothing to start it.
    /// </summary>
    [Fact]
    public void A_skill_comes_back_with_its_key_and_its_time()
    {
        var here = Dir("here");
        var there = Dir("there");
        try
        {
            var source = new SkillLibrary(here);
            source.Save(ASkill());
            var index = source.ReadIndex();
            index.Hotkeys["ctrl+alt+1"] = "save-a-note";
            index.Schedules["save-a-note"] = "every day at 09:00";
            source.WriteIndex(index);

            var archive = Path.Combine(Dir("file"), "skills.zip");
            LibraryArchive.Write(source, archive);

            var target = new SkillLibrary(there);
            var (added, _, problems) = LibraryArchive.Import(archive, target);

            Assert.Equal(1, added);
            Assert.Empty(problems);
            var back = target.ReadIndex();
            Assert.Equal("save-a-note", back.Hotkeys["ctrl+alt+1"]);
            Assert.Equal("every day at 09:00", back.Schedules["save-a-note"]);
        }
        finally
        {
            try { Directory.Delete(here, recursive: true); } catch { }
            try { Directory.Delete(there, recursive: true); } catch { }
        }
    }

    /// <summary>The key a library already gave to another skill stays with it: an import must not take it away.</summary>
    [Fact]
    public void An_import_does_not_take_a_key_this_library_already_gave_away()
    {
        var source = Dir("source");
        var mine = Dir("mine");
        try
        {
            var theirs = new SkillLibrary(source);
            theirs.Save(ASkill("theirs", "theirs"));
            var theirIndex = theirs.ReadIndex();
            theirIndex.Hotkeys["ctrl+alt+1"] = "theirs";
            theirIndex.Schedules["theirs"] = "every day at 09:00";
            theirs.WriteIndex(theirIndex);
            var archive = Path.Combine(Dir("file"), "skills.zip");
            LibraryArchive.Write(theirs, archive);

            var library = new SkillLibrary(mine);
            library.Save(ASkill("mine", "mine"));
            var myIndex = library.ReadIndex();
            myIndex.Hotkeys["ctrl+alt+1"] = "mine";
            library.WriteIndex(myIndex);

            LibraryArchive.Import(archive, library);

            var after = library.ReadIndex();
            Assert.Equal("mine", after.Hotkeys["ctrl+alt+1"]);
            // The timetable had no conflict, so it comes back.
            Assert.Equal("every day at 09:00", after.Schedules["theirs"]);
        }
        finally
        {
            try { Directory.Delete(source, recursive: true); } catch { }
            try { Directory.Delete(mine, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// Looking inside an archive has to bring back the hotkeys and the timetables too, because that is what a person
    /// deciding whether to import needs to know: a skill with a key and a time is a different thing from a file.
    /// </summary>
    [Fact]
    public void Looking_inside_an_archive_also_says_which_keys_and_times_it_carries()
    {
        var source = Dir("source");
        try
        {
            var library = new SkillLibrary(source);
            library.Save(ASkill());
            var index = library.ReadIndex();
            index.Hotkeys["ctrl+alt+2"] = "save-a-note";
            index.Schedules["save-a-note"] = "every day at 07:45";
            library.WriteIndex(index);

            var archive = Path.Combine(Dir("file"), "skills.zip");
            LibraryArchive.Write(library, archive);

            var (_, skills, problems, theirs) = LibraryArchive.Inspect(archive);

            Assert.Single(skills);
            Assert.Empty(problems);
            Assert.NotNull(theirs);
            Assert.Equal("save-a-note", theirs!.Hotkeys["ctrl+alt+2"]);
            Assert.Equal("every day at 07:45", theirs.Schedules["save-a-note"]);
        }
        finally
        {
            try { Directory.Delete(source, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// Looking inside an archive is reading, and only reading. A person about to put a file from somewhere else into
    /// their own library has to be able to see what is in it first, and the look must not be the thing that changes it.
    /// </summary>
    [Fact]
    public void Looking_inside_an_archive_writes_nothing()
    {
        var source = Dir("source");
        var looker = Dir("looker");
        try
        {
            var library = new SkillLibrary(source);
            library.Save(ASkill());
            var archive = Path.Combine(Dir("file"), "skills.zip");
            LibraryArchive.Write(library, archive);

            // A library of their own, with one skill already in it, and a record of every file in it before the look.
            var mine = new SkillLibrary(looker);
            mine.Save(ASkill("mine", "mine"));
            var before = Directory.GetFiles(looker, "*", SearchOption.AllDirectories)
                .ToDictionary(f => f, File.ReadAllText);

            var (manifest, skills, problems, _) = LibraryArchive.Inspect(archive);

            Assert.NotNull(manifest);
            Assert.Single(skills);
            Assert.Empty(problems);
            Assert.Equal("save a note", skills[0].Name);

            var after = Directory.GetFiles(looker, "*", SearchOption.AllDirectories)
                .ToDictionary(f => f, File.ReadAllText);
            Assert.Equal(before.Keys.OrderBy(k => k), after.Keys.OrderBy(k => k));
            foreach (var (file, text) in before) Assert.Equal(text, after[file]);
        }
        finally
        {
            try { Directory.Delete(source, recursive: true); } catch { }
            try { Directory.Delete(looker, recursive: true); } catch { }
        }
    }

    [Fact]
    public void An_archive_that_is_not_one_says_so_instead_of_throwing()
    {
        var file = Path.Combine(Dir("file"), "not-an-archive.zip");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "this is not a zip");

            var (manifest, skills, problems, _) = LibraryArchive.Inspect(file);

            Assert.Null(manifest);
            Assert.Empty(skills);
            Assert.Single(problems);
            Assert.Contains("could not be opened", problems[0]);
        }
        finally
        {
            try { Directory.Delete(Path.GetDirectoryName(file)!, recursive: true); } catch { }
        }
    }

    [Fact]
    public void A_skill_in_the_archive_that_cannot_be_read_costs_that_skill_and_not_the_archive()
    {
        var here = Dir("here");
        var there = Dir("there");
        try
        {
            var source = new SkillLibrary(here);
            source.Save(ASkill());
            var archive = Path.Combine(Dir("file"), "skills.zip");
            LibraryArchive.Write(source, archive);

            // A second entry in the archive that is not a skill: the one that is still has to arrive.
            using (var zip = System.IO.Compression.ZipFile.Open(archive, System.IO.Compression.ZipArchiveMode.Update))
            {
                var entry = zip.CreateEntry("skills/half-written.json");
                using var stream = entry.Open();
                using var writer = new StreamWriter(stream);
                writer.Write("{\"id\":\"half");
            }

            var target = new SkillLibrary(there);
            var (added, _, problems) = LibraryArchive.Import(archive, target);

            Assert.Equal(1, added);
            Assert.Single(problems);
            Assert.True(File.Exists(target.PathFor("save-a-note")));
        }
        finally
        {
            try { Directory.Delete(here, recursive: true); } catch { }
            try { Directory.Delete(there, recursive: true); } catch { }
        }
    }
}
