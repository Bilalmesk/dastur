using System.Diagnostics;
using Dastur.App;
using Dastur.Core.History;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// A key that arrives from outside the window has to work without a restart.
///
/// The window follows its folder: a skill imported from an archive, or given a key with `dastur hotkey` in a terminal,
/// appears on the shelf while the program is running. The keys did not follow it - the card showed "Ctrl Alt 6" and
/// nothing was listening for it, so pressing it did nothing until the program was closed and opened again. A key a person
/// can see and cannot press is worse than no key at all.
/// </summary>
[Collection("desktop")]
public class HotkeyOnDiskTests
{
    private readonly ITestOutputHelper _out;

    public HotkeyOnDiskTests(ITestOutputHelper output) => _out = output;

    private static Skill ASkill(string id) => new()
    {
        Id = id,
        Name = id,
        Steps =
        {
            new Step { Index = 0, Kind = StepKind.Wait, Wait = new WaitFor { Kind = WaitKind.Delay, Value = "150" }, Text = "wait Delay 150" },
        },
        Assertions = { new Assertion { Kind = AssertionKind.FileExists, Value = Path.Combine(Path.GetTempPath(), "dastur-never-written.txt") } },
    };

    [Fact]
    public void A_key_written_to_the_library_while_the_window_is_open_fires()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-hotkey-disk-" + Guid.NewGuid().ToString("n")[..8]);
        var library = new SkillLibrary(root);
        library.Save(ASkill("first"));

        MainForm? form = null;
        Exception? failure = null;
        var opened = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            try
            {
                ApplicationConfiguration.Initialize();
                form = new MainForm(library);
                form.Shown += (_, _) => opened.Set();
                Application.Run(form);
            }
            catch (Exception ex)
            {
                failure = ex;
                opened.Set();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        try
        {
            Assert.True(opened.Wait(TimeSpan.FromSeconds(60)), "the window never opened");
            Assert.Null(failure);
            Assert.NotNull(form);

            // The skill arrives the way one arrives from an archive: a file and an index entry, written by something that
            // is not the window.
            var second = new SkillLibrary(root);
            second.Save(ASkill("arrived"));
            var index = second.ReadIndex();
            index.Hotkeys["ctrl+alt+6"] = "arrived";
            second.WriteIndex(index);

            // The shelf shows the key, which means the window has read the change - that is the moment the listener has to
            // know about it too.
            var shownAfter = WaitForPage(form!, "(() => { const c = document.querySelector('.card h3'); return String(document.body.innerText.indexOf('Ctrl Alt 6') >= 0); })()",
                v => v == "true", 30_000, "the window never showed the key that was written to the library");
            _out.WriteLine($"the window showed the key {shownAfter} ms after it was written");

            // Give the listener the same moment the page had: the key is registered as part of reading the change.
            Thread.Sleep(500);
            new WinInput().PressKeys(new[] { "ctrl", "alt", "6" });

            var history = new SkillHistory(Path.Combine(root, "history"));
            var deadline = DateTime.UtcNow.AddSeconds(25);
            while (DateTime.UtcNow < deadline && history.Last("arrived", 5).Count == 0) Thread.Sleep(250);
            var runs = history.Last("arrived", 5);
            _out.WriteLine($"pressing Ctrl Alt 6 recorded {runs.Count} run(s)");
            Assert.NotEmpty(runs);
        }
        finally
        {
            try { form?.BeginInvoke(new Action(() => form.Quit())); } catch { }
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    private static int WaitForPage(MainForm form, string js, Func<string, bool> done, int timeoutMs, string failure)
    {
        var watch = Stopwatch.StartNew();
        var said = "";
        while (watch.ElapsedMilliseconds < timeoutMs)
        {
            try
            {
                said = form.ScriptAsync(js).GetAwaiter().GetResult().Trim();
                if (said.Length >= 2 && said[0] == '"') said = System.Text.Json.JsonSerializer.Deserialize<string>(said) ?? "";
            }
            catch (Exception ex)
            {
                // The page is not there yet: that is a wait, not a failure, and the sentence below is the one that has to
                // explain what never happened. The first version of this test did not catch it and failed in the first
                // second with "the page is not there yet", which is the window still opening.
                said = "(" + ex.GetType().Name + ": " + ex.Message + ")";
            }

            if (done(said)) return (int)watch.ElapsedMilliseconds;
            Thread.Sleep(150);
        }

        Assert.Fail($"{failure} (waited {watch.ElapsedMilliseconds} ms; the page last said: {said})");
        return -1;
    }
}
