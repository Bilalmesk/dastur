using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Dastur.Core.Compile;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Core.Targeting;
using Dastur.Windows;

namespace Dastur.Demo;

/// <summary>
/// The whole promise, once, in one run: a task done by hand is recorded, compiled to a skill, and replayed with no
/// model involved. Then the application it drives is changed the way an update changes one - the button it presses is
/// called something else and is somewhere else - and the same skill, unchanged, is replayed again. What recovers it is
/// a model, asked once, about one control; it never drives the mouse or the keyboard itself, and the run only counts
/// as healed because its own checks pass at the end.
///
/// Every stage takes a picture of the screen and every number in the report comes from this run. The last stage is the
/// one that matters: it reads the file the application wrote and compares it with the words that were typed, and
/// neither the file's contents nor the words come from the skill's own record. A skill that says it worked is not
/// evidence that anything was saved.
///
///     dotnet run --project src/Dastur.Demo
///
/// It writes into ./demo: demo-report.json, one picture per stage, the skill itself, and the file the application wrote.
/// The names are all prefixed because the run that proves this on a Windows machine puts them in a folder full of other
/// programs' evidence, and two files called report.json in one folder is how the wrong one gets read.
/// Exit code 0 means every stage held.
/// </summary>
internal static class Program
{
    /// <summary>The words typed into the application by hand. The outcome check compares against this, not the skill.</summary>
    private const string Note = "hello from the demo";

    /// <summary>What the button is called after the update. The demo knows it; the skill does not.</summary>
    private const string RenamedTo = "Store note";

    private static readonly List<Dictionary<string, object?>> Stages = new();
    private static string _out = "";
    private static int _pictures;
    private static int _showingPid;

    [STAThread]
    private static int Main(string[] args)
    {
        _out = Arg(args, "--out") ?? Path.Combine(Directory.GetCurrentDirectory(), "demo");
        Directory.CreateDirectory(_out);

        // Absolute, always. A path given on the command line is relative to wherever the shell that ran it happened to
        // be, and the second half of this program starts that file from a different call than the first half does - the
        // first version passed a relative path through and Windows answered "cannot find the file specified" about a
        // file that was there.
        var target = Arg(args, "--target") is { } given
            ? Path.GetFullPath(given)
            : Path.Combine(AppContext.BaseDirectory, "Dastur.TestTarget.exe");
        var skillFile = Path.Combine(_out, "demo-skill.json");
        var outputFile = Path.Combine(_out, "demo-target-output.txt");
        // The path the application writes to, set by the demo rather than taken from the skill: a check that asks the
        // skill where its own work landed is asking the thing under test to mark its own work.
        Environment.SetEnvironmentVariable("DASTUR_TARGET_OUT", outputFile);

        var report = new Dictionary<string, object?>
        {
            ["ok"] = false,
            ["startedAt"] = DateTimeOffset.UtcNow.ToString("o"),
            ["machine"] = Environment.MachineName,
            ["windows"] = Environment.OSVersion.VersionString,
            ["text"] = Note,
            ["target"] = target,
            ["skill"] = skillFile,
            ["said"] = "every number in this file came from a run on this machine; nothing here is a prediction",
            // A person who has a model set for the app gets the same stand-in here, on purpose: a run whose result
            // depends on what a model chose that day is not a run anyone can compare with the last one. Said rather
            // than left to be discovered.
            ["healModelSettingIgnored"] = Environment.GetEnvironmentVariable("DASTUR_HEAL_MODEL") ?? "",
        };

        Say($"driving {target}");
        Say($"writing into {_out}");

        try
        {
            KillTarget();

            // 1. Do the job once, with the same input a person gives: real keystrokes and a real click, observed the
            // way the recorder observes a person.
            var skill = Teach(target);
            Stage("1 teach", skill is not null,
                skill is null ? "the recording did not compile into a skill" : $"recorded {skill.Steps.Count} step(s) from real input",
                new() { ["steps"] = skill?.Steps.Select(s => s.Describe()).ToList() },
                "stage-1-teach", "the task just done by hand, and the line the application wrote");

            if (skill is null)
            {
                Finish(report);
                return 1;
            }

            // 2. What was recorded is a file, and the file is what runs from here on.
            SkillStore.Save(skill, skillFile);
            var problems = SkillStore.Validate(skill);
            var reloaded = SkillStore.Load(skillFile);
            var typed = reloaded.Steps.FirstOrDefault(s => s.Kind == StepKind.SetText);
            // The compiled skill is what this stage is about, so the picture is of it rather than of the same screen the
            // recording left behind.
            var shownSkill = ShowTheFile(skillFile);
            Stage("2 compile", problems.Count == 0 && typed?.Text == Note && reloaded.Steps.Any(s => s.Kind == StepKind.Invoke) && shownSkill,
                problems.Count == 0
                    ? $"{reloaded.Steps.Count} steps and {reloaded.Assertions.Count} check(s) written to {Path.GetFileName(skillFile)}"
                    : "the skill does not hold what was recorded: " + string.Join("; ", problems),
                new()
                {
                    ["steps"] = reloaded.Steps.Select(s => s.Describe()).ToList(),
                    ["checks"] = reloaded.Assertions.Select(a => a.Describe()).ToList(),
                    ["bytes"] = new FileInfo(skillFile).Length,
                    ["openedIn"] = shownSkill ? "Notepad, on the compiled skill" : "",
                },
                "stage-2-compile", "the compiled skill, as the file that runs from here on");
            CloseTheFile();

            // 3. Replay it with a healer attached and nothing wrong: the run has a model available to it and asks it
            // nothing, because nothing was missing. That is the claim the whole promise rests on, and it is stated as a
            // number rather than as an absence.
            KillTarget();
            if (File.Exists(outputFile)) File.Delete(outputFile);

            using var standIn = new StandInModel(RenamedTo);
            var first = Replay(skillFile, standIn, outputFile);
            Stage("3 replay", first.Result.Verified && first.Result.ModelCalls == 0 && first.FileWritten,
                first.Result.Verified
                    ? $"verified in {first.Result.TotalMs} ms with {first.Result.ModelCalls} model call(s)"
                    : $"the replay failed at {first.Result.FailedAt}: {first.Result.Reason}",
                new()
                {
                    ["status"] = first.Result.Status,
                    ["modelCalls"] = first.Result.ModelCalls,
                    ["countedBelowEveryCaller"] = first.CallsAfter - first.CallsBefore,
                    ["healerAttached"] = true,
                    ["totalMs"] = first.Result.TotalMs,
                    ["steps"] = first.Result.Steps.Select(s => $"{s.Step} -> {(s.Ok ? "ok" : "FAIL")}").ToList(),
                    ["checks"] = first.Result.Assertions.Select(a => $"{a.Assertion} -> {(a.Ok ? "ok" : "FAIL")}").ToList(),
                },
                "stage-3-replay", "the replay, after it verified");

            // 4. The application is updated. The skill is not touched: what changed is the screen, which is the only
            // thing that ever changes underneath a recorded task.
            KillTarget();
            var brokenPid = LaunchBroken(target);
            using var resolver = new UiaResolver();
            var wanted = reloaded.Steps.First(s => s.Kind == StepKind.Invoke).Target!;
            // The same question the engine asks, asked the same way: of everything on the screen, is there one control
            // it would take as the one the recording named? Counting every control in the window would answer a
            // different question and always be a number above zero.
            var match = ElementMatcher.Choose(wanted, resolver.Find(wanted));
            var gone = match.Element is null;
            var renamed = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = RenamedTo };
            var nowThere = ElementMatcher.Choose(renamed, resolver.Find(renamed));
            Stage("4 break", brokenPid != 0 && gone && nowThere.Element is not null,
                gone
                    ? $"the updated application is on screen, {wanted.Describe()} is not, and there is one control called \"{RenamedTo}\""
                    : $"the control the skill knows is still on screen, so nothing was broken: {match.Detail}",
                new()
                {
                    ["theControlTheSkillKnows"] = wanted.Describe(),
                    ["onScreenNow"] = nowThere.Element?.Target.Describe() ?? "",
                    ["whyItIsGone"] = match.Detail,
                },
                "stage-4-break", "the updated application: the same job, a different button");

            // 5. The same file, replayed again. What is asserted is not that a model was asked - it is that the run
            // worked, that its own checks passed, and that the record of the repair names both what was lost and what
            // was found.
            // The window the last stage opened is closed first: two copies of the same application on one desktop is
            // how a run finds the right control in the wrong window.
            KillTarget();
            if (File.Exists(outputFile)) File.Delete(outputFile);
            var second = Replay(skillFile, standIn, outputFile);
            var heal = second.Result.Healing.FirstOrDefault();
            var lost = heal?.Wanted ?? "";
            var found = heal?.Proposed ?? "";
            var namesBoth = lost.Contains("Save note", StringComparison.OrdinalIgnoreCase)
                            && found.Contains(RenamedTo, StringComparison.OrdinalIgnoreCase);
            Stage("5 heal", second.Result.Verified && second.Result.Status == "verified-healed"
                           && second.Result.ModelCalls >= 1 && namesBoth && (heal?.Applied ?? false),
                second.Result.Verified
                    ? $"healed and verified in {second.Result.TotalMs} ms: it lost {lost} and found {found}"
                    : $"the healed replay failed at {second.Result.FailedAt}: {second.Result.Reason}",
                new()
                {
                    ["status"] = second.Result.Status,
                    ["modelCalls"] = second.Result.ModelCalls,
                    ["countedBelowEveryCaller"] = second.CallsAfter - second.CallsBefore,
                    ["answeredByTheStandIn"] = standIn.Requests,
                    ["lost"] = lost,
                    ["found"] = found,
                    ["decision"] = heal?.Decision ?? "",
                    ["confidence"] = heal?.Confidence,
                    ["model"] = heal?.Model ?? "",
                    ["sawTheScreen"] = heal?.SawTheScreen,
                    ["rationale"] = heal?.Rationale ?? "",
                    ["totalMs"] = second.Result.TotalMs,
                },
                "stage-5-healed", "the healed run, after it verified");

            // 6. The outcome, from outside both the skill and the run: the file the application wrote, and the words
            // that were typed. If the skill had saved nothing and said it had, stages 3 and 5 would still be green and
            // this one would not.
            KillTarget();
            var read = File.Exists(outputFile) ? File.ReadAllText(outputFile) : null;
            // The picture for this stage has to be of the thing the stage is about. A photograph of an empty desktop
            // captioned "the file the application wrote" is a picture of nothing with a claim attached, so the file is
            // opened where a person would open it and the picture is of the words in it.
            var shown = ShowTheFile(outputFile);
            Stage("6 outcome", read == Note && shown,
                (read is null
                    ? $"the application wrote no file at {outputFile}"
                    : read == Note
                        ? $"the file the application wrote holds the words that were typed: \"{Note}\""
                        : $"the file holds \"{read}\" instead of \"{Note}\"")
                + (shown ? "" : " - and the file could not be opened to photograph it, so this stage has no picture of its own"),
                new()
                {
                    ["file"] = outputFile,
                    ["expected"] = Note,
                    ["read"] = read,
                    ["openedIn"] = shown ? "Notepad, on the file the application wrote" : "",
                    ["expectedFrom"] = "this program's own constant, not the skill",
                    ["fileFrom"] = "the path this program set for the application, not the skill",
                },
                "stage-6-outcome", "the file the application wrote, and the words that were typed");
            report["outcome"] = new Dictionary<string, object?>
            {
                ["file"] = outputFile,
                ["expected"] = Note,
                ["read"] = read,
                ["ok"] = read == Note,
            };
        }
        catch (Exception problem)
        {
            // The run itself: no picture, because what failed may be the thing that takes pictures. It is a stage
            // like the others so that the report has one shape, and it is never one of the six.
            Stages.Add(new Dictionary<string, object?>
            {
                ["stage"] = "the run itself",
                ["ok"] = false,
                ["said"] = problem.GetType().Name + ": " + problem.Message,
                ["where"] = problem.StackTrace ?? "",
                ["at"] = DateTimeOffset.UtcNow.ToString("o"),
            });
            Say($"FAIL the run itself: {problem.GetType().Name}: {problem.Message}");
        }
        finally
        {
            KillTarget();
            CloseTheFile();
        }

        Finish(report);
        return (bool)report["ok"]! ? 0 : 1;
    }

    /// <summary>Does the job once, by hand, and compiles what happened.</summary>
    private static Skill? Teach(string target)
    {
        if (!File.Exists(target))
            throw new FileNotFoundException(
                $"the application to drive is not at {target}, so there is nothing to record against; " +
                $"it is published beside this program and --target names another one. The folder this program is in holds: " +
                string.Join("; ", Directory.EnumerateFiles(AppContext.BaseDirectory).Select(Path.GetFileName).Take(20)));

        var output = Environment.GetEnvironmentVariable("DASTUR_TARGET_OUT")!;
        if (File.Exists(output)) File.Delete(output);

        using var recorder = new ScriptedRecorder("the demo");
        recorder.Launch(target, "Dastur Target");

        // Named by what a person sees - the field called Body, the button called Save note - so the recording does not
        // depend on an automation id that happens to be exposed.
        recorder.TypeInto(new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", Name = "Body" }, Note);
        recorder.Click(new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", Name = "Save note" });

        return new SkillCompiler().Compile(recorder.Recording, new CompileOptions
        {
            Name = "save a note",
            Assertions = { new Assertion { Kind = AssertionKind.FileExists, Value = output } },
        });
    }

    private sealed record ReplayFacts(RunResult Result, int CallsBefore, int CallsAfter, bool FileWritten, string? FileSays);

    /// <summary>Replays the skill file, with the stand-in model available and a picture of the screen for the healer.</summary>
    private static ReplayFacts Replay(string skillFile, StandInModel standIn, string outputFile)
    {
        var skill = SkillStore.Load(skillFile);
        var before = ModelTraffic.Sent;
        using var resolver = new UiaResolver();
        var healer = new ModelHealer(new HealOptions
        {
            BaseUrl = standIn.Url,
            Model = "a stand-in model on this machine",
            TimeoutSeconds = 30,
        });
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop(), null, healer, new ScreenCapture());
        var result = engine.Run(skill);
        var after = ModelTraffic.Sent;
        return new ReplayFacts(result, before, after, File.Exists(outputFile), File.Exists(outputFile) ? File.ReadAllText(outputFile) : null);
    }

    /// <summary>Starts the application as an update leaves it: the button renamed and moved, the job unchanged.</summary>
    private static int LaunchBroken(string target)
    {
        // No argument is passed, and none could be: a launch step in a skill names a program, and an application being
        // updated is not something a recorded task is told about. The mode is reached through the environment the run
        // happens in, which is where an update actually lives.
        Environment.SetEnvironmentVariable("DASTUR_TARGET_BROKEN", "1");
        // Started without the shell: this is a program on this disk and its path is absolute, so there is nothing for
        // the shell to resolve - and a shell that cannot resolve it answers "the file is not there" about a file that
        // is, which is the wrong thing to have to work out from a log.
        using var started = Process.Start(new ProcessStartInfo(Path.GetFullPath(target)) { UseShellExecute = false });
        if (started is null) throw new InvalidOperationException($"Windows did not start {target}");

        using var resolver = new UiaResolver();
        var deadline = Environment.TickCount64 + 20_000;
        while (Environment.TickCount64 < deadline)
        {
            if (resolver.WindowPresent("Dastur Target"))
            {
                // In front, or the picture is of whatever was there instead and the healer is shown the wrong screen.
                resolver.FocusWindow("Dastur Target");
                Thread.Sleep(400);
                return started.Id;
            }
            Thread.Sleep(100);
        }

        throw new TimeoutException("the updated application showed no window within 20 s. Windows on screen were: " +
                                   string.Join("; ", resolver.WindowTitles().Take(12)));
    }

    /// <summary>Opens the file the application wrote, in the program a person would open it with.</summary>
    private static bool ShowTheFile(string path)
    {
        if (!File.Exists(path)) return false;
        try
        {
            using var started = Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = false });
            if (started is null) return false;
            _showingPid = started.Id;

            using var resolver = new UiaResolver();
            var deadline = Environment.TickCount64 + 15_000;
            while (Environment.TickCount64 < deadline)
            {
                if (resolver.WindowPresent(Path.GetFileNameWithoutExtension(path)))
                {
                    resolver.FocusWindow(Path.GetFileNameWithoutExtension(path));
                    Thread.Sleep(600);
                    return true;
                }
                Thread.Sleep(100);
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Closes the file opened for the last picture, and only that one: a person's own Notepad is theirs.</summary>
    private static void CloseTheFile()
    {
        if (_showingPid == 0) return;
        try
        {
            using var open = Process.GetProcessById(_showingPid);
            open.Kill(true);
            open.WaitForExit(3000);
        }
        catch { }
        _showingPid = 0;
    }

    private static void KillTarget()
    {
        foreach (var process in Process.GetProcessesByName("Dastur.TestTarget"))
        {
            try { process.Kill(true); process.WaitForExit(3000); } catch { }
        }
    }

    /// <summary>
    /// One stage: what it found, and a picture of the screen taken at the moment it finished. The picture is part of
    /// the stage rather than a second call, because a picture taken after the next stage has started is a picture of
    /// the wrong thing - and a stage whose screen could not be photographed is a stage that did not hold.
    /// </summary>
    private static void Stage(string name, bool ok, string said, Dictionary<string, object?>? facts,
        string pictureName, string pictureOf)
    {
        var path = Path.Combine(_out, "demo-" + pictureName + ".png");
        var png = new ScreenCapture().Capture();
        if (png is { Length: > 0 })
        {
            File.WriteAllBytes(path, png);
            _pictures++;
        }
        else
        {
            ok = false;
            said += " - and the screen could not be photographed, so this stage has no picture of itself";
        }

        var stage = new Dictionary<string, object?>
        {
            ["stage"] = name,
            ["ok"] = ok,
            ["said"] = said,
            ["picture"] = png is { Length: > 0 } ? path : null,
            ["pictureOf"] = pictureOf,
            ["at"] = DateTimeOffset.UtcNow.ToString("o"),
        };
        foreach (var pair in facts ?? new Dictionary<string, object?>()) stage[pair.Key] = pair.Value;
        Stages.Add(stage);
        Say($"{(ok ? "ok  " : "FAIL")} {name}: {said}");
    }

    private static void Finish(Dictionary<string, object?> report)
    {
        var failed = Stages.Where(s => !(bool)(s["ok"] ?? false)).Select(s => s["stage"] as string).ToList();
        report["ok"] = Stages.Count == 6 && failed.Count == 0;
        report["stages"] = Stages;
        report["pictures"] = _pictures;
        report["failed"] = failed;
        report["endedAt"] = DateTimeOffset.UtcNow.ToString("o");

        var path = Path.Combine(_out, "demo-report.json");
        File.WriteAllText(path, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));

        Say("");
        if ((bool)report["ok"]!)
            Say($"the loop closed: taught, compiled, replayed with no model, broken, healed, and the file says what was typed. {_pictures} pictures and one report at {path}");
        else
            Say($"the loop did not close: {string.Join(", ", failed)}. Everything it got to is at {path}");
    }

    private static void Say(string line)
    {
        Console.WriteLine(line);
        Console.Out.Flush();
    }

    private static string? Arg(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return null;
    }
}

/// <summary>
/// A model on this machine, answering the same request a real one would get. It exists so the heal stage can be a real
/// model call - over the network, through the one sender, counted - without a key, a vendor or a download. What it
/// answers is the control a person would pick from the list it was given; a real model, given the same list, may pick
/// differently, which is why the healer's answer is a proposal that the policy then judges.
/// </summary>
internal sealed class StandInModel : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly string _wants;
    private readonly List<string> _answers = new();

    public StandInModel(string wants)
    {
        _wants = wants;
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        Url = $"http://127.0.0.1:{port}/v1";
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _listener.Start();
        _ = Task.Run(Serve);
    }

    /// <summary>The address the healer is pointed at, in the shape the app's own setting takes.</summary>
    public string Url { get; }

    /// <summary>How many requests it answered. Counted here as well as in the app, because two numbers that agree are
    /// worth more than one number.</summary>
    public int Requests { get; private set; }

    public IReadOnlyList<string> Answers { get { lock (_answers) return _answers.ToList(); } }

    private void Serve()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try { context = _listener.GetContext(); }
            catch { return; }

            string body;
            using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8)) body = reader.ReadToEnd();
            var (index, said) = Choose(body);
            lock (_answers)
            {
                Requests++;
                _answers.Add(said);
            }

            var bytes = Encoding.UTF8.GetBytes(Answer(index));
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json";
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.Close();
        }
    }

    /// <summary>Reads the candidate list the healer sent and picks the control by what it says.</summary>
    private (int Index, string Said) Choose(string body)
    {
        var index = -1;
        string line;
        using (var document = JsonDocument.Parse(body))
        {
            var content = document.RootElement.GetProperty("messages").EnumerateArray()
                .Last(m => m.GetProperty("role").GetString() == "user")
                .GetProperty("content");
            // The request may carry the picture as well as the words; the choice is made from the words.
            var words = content.ValueKind == JsonValueKind.String
                ? content.GetString() ?? ""
                : string.Join("\n", content.EnumerateArray()
                    .Where(part => part.TryGetProperty("type", out var kind) && kind.GetString() == "text")
                    .Select(part => part.GetProperty("text").GetString()));

            line = words.Split('\n').FirstOrDefault(l => l.Contains($"name=\"{_wants}\"", StringComparison.OrdinalIgnoreCase)) ?? "";
            var dot = line.IndexOf('.');
            if (dot > 0) int.TryParse(line[..dot], out index);
        }

        return index >= 0
            ? (index, $"chose {line.Trim()}")
            : (-1, $"nothing in the list is called \"{_wants}\", so it chose nothing");
    }

    private static string Answer(int index)
    {
        var inner = index < 0
            ? "{\"index\": null, \"confidence\": 0.2, \"rationale\": \"nothing on this screen does what the step meant\"}"
            : $"{{\"index\": {index}, \"confidence\": 0.95, \"rationale\": \"it is the button that saves the note, renamed\"}}";
        return JsonSerializer.Serialize(new
        {
            choices = new[] { new { message = new { role = "assistant", content = inner } } },
        });
    }

    public void Dispose()
    {
        try { _listener.Stop(); _listener.Close(); } catch { }
    }
}
