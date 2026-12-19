using System.Text.Json;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Windows;

namespace Dastur.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0) return Usage();
        try
        {
            return args[0] switch
            {
                "record" => Record(args.Skip(1).ToArray()),
                "run" => Run(args.Skip(1).ToArray()),
                "verify" => Verify(args.Skip(1).ToArray()),
                "inspect" => Inspect(args.Skip(1).ToArray()),
                "--help" or "-h" or "help" => Usage(),
                _ => Unknown(args[0]),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"dastur: {ex.Message}");
            return 2;
        }
    }

    private static int Usage()
    {
        Console.WriteLine("""
            dastur - teach a Windows task once, replay it forever

              dastur record --name "Save a note" --out skills/save-a-note.json [--param path=C:\notes.txt] [--assert-file path]
                  Do the task once. Ctrl+Alt+Q ends the recording and compiles it into a skill.

              dastur run skills/save-a-note.json [--set path=D:\other.txt] [--json] [--allow-coordinates]
                  Replay the skill. Exit code 0 only when every step ran and every assertion held.

              dastur verify skills/save-a-note.json [--set k=v]
                  Check the assertions only, without touching anything.

              dastur inspect skills/save-a-note.json
                  Print the steps, parameters and assertions.
            """);
        return 0;
    }

    private static int Unknown(string cmd)
    {
        Console.Error.WriteLine($"dastur: unknown command \"{cmd}\"");
        return Usage();
    }

    private static int Record(string[] args)
    {
        var name = Arg(args, "--name") ?? "untitled";
        var outPath = Arg(args, "--out") ?? $"skills/{name.ToLowerInvariant().Replace(' ', '-')}.json";
        var parameters = new List<Parameter>();
        foreach (var p in Args(args, "--param"))
        {
            var i = p.IndexOf('=');
            if (i <= 0) throw new ArgumentException($"--param expects name=value, got \"{p}\"");
            parameters.Add(new Parameter { Name = p[..i], Sample = p[(i + 1)..] });
        }
        var assertions = new List<Assertion>();
        foreach (var f in Args(args, "--assert-file"))
            assertions.Add(new Assertion { Kind = AssertionKind.FileExists, Value = f });

        Console.WriteLine("Recording. Do the task once, then press Ctrl+Alt+Q.");
        using var recorder = new HookRecorder();
        recorder.Start();
        // Low-level hooks are delivered on the thread that installed them, so this thread has to keep
        // pumping messages or no keystroke would ever be seen.
        while (recorder.IsRecording)
        {
            System.Windows.Forms.Application.DoEvents();
            Thread.Sleep(10);
        }
        recorder.Stop();

        var events = recorder.Events;
        Console.WriteLine($"Captured {events.Count} events.");

        var skill = new SkillCompiler().Compile(recorder.Recording, new CompileOptions
        {
            Name = name,
            Parameters = parameters,
            Assertions = assertions,
        });

        var problems = SkillStore.Validate(skill);
        if (problems.Count > 0)
        {
            Console.WriteLine("This recording does not compile into a replayable skill:");
            foreach (var p in problems) Console.WriteLine($"  - {p}");
            return 1;
        }

        SkillStore.Save(skill, outPath);
        Console.WriteLine($"Saved {outPath}");
        Print(skill);
        return 0;
    }

    private static int Run(string[] args)
    {
        var path = Positional(args) ?? throw new ArgumentException("give the skill file to run");
        var skill = SkillStore.Load(path);
        var problems = SkillStore.Validate(skill);
        if (problems.Count > 0)
        {
            Console.Error.WriteLine("refusing to run a skill that cannot verify itself:");
            foreach (var p in problems) Console.Error.WriteLine($"  - {p}");
            return 1;
        }

        var values = Values(args, skill);
        var options = new RunOptions { AllowCoordinateFallback = Has(args, "--allow-coordinates") };

        using var resolver = new UiaResolver();
        var engine = new ReplayEngine(resolver, new WinInput(), new WinDesktop());
        var result = engine.Run(skill, values, options);

        if (Has(args, "--json"))
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        else
            PrintResult(result);

        return result.Verified ? 0 : 1;
    }

    private static int Verify(string[] args)
    {
        var path = Positional(args) ?? throw new ArgumentException("give the skill file to verify");
        var skill = SkillStore.Load(path);
        var values = Values(args, skill);

        using var resolver = new UiaResolver();
        var outcomes = AssertionEvaluator.Evaluate(skill, values, resolver, new WinDesktop());
        var ok = outcomes.All(o => o.Ok);
        foreach (var o in outcomes)
            Console.WriteLine($"{(o.Ok ? "ok  " : "FAIL")} {o.Assertion}  {o.Detail}");
        return ok ? 0 : 1;
    }

    private static int Inspect(string[] args)
    {
        var path = Positional(args) ?? throw new ArgumentException("give the skill file to inspect");
        var skill = SkillStore.Load(path);
        Print(skill);
        var problems = SkillStore.Validate(skill);
        foreach (var p in problems) Console.WriteLine($"problem: {p}");
        return problems.Count == 0 ? 0 : 1;
    }

    private static void Print(Skill skill)
    {
        Console.WriteLine($"{skill.Name}  (recorded on {skill.RecordedOn.Machine}, {skill.RecordedOn.Windows})");
        Console.WriteLine($"{skill.Steps.Count} steps, {skill.Parameters.Count} parameters, {skill.Assertions.Count} assertions");
        foreach (var p in skill.Parameters) Console.WriteLine($"  parameter {{{{{p.Name}}}}} = \"{p.Sample}\"");
        foreach (var s in skill.Steps) Console.WriteLine($"  {s.Index}. {s.Describe()}{(s.Text is not null && s.Kind == StepKind.SetText ? $" \"{s.Text}\"" : "")}");
        foreach (var a in skill.Assertions) Console.WriteLine($"  assert {a.Describe()}");
    }

    private static void PrintResult(RunResult result)
    {
        foreach (var s in result.Steps)
            Console.WriteLine($"{(s.Ok ? "ok  " : "FAIL")} {s.Index}. {s.Step}  {s.ElapsedMs} ms  {s.Detail}");
        foreach (var a in result.Assertions)
            Console.WriteLine($"{(a.Ok ? "ok  " : "FAIL")} assert {a.Assertion}  {a.Detail}");
        Console.WriteLine($"{result.Status.ToUpperInvariant()} in {result.TotalMs} ms");
        if (!result.Verified)
        {
            Console.WriteLine($"failed at: {result.FailedAt}");
            Console.WriteLine($"reason: {result.Reason}");
        }
    }

    private static Dictionary<string, string> Values(string[] args, Skill skill)
    {
        var values = ReplayEngine.DefaultValues(skill);
        foreach (var kv in Args(args, "--set"))
        {
            var i = kv.IndexOf('=');
            if (i <= 0) throw new ArgumentException($"--set expects name=value, got \"{kv}\"");
            values[kv[..i]] = kv[(i + 1)..];
        }
        return values;
    }

    private static bool Has(string[] args, string flag) => args.Contains(flag);

    private static string? Arg(string[] args, string flag)
    {
        var i = Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static IEnumerable<string> Args(string[] args, string flag)
    {
        for (var i = 0; i < args.Length; i++)
            if (args[i] == flag && i + 1 < args.Length) yield return args[++i];
    }

    private static readonly HashSet<string> ValueFlags = new() { "--set", "--name", "--out", "--param", "--assert-file" };

    private static string? Positional(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (ValueFlags.Contains(args[i])) { i++; continue; }
            if (args[i].StartsWith("--")) continue;
            return args[i];
        }
        return null;
    }
}
