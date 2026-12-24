using Dastur.Core.Library;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The index is one file holding every hotkey and every timetable a person has set, and a change to it is read, change,
/// write. Two programs changing it at once used to leave the loser's change in neither file, with nothing said - a key
/// that does not work the next morning and no reason anywhere. These tests hold the shape of the fix: a change is made
/// with the library to itself, and a write inside a change does not wait for the change that called it.
/// </summary>
public class LibraryLockTests
{
    private static string Dir(string what) =>
        Path.Combine(Path.GetTempPath(), "dastur-lock-" + what + "-" + Guid.NewGuid().ToString("n")[..8]);

    private static Skill ASkill(string id) => new()
    {
        Id = id,
        Name = id,
        Steps = { new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe" } },
    };

    /// <summary>
    /// Eight writers, twenty-five changes each: two hundred hotkeys, none of which may be missing afterwards. Without
    /// the lock this is the test that fails - each writer writes back a snapshot taken before the others' changes.
    /// </summary>
    [Fact]
    public void Every_change_survives_when_several_threads_change_the_index_at_once()
    {
        var root = Dir("threads");
        try
        {
            var library = new SkillLibrary(root);
            var writers = 8;
            var each = 25;

            var threads = Enumerable.Range(0, writers).Select(w => new Thread(() =>
            {
                for (var i = 0; i < each; i++)
                    library.SetHotkey($"skill-{w}-{i}", $"ctrl+alt+shift+{w}{(char)('a' + i % 26)}");
            })).ToList();

            foreach (var thread in threads) thread.Start();
            foreach (var thread in threads) Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "a writer never finished");

            var index = library.ReadIndex();
            var missing = new List<string>();
            for (var w = 0; w < writers; w++)
                for (var i = 0; i < each; i++)
                {
                    var id = $"skill-{w}-{i}";
                    if (!index.Hotkeys.Values.Contains(id)) missing.Add(id);
                }

            Assert.True(missing.Count == 0,
                $"{missing.Count} of {writers * each} hotkeys were lost by writers changing the index at the same time: " +
                string.Join(", ", missing.Take(5)));
            Assert.Equal(writers * each, index.Hotkeys.Count);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// The write inside a change happens while the library is already held by that change. If the lock were not
    /// re-entrant on one thread, every change would wait for itself for ten seconds and then write anyway - a slow
    /// program that looks like a working one, which is the worst shape a fault can take.
    /// </summary>
    [Fact]
    public void A_write_inside_a_change_does_not_wait_for_the_change_that_called_it()
    {
        var root = Dir("reentry");
        try
        {
            var library = new SkillLibrary(root);
            library.Save(ASkill("one"));

            var clock = System.Diagnostics.Stopwatch.StartNew();
            library.UpdateIndex(index =>
            {
                index.Hotkeys["ctrl+alt+1"] = "one";
                library.WriteIndex(index);
            });
            clock.Stop();

            Assert.True(clock.ElapsedMilliseconds < 2000,
                $"changing the index and writing inside it took {clock.ElapsedMilliseconds} ms, so the write waited for the change");
            Assert.Equal("ctrl+alt+1", library.HotkeyFor("one"));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// A history is appended to on every run and rewritten when it grows past what it keeps. A rewrite landing inside
    /// another process's append takes that run away, so both happen under the library's lock - and it has to be the
    /// library's lock and not one of the history folder's own, or an import's write to the index and a run's append
    /// would still overlap.
    /// </summary>
    [Fact]
    public void A_run_is_not_appended_while_another_program_holds_the_library()
    {
        var root = Dir("history");
        try
        {
            var library = new SkillLibrary(root);
            var skill = ASkill("one");
            library.Save(skill);
            var history = new Dastur.Core.History.SkillHistory(Path.Combine(library.Root, "history"));

            var appended = new ManualResetEventSlim();
            Thread? writer = null;
            using (LibraryLock.Enter(library.Root))
            {
                writer = new Thread(() =>
                {
                    history.Append(skill, new Dastur.Core.Replay.RunResult { Verified = true, TotalMs = 5 },
                        DateTimeOffset.UtcNow, "a Windows PC");
                    appended.Set();
                });
                writer.Start();
                Thread.Sleep(400);
                Assert.False(appended.IsSet,
                    "a run was written to the history while the library was held, so the append is not under the library's lock");
            }

            Assert.True(appended.Wait(TimeSpan.FromSeconds(10)), "the run was never written once the library was let go");
            Assert.Single(history.Read(skill.Id));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
