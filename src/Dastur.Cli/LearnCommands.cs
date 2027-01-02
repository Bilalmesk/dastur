using Dastur.Core.Ask;
using Dastur.Core.Compile;
using Dastur.Core.Learning;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Store;
using Dastur.Windows;

namespace Dastur.Cli;

/// <summary>The parts of the command line that learn: asking for a task in words, and being offered one back.</summary>
public static partial class Program
{
    private static ProposalStore SuggestionsStore(SkillLibrary library) =>
        new(Path.Combine(library.Root, "suggestions"));

    private static int Ask(string[] args)
    {
        var goal = args.FirstOrDefault(a => !a.StartsWith("--"));
        if (string.IsNullOrWhiteSpace(goal))
        {
            Console.Error.WriteLine("ask expects what you want done, in words: dastur ask \"save a note\" [--save \"a name\"] [--no-save]");
            return 2;
        }

        var library = Library(args);
        var options = AskModelOptions.FromEnvironment();
        if (Arg(args, "--model") is { } model) options.Model = model;
        if (Arg(args, "--base-url") is { } url) options.BaseUrl = url;
        if (Arg(args, "--key") is { } key) options.ApiKey = key;

        if (!options.IsConfigured)
        {
            Console.Error.WriteLine("no model is configured. Set DASTUR_MODEL and DASTUR_MODEL_BASE_URL (DASTUR_MODEL_KEY for a hosted one), or pass --model.");
            return 2;
        }

        var askOptions = new AskOptions();
        if (Arg(args, "--max-steps") is { } max && int.TryParse(max, out var steps)) askOptions.MaxSteps = steps;

        using var observer = new UiaObserver();
        using var resolver = new UiaResolver();
        var desktop = new WinDesktop();
        var model2 = new AskModel(options);

        var capture = new ScreenCapture();
        var session = new AskSession(resolver, desktop, askOptions, () => observer.ForegroundWindow(),
            _ => capture.Capture(), () => observer.Controls());
        IReadOnlyList<Dastur.Core.Model.ElementTarget>? seen = null;
        Func<AskContext, AskAction> next = context =>
        {
            var window = observer.ForegroundWindow();
            var controls = observer.Controls();

            // A model that is only shown the current screen cannot tell that its own action worked, so it does the
            // same thing again. Say what changed, in words, before asking.
            if (seen is not null) context.AlreadyDone.Add("the screen now shows: " + ScreenDiff.Between(seen, controls));
            seen = controls;

            return model2.Next(context, controls, window?.Title ?? "", null);
        };

        Func<AskContext, FinishAnswer> isDone = context =>
        {
            var window = observer.ForegroundWindow();
            return model2.IsDone(context, observer.Controls(), window?.Title ?? "");
        };

        var result = session.Run(goal, next, isDone);

        // A step that changes something waits here until the person says yes in this window.
        while (result.Status == AskStatus.NeedsApproval && result.Pending is not null)
        {
            Console.WriteLine();
            Console.WriteLine($"next: {result.Pending.Action.Kind} {(result.Pending.Action.Target?.Describe() ?? "")}");
            Console.WriteLine($"why:  {result.Pending.Action.Why}");
            Console.Write("this changes something. type yes to do it, anything else to stop: ");
            var answer = Console.ReadLine();
            if (!string.Equals(answer?.Trim(), "yes", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("stopped.");
                return 1;
            }
            result = session.Approve(result, next, goal);
        }

        foreach (var step in result.Steps)
            Console.WriteLine($"  {step.Index + 1}. {(step.Executed ? "did" : "stopped")}: {Describe(step.Action)}{(step.Detail is null ? "" : " - " + step.Detail)}" +
                              (step.FinishSaid is null ? "" : $" | asked if finished, it said: \"{step.FinishSaid}\""));

        Console.WriteLine("how this run could tell it worked - " +
                          (string.IsNullOrEmpty(result.Evidence) ? "the ask was not read for evidence" : result.Evidence));
        foreach (var d in result.Disagreements)
            Console.WriteLine("  disagreement: " + d);

        if (result.Status != AskStatus.Done)
        {
            Console.WriteLine($"{result.Status}: {result.Message}");
            return 1;
        }

        Console.WriteLine($"done in {result.Steps.Count} steps: {result.Message}");

        // A run that worked is kept by itself. Working the task out is the expensive part, and being asked to do
        // the same thing twice is what this product exists to remove. --no-save is for when it was a one-off.
        if (Has(args, "--no-save"))
        {
            Console.WriteLine("done once, and not kept: --no-save");
            return 0;
        }

        var promotion = SkillPromoter.Promote(result, goal, library, Arg(args, "--save"));
        if (!promotion.Promoted)
        {
            Console.Error.WriteLine("not kept: " + promotion.Reason);
            return 1;
        }

        Console.WriteLine($"kept on the shelf: {promotion.Reason}");
        foreach (var note in promotion.Skill!.Provenance)
            Console.WriteLine("  " + note);
        if (promotion.Skill!.Parameters.Count > 0)
            Console.WriteLine("  with parameters: " + string.Join(", ", promotion.Skill.Parameters.Select(p => $"{p.Name} = {p.Sample}")));
        Console.WriteLine($"  run it again with: dastur run {promotion.Skill.Id}");
        return 0;
    }

    private static string Describe(AskAction action) => action.Kind switch
    {
        AskActionKind.Launch => "open " + (action.Process ?? action.Text ?? "?"),
        AskActionKind.Click => "click " + (action.Target?.Describe() ?? "?"),
        AskActionKind.SetText => $"type into {action.Target?.Describe() ?? "?"}",
        AskActionKind.Keys => "press " + string.Join("+", action.Keys ?? new List<string>()),
        AskActionKind.Wait => $"wait {action.WaitMs} ms",
        AskActionKind.Done => "finished",
        AskActionKind.Lost => "lost the thread",
        _ => action.Kind.ToString(),
    };

    private static int Suggestions(string[] args)
    {
        var library = Library(args);
        var store = SuggestionsStore(library);
        var verb = args.FirstOrDefault(a => !a.StartsWith("--"));
        var id = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--"));

        switch (verb)
        {
            case "accept":
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    Console.Error.WriteLine("suggestions accept needs an id, as printed by dastur suggestions");
                    return 2;
                }
                var skill = store.Accept(id, library);
                Console.WriteLine($"accepted: {skill.Name} ({skill.Id})");
                return 0;
            }

            case "dismiss":
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    Console.Error.WriteLine("suggestions dismiss needs an id, as printed by dastur suggestions");
                    return 2;
                }
                store.Dismiss(id);
                Console.WriteLine($"dismissed {id}; it will not be suggested again");
                return 0;
            }
        }

        var pending = store.Pending();
        if (pending.Count == 0)
        {
            Console.WriteLine("no suggestions. Nothing has been repeated enough times yet, or the observer is off.");
            return 0;
        }

        foreach (var suggestion in pending)
        {
            Console.WriteLine($"{suggestion.Id}");
            Console.WriteLine($"  {suggestion.Skill.Name} - {suggestion.Why}");
            foreach (var step in suggestion.Skill.Steps)
                Console.WriteLine($"    {step.Index + 1}. {step.Describe()}");
            Console.WriteLine($"  accept:  dastur suggestions accept {suggestion.Id}");
            Console.WriteLine($"  dismiss: dastur suggestions dismiss {suggestion.Id}");
        }
        return 0;
    }

    /// <summary>
    /// Watches what the person does, if and only if they asked for it. Nothing here runs unless --on is passed,
    /// and what it writes is the suggestion, not a record of the day.
    /// </summary>
    private static int Observe(string[] args)
    {
        var library = Library(args);
        var store = SuggestionsStore(library);

        if (!Has(args, "--on"))
        {
            Console.WriteLine("the observer is off. Run: dastur observe --on");
            Console.WriteLine("It watches for the same task repeated three times and offers to make it a skill.");
            return 0;
        }

        var options = new ObserverOptions { Enabled = true };
        if (Arg(args, "--after") is { } after && int.TryParse(after, out var repeats)) options.MinimumRepeats = Math.Max(2, repeats);
        // How long a pause ends one task and starts the next. Ninety seconds is right for a person and impossible for a
        // check, so it is a setting here for the same reason it is one in the window: the number that decides where one
        // task ends should not be a special case in the code that only the check knows about.
        if (Arg(args, "--gap-ms") is { } gap && int.TryParse(gap, out var gapMs) && gapMs > 0) options.IdleGapMs = gapMs;

        var observer = new Observer(options, store, () => library.List());

        Console.WriteLine($"watching. It will offer a skill the third time you do the same task. Ctrl+Alt+Q stops it.");
        using var recorder = new HookRecorder();
        recorder.Start();

        // On the recorder's own clock: the events are stamped with it, and asking any other clock whether the person
        // has gone quiet compares two different beginnings.
        var segmenter = observer.NewSession(() => recorder.ElapsedMs);

        var seen = 0;
        while (recorder.IsRecording)
        {
            System.Windows.Forms.Application.DoEvents();
            var events = recorder.Events;
            while (seen < events.Count)
            {
                var finished = segmenter.Accept(events[seen++]);
                if (finished is null) continue;
                Offer(observer, finished);
            }
            // And a task that ended because the person stopped, not because they did something else: without this the
            // third repeat of a task is never offered until the next unrelated click, which is the one case the watch
            // exists for.
            if (segmenter.Idle() is { } quiet) Offer(observer, quiet);
            Thread.Sleep(50);
        }

        recorder.Stop();
        if (segmenter.Flush() is { } last) Offer(observer, last);
        Console.WriteLine("stopped watching.");
        return 0;
    }

    private static void Offer(Observer observer, Dastur.Core.Capture.Recording task)
    {
        var outcome = observer.Observe(task);
        if (!outcome.Proposed || outcome.Proposal is null) return;

        Console.WriteLine();
        Console.WriteLine($"you have done this before: {outcome.Proposal.Why}");
        Console.WriteLine($"make it a skill?  dastur suggestions accept {outcome.Proposal.Id}");
    }
}
