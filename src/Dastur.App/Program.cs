using Dastur.Core.Library;

namespace Dastur.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // The library is wherever the command line puts it, so the window and the CLI always show the same skills.
        var asked = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : null;
        var root = asked ?? SkillLibrary.DefaultRoot();
        // A folder somebody named and that is not there is not the same thing as the usual folder on a first run. The
        // window used to treat both the same way: it wrote a sample skill into the path and carried on, so a person who
        // moved their library, or whose folder was on a drive that is not plugged in, got an empty shelf with one sample
        // on it and nothing anywhere saying their own work was somewhere else.
        var missingRoot = asked is not null && !Directory.Exists(asked) ? asked : null;

        // Nothing that goes wrong in this program is allowed to happen silently. A fault on the window's thread is
        // written down and the window keeps going; a fault on a thread of its own is written down before the process
        // ends. Either way there is a file in the library afterwards instead of "it stopped".
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Dastur.Core.Store.CrashLog.Write(root, "the window's own thread", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Dastur.Core.Store.CrashLog.Write(root, "a thread of its own", e.ExceptionObject as Exception);

        var captureTo = Arg(args, "--selftest");
        var liveDemo = args.Contains("--live");
        // A picture taken after a run has finished rather than while one is going. The Arabic panel's decision line is
        // only there once the run has ended, and reading it before that is how the count came out zero.
        var panelAfterRun = args.Contains("--panel-after-run");
        // The switch for a control Windows cannot describe: run the skill again and let the step that stopped use the
        // place it was recorded at. The check runs it twice, without and with.
        var positionTo = Arg(args, "--selfposition");

        // The edit check drives the window the way a person does: the page posts the same messages a click posts, and
        // the app has to do the work on disk. A picture cannot show that a file is gone; this can.
        var editTo = Arg(args, "--selfedit");
        var askTo = Arg(args, "--selfask");
        // The goal can come from a file as well as from the command line: a sentence with quotes in it survives a
        // file and does not survive being re-quoted by whoever launched the app.
        var teachTo = Arg(args, "--selfteach");
        var refuseTo = Arg(args, "--selfrefuse");
        var ceilingTo = Arg(args, "--selfceiling");
        var saveTo = Arg(args, "--selfsave");
        var notifyTo = Arg(args, "--selfnotify");
        var windowFailTo = Arg(args, "--selfwindowfail");
        var secretTo = Arg(args, "--selfsecret");
        var assertTo = Arg(args, "--selfassert");
        var presentTo = Arg(args, "--selfpresent");
        var textTo = Arg(args, "--selftext");
        var windowAssertTo = Arg(args, "--selfwindowassert");
        var processTo = Arg(args, "--selfprocess");
        var fileTo = Arg(args, "--selffile");
        var nearTo = Arg(args, "--selfnear");
        var whereTo = Arg(args, "--selfwhere");
        var byIdTo = Arg(args, "--selfbyid");
        var byNameTo = Arg(args, "--selfbyname");
        var movedTo = Arg(args, "--selfmoved");
        var windowMovedTo = Arg(args, "--selfwindowmoved");
        var windowRightTo = Arg(args, "--selfwindowright");
        var learnedTo = Arg(args, "--selflearned");
        var waitingTo = Arg(args, "--selfwaiting");
        var helpTo = Arg(args, "--selfhelp");
        var shelfTo = Arg(args, "--selfshelf");
        // The card for a run that cannot say it worked: the one thing a person sees of the three verdicts.
        var verdictTo = Arg(args, "--selfverdict");
        var freshTo = Arg(args, "--selffresh");
        var narrowTo = Arg(args, "--selfnarrow");
        // The shelf with nothing on it: the state a person meets when the sample could not be written, or after they have
        // deleted the last skill. Nothing has ever read it.
        var emptyTo = Arg(args, "--selfempty");
        // A check that needs an empty shelf asks for one, rather than deleting the sample the app has just written for the
        // person it is pretending to be.
        var noSeed = args.Contains("--no-seed");
        // A task typed in words that a model answers and the app keeps: the Ask view's success path, which no run on the
        // runner has ever reached, because the stub model every leg uses answers the same way to every question.
        var askKeptTo = Arg(args, "--selfaskkept");
        // Where a check reads the note back from, and what it expects to find there. A leg that asks a real model
        // cannot take either from the kept skill: the model may pick a control that exists and is the wrong one, and
        // then there is no kept skill at all - which is exactly the case the read-back exists to catch.
        var readbackProcess = Arg(args, "--readback-process");
        var readbackExpect = Arg(args, "--readback-expect");
        // More than one field, and what each was asked to hold. A one-field read-back answers "are the words there",
        // which a run that puts both sets of words in the first field passes. Two fields have to answer "which field got
        // which words", so each is named here with its own words: --readback-field "Title=hello".
        // The same fields can come from a file, one "Name=words" per line, and that is the form the installer uses:
        // Start-Process joins its arguments with spaces and quotes none of them, so a value with a space in it arrives
        // as two arguments and the field is asked for half its words. That happened on the first run of this leg -
        // "Body=from the demo" was read as "Body=from" - and the run was graded against a value the leg never meant.
        var readbackFields = new List<(string Name, string Expected)>();
        var readbackFieldsFile = Arg(args, "--readback-fields-file");
        if (readbackFieldsFile is not null && File.Exists(readbackFieldsFile))
        {
            foreach (var line in File.ReadAllLines(readbackFieldsFile))
            {
                var split = line.IndexOf('=');
                if (split <= 0) continue;
                readbackFields.Add((line[..split].Trim(), line[(split + 1)..]));
            }
        }
        for (var at = 0; at < args.Length - 1; at++)
        {
            if (args[at] != "--readback-field") continue;
            var pair = args[at + 1];
            var split = pair.IndexOf('=');
            if (split <= 0) continue;
            readbackFields.Add((pair[..split], pair[(split + 1)..]));
        }
        var backgroundTo = Arg(args, "--selfbackground");
        // A library that is deleted and put back while the window is open: the shelf has to follow it, and a watcher on
        // the folder that went away never fires again.
        var watchTo = Arg(args, "--selfwatch");
        // Says the page has drawn, and stays open: a picture of the window has to be taken after the page is there, and
        // a blank white window is perfectly still, so "the screen stopped changing" is not the same as "it has drawn".
        var shownTo = Arg(args, "--shown");
        // Which view a picture is taken of. The shelf, Ask and Activity are three different screens, and only the
        // shelf has ever been photographed.
        var viewTo = Arg(args, "--view");
        var lang = Arg(args, "--lang");
        // Which language the machine speaks, for the check: an English runner cannot otherwise prove that a fresh
        // install on an Arabic Windows opens in Arabic.
        var machineLang = Arg(args, "--machine-lang");
        var trayTo = Arg(args, "--tray");
        // Whether a newer Dastur exists: the window asks a plain file in the repository when it opens. The check points
        // it at a file of its own, so the runner proves the window's behaviour without the network deciding.
        var updateUrl = Arg(args, "--update-url");
        var updateTo = Arg(args, "--selfupdate");
        // For the check: a fault thrown on the window's thread on purpose, to prove that it is written down and that the
        // window survives it. Nothing else uses it.
        var crashOnPurpose = args.Contains("--crash-on-purpose");
        var goal = Arg(args, "--goal");
        var goalFile = Arg(args, "--goal-file");
        if (goalFile is not null && File.Exists(goalFile)) goal = File.ReadAllText(goalFile).Trim();
        // How long a pause ends one task while watching, for the check: a person waits ninety seconds between tasks
        // and a check cannot, and the number that decides it should be a setting rather than a special case in the code.
        var observeGap = Arg(args, "--observe-gap-ms") is { } gapText && int.TryParse(gapText, out var gapMs) ? gapMs : (int?)null;
        // Every switch a check drives is a self-test, and a self-test gets its own WebView2 profile directory: one
        // directory belongs to one process at a time, and a leftover instance from an earlier check would otherwise make
        // the next window load no page at all.
        var selfTest = args.Any(a => a.StartsWith("--self", StringComparison.Ordinal) ||
                                     a is "--shown" or "--tray" or "--live" or "--panel-after-run" or "--capture-budget-seconds");
        var form = new MainForm(new SkillLibrary(root), captureTo, liveDemo, editTo, askTo, goal, teachTo, backgroundTo, watchTo, shownTo, viewTo, lang, trayTo,
            Arg(args, "--stub-model"), observeGap, machineLang, updateUrl, updateTo, crashOnPurpose,
            // The size a check asks for: a person's window is whatever their screen gives them, and the sizes nobody
            // measured are the ones they use.
            Arg(args, "--size") is { } sizeText ? SizeOf(sizeText) : null,
            // Only for the measurement of a size below the floor the window is allowed to be. A smaller window a person
            // could end up with is what the minimum exists to prevent, so it takes a second flag to ask for one.
            args.Contains("--ignore-minimum"),
            // The folder a person named that is not there, if there was one.
            missingRoot,
            panelAfterRun,
            positionTo, refuseTo, ceilingTo, saveTo, notifyTo, windowFailTo, secretTo, assertTo, presentTo, textTo, windowAssertTo, processTo, fileTo, nearTo, whereTo, selfTest, byIdTo, byNameTo, movedTo, windowMovedTo, windowRightTo, learnedTo, waitingTo, helpTo, shelfTo, verdictTo, freshTo, narrowTo, emptyTo, noSeed, askKeptTo,
            readbackProcess, readbackExpect, readbackFields);

        if (editTo is not null)
        {
            var timeout = new System.Windows.Forms.Timer { Interval = 90_000 };
            timeout.Tick += (_, _) =>
            {
                timeout.Stop();
                File.WriteAllText(editTo + ".json", "{\"ok\":false,\"error\":\"the edit check did not finish within 90 seconds\"}");
                form.Quit();
            };
            timeout.Start();
        }

        if (backgroundTo is not null)
        {
            // The check drives four runs now: the key, the command line, the card refreshing itself, and one run cut
            // off by its ceiling. Its budget is the sum of those waits with room to spare, and it stays under the
            // installer's own deadline so a check that hangs reports itself rather than being killed by the job.
            var backgroundTimeout = new System.Windows.Forms.Timer { Interval = 240_000 };
            backgroundTimeout.Tick += (_, _) =>
            {
                backgroundTimeout.Stop();
                File.WriteAllText(backgroundTo + ".json", "{\"ok\":false,\"error\":\"the background check did not finish within 240 seconds\"}");
                form.Quit();
            };
            backgroundTimeout.Start();
        }

        if (updateTo is not null)
        {
            // Four asks, each waited for: a newer file, the same version, a broken one, and a newer one again. The bound
            // is those waits with room to spare, and it reports itself rather than being killed by the job.
            var updateTimeout = new System.Windows.Forms.Timer { Interval = 150_000 };
            updateTimeout.Tick += (_, _) =>
            {
                updateTimeout.Stop();
                File.WriteAllText(updateTo + ".json", "{\"ok\":false,\"error\":\"the update check did not finish within 150 seconds\"}");
                form.Quit();
            };
            updateTimeout.Start();
        }

        if (positionTo is not null)
        {
            // Two runs with a window's own waiting between them, and it reports itself rather than being killed.
            var positionTimeout = new System.Windows.Forms.Timer { Interval = 300_000 };
            positionTimeout.Tick += (_, _) =>
            {
                positionTimeout.Stop();
                File.WriteAllText(positionTo + ".json", "{\"ok\":false,\"error\":\"the position check did not finish within 300 seconds\"}");
                form.Quit();
            };
            positionTimeout.Start();
        }

        if (watchTo is not null)
        {
            var watchTimeout = new System.Windows.Forms.Timer { Interval = 90_000 };
            watchTimeout.Tick += (_, _) =>
            {
                watchTimeout.Stop();
                File.WriteAllText(watchTo + ".json", "{\"ok\":false,\"error\":\"the watch check did not finish within 90 seconds\"}");
                form.Quit();
            };
            watchTimeout.Start();
        }

        if (narrowTo is not null)
        {
            var narrowTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            narrowTimeout.Tick += (_, _) =>
            {
                narrowTimeout.Stop();
                File.WriteAllText(narrowTo + ".json", "{\"ok\":false,\"error\":\"the narrow-window check did not finish within 200 seconds\"}");
                form.Quit();
            };
            narrowTimeout.Start();
        }

        if (freshTo is not null)
        {
            var freshTimeout = new System.Windows.Forms.Timer { Interval = 120_000 };
            freshTimeout.Tick += (_, _) =>
            {
                freshTimeout.Stop();
                File.WriteAllText(freshTo + ".json", "{\"ok\":false,\"error\":\"the fresh-skill check did not finish within 120 seconds\"}");
                form.Quit();
            };
            freshTimeout.Start();
        }

        if (shelfTo is not null)
        {
            var shelfTimeout = new System.Windows.Forms.Timer { Interval = 120_000 };
            shelfTimeout.Tick += (_, _) =>
            {
                shelfTimeout.Stop();
                File.WriteAllText(shelfTo + ".json", "{\"ok\":false,\"error\":\"the shelf check did not finish within 120 seconds\"}");
                form.Quit();
            };
            shelfTimeout.Start();
        }

        if (verdictTo is not null)
        {
            var verdictTimeout = new System.Windows.Forms.Timer { Interval = 120_000 };
            verdictTimeout.Tick += (_, _) =>
            {
                verdictTimeout.Stop();
                File.WriteAllText(verdictTo + ".json", "{\"ok\":false,\"error\":\"the verdict card check did not finish within 120 seconds\"}");
                form.Quit();
            };
            verdictTimeout.Start();
        }

        if (helpTo is not null)
        {
            var helpTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            helpTimeout.Tick += (_, _) =>
            {
                helpTimeout.Stop();
                File.WriteAllText(helpTo + ".json", "{\"ok\":false,\"error\":\"the failed-step help check did not finish within 200 seconds\"}");
                form.Quit();
            };
            helpTimeout.Start();
        }

        if (waitingTo is not null)
        {
            var waitingTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            waitingTimeout.Tick += (_, _) =>
            {
                waitingTimeout.Stop();
                File.WriteAllText(waitingTo + ".json", "{\"ok\":false,\"error\":\"the waiting check did not finish within 200 seconds\"}");
                form.Quit();
            };
            waitingTimeout.Start();
        }

        if (learnedTo is not null)
        {
            var learnedTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            learnedTimeout.Tick += (_, _) =>
            {
                learnedTimeout.Stop();
                File.WriteAllText(learnedTo + ".json", "{\"ok\":false,\"error\":\"the learned-before check did not finish within 200 seconds\"}");
                form.Quit();
            };
            learnedTimeout.Start();
        }

        if (windowRightTo is not null)
        {
            var windowRightTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            windowRightTimeout.Tick += (_, _) =>
            {
                windowRightTimeout.Stop();
                File.WriteAllText(windowRightTo + ".json", "{\"ok\":false,\"error\":\"the window-right check did not finish within 200 seconds\"}");
                form.Quit();
            };
            windowRightTimeout.Start();
        }

        if (windowMovedTo is not null)
        {
            var windowMovedTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            windowMovedTimeout.Tick += (_, _) =>
            {
                windowMovedTimeout.Stop();
                File.WriteAllText(windowMovedTo + ".json", "{\"ok\":false,\"error\":\"the moved-window check did not finish within 200 seconds\"}");
                form.Quit();
            };
            windowMovedTimeout.Start();
        }

        if (movedTo is not null)
        {
            var movedTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            movedTimeout.Tick += (_, _) =>
            {
                movedTimeout.Stop();
                File.WriteAllText(movedTo + ".json", "{\"ok\":false,\"error\":\"the moved-window check did not finish within 200 seconds\"}");
                form.Quit();
            };
            movedTimeout.Start();
        }

        if (byNameTo is not null)
        {
            var byNameTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            byNameTimeout.Tick += (_, _) =>
            {
                byNameTimeout.Stop();
                File.WriteAllText(byNameTo + ".json", "{\"ok\":false,\"error\":\"the by-name check did not finish within 200 seconds\"}");
                form.Quit();
            };
            byNameTimeout.Start();
        }

        if (byIdTo is not null)
        {
            var byIdTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            byIdTimeout.Tick += (_, _) =>
            {
                byIdTimeout.Stop();
                File.WriteAllText(byIdTo + ".json", "{\"ok\":false,\"error\":\"the by-id check did not finish within 200 seconds\"}");
                form.Quit();
            };
            byIdTimeout.Start();
        }

        if (whereTo is not null)
        {
            var whereTimeout = new System.Windows.Forms.Timer { Interval = 200_000 };
            whereTimeout.Tick += (_, _) =>
            {
                whereTimeout.Stop();
                File.WriteAllText(whereTo + ".json", "{\"ok\":false,\"error\":\"the where-recorded check did not finish within 200 seconds\"}");
                form.Quit();
            };
            whereTimeout.Start();
        }

        if (nearTo is not null)
        {
            var nearTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            nearTimeout.Tick += (_, _) =>
            {
                nearTimeout.Stop();
                File.WriteAllText(nearTo + ".json", "{\"ok\":false,\"error\":\"the near-miss check did not finish within 180 seconds\"}");
                form.Quit();
            };
            nearTimeout.Start();
        }

        if (fileTo is not null)
        {
            var fileTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            fileTimeout.Tick += (_, _) =>
            {
                fileTimeout.Stop();
                File.WriteAllText(fileTo + ".json", "{\"ok\":false,\"error\":\"the file check did not finish within 180 seconds\"}");
                form.Quit();
            };
            fileTimeout.Start();
        }

        if (processTo is not null)
        {
            var processTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            processTimeout.Tick += (_, _) =>
            {
                processTimeout.Stop();
                File.WriteAllText(processTo + ".json", "{\"ok\":false,\"error\":\"the process check did not finish within 180 seconds\"}");
                form.Quit();
            };
            processTimeout.Start();
        }

        if (windowAssertTo is not null)
        {
            var windowAssertTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            windowAssertTimeout.Tick += (_, _) =>
            {
                windowAssertTimeout.Stop();
                File.WriteAllText(windowAssertTo + ".json", "{\"ok\":false,\"error\":\"the window assertion check did not finish within 180 seconds\"}");
                form.Quit();
            };
            windowAssertTimeout.Start();
        }

        if (textTo is not null)
        {
            var textTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            textTimeout.Tick += (_, _) =>
            {
                textTimeout.Stop();
                File.WriteAllText(textTo + ".json", "{\"ok\":false,\"error\":\"the text check did not finish within 180 seconds\"}");
                form.Quit();
            };
            textTimeout.Start();
        }

        if (presentTo is not null)
        {
            var presentTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            presentTimeout.Tick += (_, _) =>
            {
                presentTimeout.Stop();
                File.WriteAllText(presentTo + ".json", "{\"ok\":false,\"error\":\"the presence check did not finish within 180 seconds\"}");
                form.Quit();
            };
            presentTimeout.Start();
        }

        if (assertTo is not null)
        {
            var assertTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            assertTimeout.Tick += (_, _) =>
            {
                assertTimeout.Stop();
                File.WriteAllText(assertTo + ".json", "{\"ok\":false,\"error\":\"the assertion check did not finish within 180 seconds\"}");
                form.Quit();
            };
            assertTimeout.Start();
        }

        if (secretTo is not null)
        {
            // A timer, not a loop that sleeps: this runs before the window's message loop starts, so a sleep here is a
            // window that never opens. The check then wrote nothing at all and the leg failed with no report to read,
            // which is what happened the first time this was written.
            var secretTimeout = new System.Windows.Forms.Timer { Interval = 150_000 };
            secretTimeout.Tick += (_, _) =>
            {
                secretTimeout.Stop();
                if (File.Exists(secretTo + ".json")) return;
                File.WriteAllText(secretTo + ".json", "{\"ok\":false,\"error\":\"the secret-step check did not finish within 150 seconds\"}");
                form.Quit();
            };
            secretTimeout.Start();
        }
        if (windowFailTo is not null)
        {
            var windowFailTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            windowFailTimeout.Tick += (_, _) =>
            {
                windowFailTimeout.Stop();
                File.WriteAllText(windowFailTo + ".json", "{\"ok\":false,\"error\":\"the window-failure check did not finish within 180 seconds\"}");
                form.Quit();
            };
            windowFailTimeout.Start();
        }

        if (notifyTo is not null)
        {
            var notifyTimeout = new System.Windows.Forms.Timer { Interval = 120_000 };
            notifyTimeout.Tick += (_, _) =>
            {
                notifyTimeout.Stop();
                File.WriteAllText(notifyTo + ".json", "{\"ok\":false,\"error\":\"the notification check did not finish within 120 seconds\"}");
                form.Quit();
            };
            notifyTimeout.Start();
        }

        if (saveTo is not null)
        {
            var saveTimeout = new System.Windows.Forms.Timer { Interval = 120_000 };
            saveTimeout.Tick += (_, _) =>
            {
                saveTimeout.Stop();
                File.WriteAllText(saveTo + ".json", "{\"ok\":false,\"error\":\"the save check did not finish within 120 seconds\"}");
                form.Quit();
            };
            saveTimeout.Start();
        }

        if (ceilingTo is not null)
        {
            var ceilingTimeout = new System.Windows.Forms.Timer { Interval = 180_000 };
            ceilingTimeout.Tick += (_, _) =>
            {
                ceilingTimeout.Stop();
                File.WriteAllText(ceilingTo + ".json", "{\"ok\":false,\"error\":\"the ceiling check did not finish within 180 seconds\"}");
                form.Quit();
            };
            ceilingTimeout.Start();
        }

        if (refuseTo is not null)
        {
            var refuseTimeout = new System.Windows.Forms.Timer { Interval = 120_000 };
            refuseTimeout.Tick += (_, _) =>
            {
                refuseTimeout.Stop();
                File.WriteAllText(refuseTo + ".json", "{\"ok\":false,\"error\":\"the refusal check did not finish within 120 seconds\"}");
                form.Quit();
            };
            refuseTimeout.Start();
        }

        if (teachTo is not null)
        {
            var teachTimeout = new System.Windows.Forms.Timer { Interval = 240_000 };
            teachTimeout.Tick += (_, _) =>
            {
                teachTimeout.Stop();
                File.WriteAllText(teachTo + ".json", "{\"ok\":false,\"error\":\"the teach check did not finish within 240 seconds\"}");
                form.Quit();
            };
            teachTimeout.Start();
        }

        if (askTo is not null)
        {
            // The slowest real ask measured on a runner took 448 seconds, and the session stops itself at fifteen
            // minutes. This is the backstop above both: a check that hangs has to report itself, and it must not fire
            // before the window's own sentence can.
            var askTimeout = new System.Windows.Forms.Timer { Interval = 840_000 };
            askTimeout.Tick += (_, _) =>
            {
                askTimeout.Stop();
                File.WriteAllText(askTo + ".json", "{\"ok\":false,\"error\":\"the ask check did not finish within 14 minutes\"}");
                form.Quit();
            };
            askTimeout.Start();
        }

        if (captureTo is not null)
        {
            // The window proves it drew, writes the picture and one line about itself, then closes. The installer
            // run asks for this after installing, so "a window appeared" is never mistaken for "the app works".
            form.Captured += path => form.BeginInvoke(new Action(() =>
            {
                var report = path.EndsWith(".error.txt", StringComparison.Ordinal)
                    ? "{\"pageLoaded\":false,\"error\":\"" + Escape(File.Exists(path) ? File.ReadAllText(path) : "the page did not draw") + "\"}"
                    : "{\"pageLoaded\":true,\"cards\":" + (form.CardCount ?? -1) + ",\"seeded\":\"" + Escape(form.Seeded) + "\"" +
                      ",\"live\":" + (liveDemo ? "true" : "false") +
                      ",\"trayIcon\":\"" + Escape(form.TrayIconSource) + "\"" +
                      ",\"view\":\"" + Escape(form.ViewCaptured) + "\"" +
                      ",\"lang\":\"" + Escape(form.PageLanguage) + "\"" +
                      ",\"railAudit\":\"" + Escape(form.RailAudit) + "\"" +
                      ",\"headerActionsEnd\":\"" + Escape(form.HeaderActionsEndPx) + "\"" +
                      ",\"bands\":\"" + Escape(form.Bands) + "\"" +
                      ",\"addTile\":\"" + Escape(form.AddTile) + "\"" +
                      ",\"latinInArabic\":\"" + Escape(form.LatinInArabic) + "\"" +
                      ",\"stepSentences\":\"" + Escape(form.StepSentences) + "\"" +
                      ",\"panelEnglish\":\"" + Escape(form.PanelEnglish) + "\"" +
                      ",\"stringsAudit\":\"" + Escape(form.StringsAudit) + "\"" +
                      ",\"stringsAuditProbe\":\"" + Escape(form.StringsAuditProbe) + "\"" +
                      ",\"templateAudit\":\"" + Escape(form.TemplateAudit) + "\"" +
                      ",\"templateAuditProbe\":\"" + Escape(form.TemplateAuditProbe) + "\"" +
                      ",\"decisionLines\":\"" + Escape(form.DecisionLines) + "\"" +
                      ",\"decisionLineSays\":\"" + Escape(form.DecisionLineSays) + "\"" +
                      ",\"decisionMarkup\":\"" + Escape(form.DecisionMarkup) + "\"" +
                      ",\"panelRunSaid\":\"" + Escape(form.PanelRunSaid) + "\"" +
                      ",\"panelRefusedShown\":" + (form.PanelRefusedShown ? "true" : "false") +
                      ",\"panelRefusedSaid\":\"" + Escape(form.PanelRefusedSaid) + "\"" +
                      ",\"panelRunWaitMs\":" + form.PanelRunWaitMs +
                      ",\"panelChosen\":\"" + Escape(form.PanelChosen) + "\"" +
                      ",\"panelLinesBeforeRun\":\"" + Escape(form.PanelLinesBeforeRun) + "\"" +
                      ",\"panelRunStatus\":\"" + Escape(form.PanelRunStatus) + "\"" +
                      ",\"lastRunEvent\":\"" + Escape(form.LastRunEvent) + "\"" +
                      ",\"captureStage\":\"" + Escape(form.CaptureStage) + "\"" +
                      ",\"stateMs\":" + form.LastStateMs +
                      ",\"crashLogged\":" + (Dastur.Core.Store.CrashLog.Read(root).Contains("thrown on purpose") ? "true" : "false") +
                      ",\"langButton\":\"" + Escape(form.LangButton) + "\"" +
                      ",\"addTileCards\":\"" + Escape(form.AddTileCards) + "\"" +
                      ",\"shelfSub\":\"" + Escape(form.ShelfSub) + "\"" +
                      ",\"layoutAudit\":\"" + Escape(form.LayoutAudit) + "\"" +
                      ",\"layoutAuditProbe\":\"" + Escape(form.LayoutAuditProbe) + "\"" +
                      ",\"layoutAuditRestored\":\"" + Escape(form.LayoutAuditRestored) + "\"" +
                      ",\"layoutAuditLooked\":\"" + Escape(form.LayoutAuditLooked) + "\"" +
                      ",\"layoutAuditSeen\":" + (int.TryParse(form.LayoutAuditSeen, out var seen) ? seen : -1) +
                      ",\"layoutAuditProbeSeen\":" + (int.TryParse(form.LayoutAuditProbeSeen, out var probeSeen) ? probeSeen : -1) +
                      ",\"layoutAuditOldHead\":\"" + Escape(form.LayoutAuditOldHead) + "\"" +
                      ",\"layoutAuditRestoredHead\":\"" + Escape(form.LayoutAuditRestoredHead) + "\"" +
                      ",\"panelAgreesWithCard\":\"" + Escape(form.PanelAgreesWithCard) + "\"" +
                      ",\"pageErrors\":\"" + Escape(form.PageErrors) + "\"" +
                      ",\"viewFits\":\"" + Escape(form.ViewFits) + "\"" +
                      ",\"viewFitsProbe\":\"" + Escape(form.ViewFitsProbe) + "\"" +
                      ",\"pageErrorProbe\":\"" + Escape(form.PageErrorProbe) + "\"" +
                      ",\"liveBadge\":\"" + Escape(form.LiveBadge) + "\"" +
                      ",\"liveSteps\":\"" + Escape(form.LiveSteps) + "\"" +
                      ",\"liveRunButtonHidden\":\"" + Escape(form.LiveRunHidden) + "\"" +
                      ",\"windowWidth\":" + form.Width + ",\"windowHeight\":" + form.Height +
                      ",\"screenWidth\":" + (System.Windows.Forms.Screen.PrimaryScreen?.WorkingArea.Width ?? 0) +
                      ",\"screenHeight\":" + (System.Windows.Forms.Screen.PrimaryScreen?.WorkingArea.Height ?? 0) + "}";
                File.WriteAllText(captureTo + ".json", report);
                form.Quit();
            }));

            // A picture taken after a run has to wait for the run as well as the page, so its backstop is the page's
            // and the run's together, and it says which one it was waiting for rather than blaming the page.
            var captureBudgetMs = panelAfterRun ? 240_000 : 90_000;
            // The budget can be shortened from the command line so the give-up path itself can be proved on a runner:
            // a path that only runs when something hangs is a path nothing ever looks at, and it is the one that has to
            // be right on the day it fires.
            if (int.TryParse(Arg(args, "--capture-budget-seconds"), out var budgetSeconds) && budgetSeconds > 0)
                captureBudgetMs = budgetSeconds * 1000;
            var timeout = new System.Windows.Forms.Timer { Interval = captureBudgetMs };
            timeout.Tick += (_, _) =>
            {
                timeout.Stop();
                // A check that gives up has to say what it saw. The first time this fired (7f193bd, 25 Dec) the whole
                // record was one sentence, and nothing in the run could say whether the page never loaded, a step was
                // still waiting for a control, or a dialog was in front of the window - so the failure could not be
                // told apart from a slow machine. Now it photographs the screen it gave up on and writes down what the
                // window was showing at that moment.
                var saw = new System.Text.StringBuilder();
                saw.Append("{\"pageLoaded\":false,\"error\":\"");
                saw.Append(panelAfterRun
                    ? "the window did not finish a run and draw it within " + (captureBudgetMs / 1000) + " seconds"
                    : "the page did not draw within " + (captureBudgetMs / 1000) + " seconds");
                saw.Append("\",\"gaveUpOn\":\"").Append(panelAfterRun ? "the run and the panel under it" : "the page").Append('"');
                saw.Append(",\"view\":\"").Append(Escape(form.ViewCaptured)).Append('"');
                saw.Append(",\"liveBadge\":\"").Append(Escape(form.LiveBadge)).Append('"');
                saw.Append(",\"liveSteps\":\"").Append(Escape(form.LiveSteps)).Append('"');
                saw.Append(",\"panelRunStatus\":\"").Append(Escape(form.PanelRunStatus)).Append('"');
                saw.Append(",\"lastRunEvent\":\"").Append(Escape(form.LastRunEvent)).Append('"');
                saw.Append(",\"captureStage\":\"").Append(Escape(form.CaptureStage)).Append('"');
                // What the check was waiting for and whether the wait ever came back. Without these three lines a
                // give-up at "waiting for the run's record" reads as a run that never finished, and the run's own
                // last event may say it finished in seconds.
                saw.Append(",\"panelWaitSkillId\":\"").Append(Escape(form.PanelWaitSkillId)).Append('"');
                saw.Append(",\"panelWaitBegan\":\"").Append(Escape(form.PanelWaitBegan)).Append('"');
                saw.Append(",\"panelWaitEnded\":\"").Append(Escape(form.PanelWaitEnded)).Append('"');
                saw.Append(",\"panelWaitReturned\":").Append(form.PanelWaitReturned ? "true" : "false");
                saw.Append(",\"panelWaitExpired\":").Append(form.PanelWaitExpired ? "true" : "false");
                saw.Append(",\"historyIds\":\"").Append(Escape(form.HistoryIds)).Append('"');
                saw.Append(",\"pageErrors\":\"").Append(Escape(form.PageErrors)).Append('"');
                saw.Append(",\"stateMs\":").Append(form.LastStateMs);
                saw.Append(",\"foreground\":\"").Append(Escape(ForegroundTitle())).Append('"');
                saw.Append('}');
                File.WriteAllText(captureTo + ".json", saw.ToString());
                Photograph(captureTo + ".timeout.png");
                form.Quit();
            };
            timeout.Start();
        }

        Application.Run(form);
    }

    private static string? Arg(string[] args, string flag)
    {
        var i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    /// <summary>"800x660" as a size, or nothing when it is not two numbers.</summary>
    private static Size? SizeOf(string text)
    {
        var parts = text.ToLowerInvariant().Split('x');
        if (parts.Length != 2) return null;
        if (!int.TryParse(parts[0], out var width) || !int.TryParse(parts[1], out var height)) return null;
        return width < 200 || height < 200 ? null : new Size(width, height);
    }

    /// <summary>The whole screen, written where the job uploads its pictures. Best effort: a check that gave up is worth
    /// more with a picture, but not worth crashing for.</summary>
    private static void Photograph(string path)
    {
        try
        {
            var bounds = System.Windows.Forms.Screen.PrimaryScreen?.Bounds
                ?? new System.Drawing.Rectangle(0, 0, 1024, 768);
            using var bitmap = new System.Drawing.Bitmap(bounds.Width, bounds.Height);
            using (var g = System.Drawing.Graphics.FromImage(bitmap))
                g.CopyFromScreen(bounds.Location, System.Drawing.Point.Empty, bounds.Size);
            bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        catch
        {
            // No picture is not a reason to lose the sentence that says the check gave up.
        }
    }

    /// <summary>What is in front of the window, by title. A dialog is the thing that would stop a run without failing
    /// it, and its title is the one fact that tells that apart from a slow machine.</summary>
    private static string ForegroundTitle()
    {
        try
        {
            var handle = GetForegroundWindow();
            if (handle == IntPtr.Zero) return "";
            var text = new System.Text.StringBuilder(256);
            return GetWindowText(handle, text, text.Capacity) > 0 ? text.ToString() : "";
        }
        catch
        {
            return "";
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder text, int count);

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
}
