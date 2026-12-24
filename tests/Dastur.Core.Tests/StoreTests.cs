using Dastur.Core.Model;
using Dastur.Core.Store;
using Xunit;
using Dastur.Core.Library;

namespace Dastur.Core.Tests;

public class StoreTests
{
    private static Skill Sample() => new()
    {
        Name = "save a note",
        Id = "save-a-note-1",
        RecordedAt = DateTimeOffset.UnixEpoch,
        Parameters = { new Parameter { Name = "path", Sample = @"C:\notes.txt" } },
        Steps =
        {
            new Step { Index = 0, Kind = StepKind.SetText, Target = Build.Edit("Body", "body"), Text = "{{path}}" },
            new Step { Index = 1, Kind = StepKind.Invoke, Target = Build.Button("Save", "save") },
        },
        Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" } },
    };

    [Fact]
    public void A_skill_survives_a_round_trip_through_json()
    {
        var json = SkillStore.ToJson(Sample());
        var back = SkillStore.FromJson(json);

        Assert.Equal("save a note", back.Name);
        Assert.Equal(2, back.Steps.Count);
        Assert.Equal(StepKind.SetText, back.Steps[0].Kind);
        Assert.Equal("body", back.Steps[0].Target!.AutomationId);
        Assert.Equal("path", back.Parameters[0].Name);
        Assert.Equal(AssertionKind.WindowPresent, back.Assertions[0].Kind);
    }

    [Fact]
    public void The_saved_file_is_readable_and_stable()
    {
        var json = SkillStore.ToJson(Sample());
        Assert.Contains("\"schemaVersion\": \"1\"", json);
        Assert.Contains("\"kind\": \"setText\"", json);
        Assert.Equal(json, SkillStore.ToJson(SkillStore.FromJson(json)));
    }

    [Fact]
    public void A_valid_skill_has_no_problems()
    {
        Assert.Empty(SkillStore.Validate(Sample()));
    }

    [Fact]
    public void A_skill_with_no_assertions_is_refused()
    {
        var skill = Sample();
        skill.Assertions.Clear();
        Assert.Contains(SkillStore.Validate(skill), p => p.Contains("no assertions"));
    }

    [Fact]
    public void A_placeholder_with_no_parameter_is_refused()
    {
        var skill = Sample();
        skill.Parameters.Clear();
        Assert.Contains(SkillStore.Validate(skill), p => p.Contains("path"));
    }

    [Fact]
    public void A_step_with_no_target_is_refused()
    {
        var skill = Sample();
        skill.Steps[1].Target = null;
        Assert.Contains(SkillStore.Validate(skill), p => p.Contains("no target"));
    }

    [Fact]
    public void A_file_is_written_whole_or_not_at_all()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-atomic-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var path = Path.Combine(dir, "skill.json");
            AtomicFile.Write(path, "first");

            Assert.Equal("first", File.ReadAllText(path));
            // No half-written file left lying beside it: the write goes through a temporary file and one rename, so the
            // only file a reader can ever open is a whole one.
            Assert.Empty(Directory.GetFiles(dir, "*" + AtomicFile.Suffix));

            AtomicFile.Write(path, "second");
            Assert.Equal("second", File.ReadAllText(path));
            Assert.Empty(Directory.GetFiles(dir, "*" + AtomicFile.Suffix));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void A_skill_saved_twice_is_readable_at_every_moment_it_exists()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-atomic-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var path = Path.Combine(dir, "a-skill.json");
            var skill = new Dastur.Core.Model.Skill { Id = "a-skill", Name = "a skill" };
            SkillStore.Save(skill, path);
            skill.Name = "renamed";
            SkillStore.Save(skill, path);

            Assert.Equal("renamed", SkillStore.Load(path).Name);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void An_index_that_cannot_be_read_falls_back_to_the_one_before_it_and_says_so()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-index-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var library = new SkillLibrary(root);
            library.SetHotkey("save-a-note", "ctrl+alt+1");
            var withSchedule = library.ReadIndex();
            withSchedule.Schedules["save-a-note"] = "every day at 09:00";
            library.WriteIndex(withSchedule);
            // A second write, so there is a version before the current one to fall back to.
            library.SetHotkey("other-skill", "ctrl+alt+2");
            Assert.False(library.IndexRecovered);

            // The file cut off mid-write, which is what a power cut leaves.
            var index = library.IndexPath;
            File.WriteAllText(index, "{\"hotkeys\":{\"ctrl+alt+1\":\"save-a-no");

            var read = library.ReadIndex();

            Assert.True(library.IndexRecovered, "an index read from the backup has to say so");
            // The backup is the version before the last write: the first skill's key and time are there, and the whole
            // point is that they came back rather than being read as nothing.
            Assert.Equal("save-a-note", read.Hotkeys["ctrl+alt+1"]);
            Assert.Equal("every day at 09:00", read.Schedules["save-a-note"]);
            // And the unreadable file is kept: it is the only copy of what the person set.
            Assert.True(File.Exists(index + ".bad"));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void A_corrupt_index_with_no_backup_is_empty_and_still_kept_for_someone_to_read()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-index-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var library = new SkillLibrary(root);
            Directory.CreateDirectory(root);
            File.WriteAllText(library.IndexPath, "not json at all");

            var read = library.ReadIndex();

            Assert.Empty(read.Hotkeys);
            Assert.False(library.IndexRecovered);
            Assert.Equal("not json at all", File.ReadAllText(library.IndexPath + ".bad"));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// Two writers of one file at the same instant: the file has to be one of the two whole, and neither writer may be
    /// told it failed. It used to be neither - one content was renamed into place under the other's name and the other
    /// threw on a temporary file that was already gone.
    /// </summary>
    [Fact]
    public void Two_writers_of_one_file_at_once_leave_one_of_them_whole_and_raise_nothing()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-atomic-race-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var path = Path.Combine(dir, "skill.json");
            AtomicFile.Write(path, "before");

            var faults = new List<Exception>();
            var threads = new[] { "first writer's skill", "second writer's skill" }.Select(what => new Thread(() =>
            {
                try { AtomicFile.Write(path, what); }
                catch (Exception ex) { lock (faults) faults.Add(ex); }
            })).ToList();
            foreach (var thread in threads) thread.Start();
            foreach (var thread in threads) Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "a writer never finished");

            Assert.True(faults.Count == 0, $"{faults.Count} of 2 writers of one file were told they failed: {faults.FirstOrDefault()?.Message}");
            var written = File.ReadAllText(path);
            Assert.True(written is "first writer's skill" or "second writer's skill",
                $"the file holds something neither writer wrote: '{written}'");
            Assert.Empty(Directory.GetFiles(dir, "*" + AtomicFile.Suffix));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// A window that was never moved and has no place file beside its library has nothing of the person's to remember.
    /// Writing the default size out anyway is how a default ends up beside a library that has just moved, where the
    /// person's own file used to be - and the old file stays where it was, so the next launch opens at the default and
    /// the one after that remembers the default as if they had chosen it.
    /// </summary>
    [Fact]
    public void A_window_nobody_moved_writes_no_place_file()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-place-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var library = Path.Combine(root, "skills");
            var placement = WindowPlacement.ForScreen(0, 0, 1024, 720);
            var file = WindowPlacement.PathFor(library);

            Assert.False(placement.Remember(library, loaded: false, touched: false));
            Assert.False(File.Exists(file));

            // Once they move it - or once a place was read from this library - it is theirs to keep.
            Assert.True(placement.Remember(library, loaded: false, touched: true));
            Assert.True(File.Exists(file));
            var back = WindowPlacement.Load(library);
            Assert.Equal(placement.Width, back.Width);
            Assert.Equal(placement.Height, back.Height);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void A_write_that_cannot_finish_leaves_the_old_file_exactly_as_it_was()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dastur-atomic-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var path = Path.Combine(dir, "skill.json");
            AtomicFile.Write(path, "the version that works");

            // Something in the way of the write, which is what a full disk or a locked folder looks like from here. It
            // has to be in the way of the name this write uses, so the write is put back on the shared temporary name
            // the checks use for exactly this - a unique one cannot be blocked in advance by anybody, which is the point.
            Directory.CreateDirectory(path + AtomicFile.Suffix);
            Environment.SetEnvironmentVariable("DASTUR_ATOMIC_TEMP", "fixed");
            try
            {
                Assert.ThrowsAny<Exception>(() => AtomicFile.Write(path, "the version that does not"));
            }
            finally
            {
                Environment.SetEnvironmentVariable("DASTUR_ATOMIC_TEMP", null);
            }

            // The file a person's skill is in is the one that was there before: a failed save is not a lost skill.
            Assert.Equal("the version that works", File.ReadAllText(path));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void A_fault_is_written_where_somebody_can_read_it_afterwards()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-crash-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var wrote = CrashLog.Write(root, "the window's own thread", new InvalidOperationException("the disk went away"));

            Assert.True(wrote);
            var log = CrashLog.Read(root);
            Assert.Contains("the window's own thread", log);
            Assert.Contains("InvalidOperationException", log);
            Assert.Contains("the disk went away", log);
            // The time is in it, because "it stopped" without a when is not a report.
            Assert.Matches(@"\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}", log);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void Writing_the_log_never_throws_even_when_it_cannot_write()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-crash-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            // A file where the folder should be: every write below it fails.
            File.WriteAllText(root, "not a folder");

            var wrote = CrashLog.Write(root, "a thread of its own", new Exception("nothing can be written here"));

            // It says it did not land, and it does not take the program down while reporting the fault it was given.
            Assert.False(wrote);
        }
        finally
        {
            try { File.Delete(root); } catch { }
        }
    }

    [Fact]
    public void The_log_does_not_grow_forever()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-crash-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var filler = new string('x', 4096);
            for (var i = 0; i < (CrashLog.MaxBytes / 4096) + 4; i++)
                CrashLog.Write(root, "filling it up " + i + " " + filler, null);

            var path = CrashLog.PathFor(root);
            Assert.True(new FileInfo(path).Length <= CrashLog.MaxBytes + 8192, $"the log is {new FileInfo(path).Length} bytes");
            // And the one before it was kept rather than thrown away.
            Assert.True(File.Exists(Path.Combine(root, CrashLog.OldFileName)));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
