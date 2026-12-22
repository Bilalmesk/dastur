using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using Dastur.App;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Input;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Targeting;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The watch, proved on a real window: the switch in the page turns it on, a real hand does the same task three times
/// in another program, and the window has to offer to keep it - and keep it when the offer is accepted.
///
/// This is the one feature that watches what a person does, so the checks are about the two things that make that
/// acceptable: it is off until it is turned on, and it offers rather than acts. Both are proved here, and the offer is
/// proved to be the task that was actually repeated, not a card that says something happened.
///
/// The second test runs the same flow in Arabic, because the language rule is that the language decides and the watch
/// card is the newest surface it has to hold on. It also takes the picture of that card, at the size the window is,
/// from the run that proved it rather than from a mock.
/// </summary>
[Collection("desktop")]
public class ObserveTests
{
    private readonly ITestOutputHelper _out;

    public ObserveTests(ITestOutputHelper output) => _out = output;

    private static string TargetExe => Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");

    private const string ShotVariable = "DASTUR_WATCH_SHOT";

    /// <summary>What the page said, with the JSON quotes taken off: ExecuteScriptAsync answers with a JSON string.</summary>
    private static string Said(string json)
    {
        var text = json.Trim();
        if (text.Length >= 2 && text[0] == '"')
            return System.Text.Json.JsonSerializer.Deserialize<string>(text) ?? "";
        return text;
    }

    private static bool HasArabic(string text) => text.Any(c => c >= '\u0600' && c <= '\u06FF');

    private static Skill Seed()
    {
        var window = new WindowInfo { Process = "notepad", Title = "Untitled - Notepad" };
        var body = new ElementTarget { Process = "notepad", ControlType = "Edit", Name = "Text editor", AutomationId = "15" };
        var save = new ElementTarget { Process = "notepad", ControlType = "Button", Name = "Save", AutomationId = "save" };
        var recording = new Recording
        {
            Machine = "test",
            StartedAt = DateTimeOffset.UtcNow,
            Events =
            {
                new RecordedEvent { TsMs = 0, Kind = EventKind.Launch, Process = "notepad.exe" },
                new RecordedEvent { TsMs = 10, Kind = EventKind.KeyText, Element = body, Text = "hello", Window = window },
                new RecordedEvent { TsMs = 20, Kind = EventKind.Click, Element = save, Window = window },
            },
        };
        return new SkillCompiler().Compile(recording, new CompileOptions { Name = "Save a note" });
    }

    private static FoundElement WaitFor(ElementTarget want, UiaResolver resolver, int timeoutMs = 20_000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            var match = ElementMatcher.Choose(want, resolver.Find(want));
            if (match.Status == MatchStatus.Unique && match.Element is not null) return match.Element;
            Thread.Sleep(150);
        }

        throw new TimeoutException($"the window never showed {want.Describe()}");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    /// <summary>
    /// Puts the other program in front, the way a person switching to it does. The window under test is on top of it,
    /// and a click at the right coordinates with the wrong window in front lands on the wrong window - which is how a
    /// taught skill once came out with no button in it.
    /// </summary>
    private static void BringTargetToFront()
    {
        var target = Process.GetProcessesByName("Dastur.TestTarget").FirstOrDefault();
        if (target is not null && target.MainWindowHandle != IntPtr.Zero)
            SetForegroundWindow(target.MainWindowHandle);
    }

    [Fact]
    public Task The_watch_is_off_until_asked_then_offers_the_task_it_saw_three_times_and_keeps_it() =>
        RunAsync("en", null);

    /// <summary>
    /// The same watch, in Arabic, with the picture of what a person would see. The words on the switch and on the card
    /// have to be Arabic, because the rule is that the language decides and this is the newest surface that has to obey
    /// it - and a picture of the real card is worth more than a list of strings.
    /// </summary>
    [Fact]
    public Task The_watch_card_and_switch_are_Arabic_and_the_card_is_photographed() =>
        RunAsync("ar", Environment.GetEnvironmentVariable(ShotVariable));

    private async Task RunAsync(string lang, string? shotPath)
    {
        foreach (var leftover in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { leftover.Kill(true); leftover.WaitForExit(3000); } catch { }
        }

        var root = Path.Combine(Path.GetTempPath(), "dastur-observe-" + Guid.NewGuid().ToString("n")[..8]);
        var library = new SkillLibrary(root);
        library.Save(Seed());

        MainForm? form = null;
        Exception? failure = null;
        var opened = new ManualResetEventSlim();
        var closed = new ManualResetEventSlim();

        var thread = new Thread(() =>
        {
            try
            {
                ApplicationConfiguration.Initialize();
                // The gap a person's ninety seconds gives is shortened for the check and nothing else: it is the same
                // setting the app reads, not a second path through the code.
                form = new MainForm(library, observeGapMs: 1_200, lang: lang);
                form.Shown += (_, _) => opened.Set();
                Application.Run(form);
            }
            catch (Exception ex)
            {
                failure = ex;
                opened.Set();
            }
            finally
            {
                closed.Set();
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

            // The page draws the switch from the app's state, so waiting for the switch is waiting for the page.
            var drewAfter = WaitForPage(form!, "String(document.getElementById('watchToggle').dataset.on)", v => v is "true" or "false",
                60_000, "the page never drew the watch switch");
            _out.WriteLine($"the page drew the switch {drewAfter} ms after the window opened");

            // Off until someone presses it. This is the first of the two things that make watching acceptable, and it
            // is the one that would be silent if it were wrong.
            Assert.Equal("false", Said(await form!.ScriptAsync("String(document.getElementById('watchToggle').dataset.on)")));
            Assert.False(form.Watching, "the watch was running before anyone turned it on");
            var offText = Said(await form.ScriptAsync("document.getElementById('watchText').innerText"));
            _out.WriteLine("the switch said, while off: " + offText);

            await form.ScriptAsync("document.getElementById('watchToggle').click()");
            var onAfter = WaitForPage(form, "String(document.getElementById('watchToggle').dataset.on)", v => v == "true",
                15_000, "pressing the watch switch did not turn it on");
            _out.WriteLine($"the switch turned on {onAfter} ms after the press");
            Assert.True(form.Watching, "the page said the watch was on and the app was not watching");

            var onText = Said(await form.ScriptAsync("document.getElementById('watchText').innerText"));
            Assert.NotEqual(offText, onText);
            if (lang == "ar")
            {
                Assert.True(HasArabic(offText), "the switch's line is not in Arabic in an Arabic window: " + offText);
                Assert.True(HasArabic(onText), "the switch's line is not in Arabic once it is on: " + onText);
            }

            // The same task three times, by a real hand, in another program: type into the field, press Save.
            new WinDesktop().Launch(TargetExe);
            using var resolver = new UiaResolver();
            var body = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" };
            var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" };
            var input = new WinInput();
            var rounds = 3;

            for (var round = 1; round <= rounds; round++)
            {
                BringTargetToFront();
                Thread.Sleep(200);
                var field = WaitFor(body, resolver);
                Assert.True(resolver.Focus(field, out var focused), "could not put the cursor in the field: " + focused);
                Thread.Sleep(150);
                input.TypeText("note " + round);
                Thread.Sleep(200);

                var button = WaitFor(save, resolver);
                var bounds = button.Target.LastBounds;
                Assert.NotNull(bounds);
                input.Click(bounds!.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
                _out.WriteLine($"round {round} of the task done");

                // Longer than the gap the app was given, so each round is one task and not three parts of one.
                Thread.Sleep(1_800);
            }

            var offeredAfter = WaitForPage(form, "document.getElementById('offer').hidden === false ? 'shown' : 'hidden'",
                v => v == "shown", 45_000,
                $"the watch saw the same task {rounds} times and never offered to keep it");
            var title = Said(await form.ScriptAsync("document.getElementById('offerTitle').innerText"));
            var name = Said(await form.ScriptAsync("document.getElementById('offerName').innerText"));
            var why = Said(await form.ScriptAsync("document.getElementById('offerWhy').innerText"));
            _out.WriteLine($"the card appeared {offeredAfter} ms after the last round: {title} {name} - {why}");

            // The card has to be about this task, three times over: a card that says something happened is not a
            // suggestion a person can act on.
            Assert.Contains(rounds.ToString(), why);
            Assert.False(string.IsNullOrWhiteSpace(title));
            Assert.False(string.IsNullOrWhiteSpace(name), "the card does not name the task it is offering");
            Assert.NotEmpty(form.Offered);

            if (lang == "ar")
            {
                Assert.True(HasArabic(title), "the card's title is not in Arabic in an Arabic window: " + title);
                // The name is the person's own, so it is whatever they called it - but it has to arrive whole, on its
                // own line, rather than split across the question by the bidi algorithm.
                Assert.DoesNotContain("\n", name);
                Assert.False(string.IsNullOrWhiteSpace(name), "the Arabic card does not name the task it is offering");
                Assert.True(HasArabic(why), "the card's line is not in Arabic in an Arabic window: " + why);
                var keep = Said(await form.ScriptAsync("document.getElementById('offerKeep').innerText"));
                var notNow = Said(await form.ScriptAsync("document.getElementById('offerNot').innerText"));
                Assert.True(HasArabic(keep), "the Keep button is not in Arabic: " + keep);
                Assert.True(HasArabic(notNow), "the Not now button is not in Arabic: " + notNow);
                _out.WriteLine($"the card's buttons say: {keep} / {notNow}");
            }

            if (shotPath is not null) Photograph(form, shotPath);

            // Accepting it puts it on the shelf. The count comes from the page, so this is what a person would see.
            var before = int.Parse(Said(await form.ScriptAsync("String(state.skills.length)")));
            var beforeNames = System.Text.Json.JsonSerializer.Deserialize<List<string>>(
                Said(await form.ScriptAsync("JSON.stringify(state.skills.map(s => s.name))"))) ?? new List<string>();
            await form.ScriptAsync("document.getElementById('offerKeep').click()");
            var waited = WaitForPage(form, "String(state.skills.length)", v => int.TryParse(v, out var n) && n == before + 1,
                20_000, $"pressing Keep did not put the offered skill on the shelf (it had {before} skills)");
            var after = Said(await form.ScriptAsync("String(state.skills.length)"));
            _out.WriteLine($"the shelf went from {before} to {after} skills, {waited} ms after the press");

            // The skill the person now has has to be the one the card named, and it has to say where it came from.
            var names = Said(await form.ScriptAsync("JSON.stringify(state.skills.map(s => s.name))"));
            var newNames = System.Text.Json.JsonSerializer.Deserialize<List<string>>(names) ?? new List<string>();
            var added = newNames.FirstOrDefault(n => !beforeNames.Contains(n));
            _out.WriteLine($"the skill added to the shelf: {added}");
            Assert.False(string.IsNullOrWhiteSpace(added), "no new skill name appeared on the shelf");
            Assert.Contains(added!, name);

            var kept = Directory.EnumerateFiles(library.Root, "*.json")
                .Select(File.ReadAllText)
                .Count(text => text.Contains("\"origin\": \"observed\"", StringComparison.OrdinalIgnoreCase));
            _out.WriteLine($"skills on disk that say they came from watching: {kept}");
            Assert.Equal(1, kept);

            Assert.Equal("hidden", Said(await form.ScriptAsync("document.getElementById('offer').hidden ? 'hidden' : 'shown'")));

            // And off again. A switch that says it stopped has to stop: one more round of the same task must not
            // produce a card.
            await form.ScriptAsync("document.getElementById('watchToggle').click()");
            WaitForPage(form, "String(document.getElementById('watchToggle').dataset.on)", v => v == "false",
                15_000, "pressing the switch again did not turn the watch off");
            Assert.False(form.Watching, "the page said the watch was off and the app was still watching");

            BringTargetToFront();
            Thread.Sleep(200);
            var lastField = WaitFor(body, resolver);
            resolver.Focus(lastField, out _);
            input.TypeText("note 4");
            var lastButton = WaitFor(save, resolver);
            var lastBounds = lastButton.Target.LastBounds!;
            input.Click(lastBounds.X + lastBounds.Width / 2, lastBounds.Y + lastBounds.Height / 2);
            Thread.Sleep(3_500);

            Assert.Equal("hidden", Said(await form.ScriptAsync("document.getElementById('offer').hidden ? 'hidden' : 'shown'")));
            _out.WriteLine("with the switch off, another round produced no card");
        }
        finally
        {
            try { form?.BeginInvoke(new Action(() => form.Quit())); } catch { }
            closed.Wait(TimeSpan.FromSeconds(20));
            foreach (var leftover in Process.GetProcessesByName("Dastur.TestTarget"))
            {
                try { leftover.Kill(true); } catch { }
            }
        }
    }

    /// <summary>
    /// The window as it is, at the size it is, from the run that just proved the card. The window comes to the front
    /// first, because a picture of whatever is on top of it proves nothing about it.
    /// </summary>
    private void Photograph(MainForm form, string path)
    {
        var bounds = Rectangle.Empty;
        form.Invoke(new Action(() =>
        {
            form.Activate();
            form.BringToFront();
            bounds = form.Bounds;
        }));
        Thread.Sleep(700);

        using var bitmap = new Bitmap(bounds.Width, bounds.Height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        }

        bitmap.Save(path, ImageFormat.Png);
        var size = new FileInfo(path).Length;
        _out.WriteLine($"the Arabic card was photographed to {path} ({bounds.Width}x{bounds.Height}, {size} bytes)");
        Assert.True(size > 20_000, $"the picture is only {size} bytes, which is a blank window");
    }

    /// <summary>
    /// Asks the page the same question until it answers yes, and says how long that took. Every wait here is on a
    /// condition the page itself reports, so a slow machine makes the check slower rather than wrong.
    /// </summary>
    private static int WaitForPage(MainForm form, string js, Func<string, bool> done, int timeoutMs, string failure)
    {
        var clock = Stopwatch.StartNew();
        string said = "";
        while (clock.ElapsedMilliseconds < timeoutMs)
        {
            try
            {
                said = Said(form.ScriptAsync(js).GetAwaiter().GetResult());
            }
            catch (Exception ex)
            {
                // The page is not there yet: that is a wait, not a failure, and the sentence below is the one that has
                // to explain what never happened.
                said = "(" + ex.GetType().Name + ": " + ex.Message + ")";
            }

            if (done(said)) return (int)clock.ElapsedMilliseconds;
            Thread.Sleep(200);
        }

        throw new TimeoutException($"{failure} (the page last said: {said}; the watch said: " +
                                   string.Join(" | ", form.WatchNotes.TakeLast(6)) + ")");
    }
}
