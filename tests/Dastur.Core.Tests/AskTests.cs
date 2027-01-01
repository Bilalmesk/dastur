using Dastur.Core.Ask;
using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Model;
using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

public class AskTests
{
    private static readonly WindowInfo Window = new() { Process = "notepad", Title = "Untitled - Notepad" };

    private static ElementTarget Body() => Build.Edit("Text editor", "15", "notepad");

    private static ElementTarget Save() => Build.Button("Save", "save", "notepad");

    private static (AskSession Session, FakeResolver Resolver, FakeDesktop Desktop) Make(AskOptions? options = null)
    {
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(Body());
        resolver.Elements.Add(Save());
        var desktop = new FakeDesktop();
        var session = new AskSession(resolver, desktop, options, () => Window);
        return (session, resolver, desktop);
    }

    /// <summary>A session that can list the controls, which is what the app's own finish check needs.</summary>
    private static (AskSession Session, FakeResolver Resolver) MakeWithScreen(AskOptions? options = null)
    {
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(Body());
        resolver.Elements.Add(Save());
        var session = new AskSession(resolver, new FakeDesktop(), options, () => Window, null, () => Snapshot(resolver));
        return (session, resolver);
    }

    private static Func<AskContext, AskAction> Script(params AskAction[] actions)
    {
        var i = 0;
        return _ => actions[Math.Min(i++, actions.Length - 1)];
    }

    [Fact]
    public void It_takes_one_action_at_a_time_and_asks_again_after_each_one()
    {
        var (session, resolver, _) = Make();
        var asked = 0;

        var result = session.Run("save a note", context =>
        {
            asked++;
            return context.Step switch
            {
                0 => new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello" },
                1 => new AskAction { Kind = AskActionKind.Click, Target = Save() },
                _ => new AskAction { Kind = AskActionKind.Done, Why = "the note is saved" },
            };
        });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Equal(3, asked);                       // one question per action, then the last one to finish
        Assert.Equal("hello", resolver.Values["Text editor"]);
        Assert.Contains("Save", resolver.Invoked);
        Assert.Equal(2, result.Recording!.Events.Count);
    }

    [Fact]
    public void It_stops_before_an_Arabic_button_that_deletes_something()
    {
        // The safety list is the net under a model that forgets to say "destructive", and it was English only - so in
        // the Arabic window, where the Delete button is called "احذف", a model could have deleted a skill without the
        // app asking anyone. The net has to work in the language the person reads.
        var (session, resolver, _) = Make();
        resolver.Elements.Add(Build.Button("احذف", "delete", "dastur"));

        var result = session.Run("احذف المهارة", Script(
            new AskAction { Kind = AskActionKind.Click, Target = Build.Button("احذف", "delete", "dastur") }));

        Assert.Equal(AskStatus.NeedsApproval, result.Status);
        Assert.NotNull(result.Pending);
        Assert.DoesNotContain("احذف", resolver.Invoked);
        Assert.Contains("Nothing was changed", result.Message);
    }

    [Fact]
    public void It_stops_before_a_step_that_changes_something_and_does_not_take_it()
    {
        var (session, resolver, _) = Make();

        var result = session.Run("delete the note", Script(
            new AskAction { Kind = AskActionKind.Click, Target = Save() },
            new AskAction { Kind = AskActionKind.Click, Target = Build.Button("Delete", "delete", "notepad") }));

        Assert.Equal(AskStatus.NeedsApproval, result.Status);
        Assert.NotNull(result.Pending);
        Assert.DoesNotContain("Delete", resolver.Invoked);
        // The window has no "do it anyway" button, so the sentence has to be true about what happens next: nothing was
        // changed, and the way forward is the person doing it once so the app can learn it.
        Assert.Contains("Nothing was changed", result.Message);
        Assert.Contains("learn it from what you did", result.Message);
        Assert.Null(result.Recording);               // nothing finished, so there is nothing to save
    }

    [Fact]
    public void When_the_model_says_a_control_is_destructive_that_is_enough_even_if_the_word_is_harmless()
    {
        var (session, resolver, _) = Make();

        var result = session.Run("tidy up", Script(
            new AskAction { Kind = AskActionKind.Click, Target = Save(), Destructive = true }));

        Assert.Equal(AskStatus.NeedsApproval, result.Status);
        Assert.Empty(resolver.Invoked);
    }

    [Fact]
    public void After_the_person_approves_it_takes_that_step_and_carries_on()
    {
        var (session, resolver, _) = Make();
        var delete = Build.Button("Delete", "delete", "notepad");
        resolver.Elements.Add(delete);

        var stopped = session.Run("delete the note", Script(
            new AskAction { Kind = AskActionKind.Click, Target = delete }));
        Assert.Equal(AskStatus.NeedsApproval, stopped.Status);

        var finished = session.Approve(stopped, _ => new AskAction { Kind = AskActionKind.Done, Why = "done" }, "delete the note");

        Assert.Equal(AskStatus.Done, finished.Status);
        Assert.Contains("Delete", resolver.Invoked);
        Assert.NotNull(finished.Recording);
    }

    [Fact]
    public void When_it_no_longer_knows_where_it_is_it_stops_and_says_so()
    {
        var (session, resolver, _) = Make();

        var result = session.Run("save a note", Script(
            new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello" },
            new AskAction { Kind = AskActionKind.Lost, Why = "the Save dialog is not on screen" }));

        Assert.Equal(AskStatus.Lost, result.Status);
        Assert.Contains("Save dialog", result.Message);
        Assert.Empty(resolver.Invoked);
        Assert.Null(result.Recording);
    }

    [Fact]
    public void A_control_it_cannot_find_stops_the_run_instead_of_clicking_something_else()
    {
        var (session, resolver, _) = Make();

        // This test was written to prove Lost when a control is not on the screen. It used a button called "Export note",
        // which is now legitimately not Lost: a press whose effect the app cannot predict stops and asks first, and that
        // is a different question from this one. The button is "Save as" so it is one the app knows the effect of, and
        // the test still asks what it was written to ask. Do not rename it back without reading this.
        var result = session.Run("save a note", Script(
            new AskAction { Kind = AskActionKind.Click, Target = Build.Button("Save as", "saveas", "notepad") }));

        Assert.Equal(AskStatus.Lost, result.Status);
        Assert.Contains("could not find", result.Message);
        Assert.Empty(resolver.Invoked);
    }

    [Fact]
    public void Typing_that_did_not_land_is_not_recorded_as_typing_that_did()
    {
        var (session, resolver, _) = Make();
        resolver.SetValueWorks = false;

        var result = session.Run("save a note", Script(
            new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello" }));

        Assert.Equal(AskStatus.Lost, result.Status);
        Assert.Null(result.Recording);
    }

    [Fact]
    public void What_it_actually_did_compiles_into_a_skill_that_can_check_itself()
    {
        var (session, _, _) = Make();

        var result = session.Run("save a note", Script(
            new AskAction { Kind = AskActionKind.Launch, Process = "notepad.exe" },
            new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello" },
            new AskAction { Kind = AskActionKind.Click, Target = Save() },
            new AskAction { Kind = AskActionKind.Done, Why = "the note is saved" }));

        var skill = new SkillCompiler().Compile(result.Recording!, new CompileOptions { Name = "Save a note" });

        Assert.Empty(SkillStore.Validate(skill));
        Assert.Contains(skill.Steps, s => s.Kind == StepKind.Launch);
        Assert.Contains(skill.Steps, s => s.Kind == StepKind.SetText && s.Text == "hello");
        Assert.Contains(skill.Assertions, a => a.Kind == AssertionKind.WindowPresent);
    }

    [Fact]
    public void It_stops_when_the_same_step_is_taken_again_and_again()
    {
        var (session, _, _) = Make(new AskOptions { MaxSteps = 6 });

        var result = session.Run("wander", Script(new AskAction { Kind = AskActionKind.Wait, WaitMs = 0 }));

        Assert.Equal(AskStatus.Stuck, result.Status);
        Assert.Equal(3, result.Steps.Count);
        Assert.Contains("without anything changing", result.Message);
    }

    [Fact]
    public void It_gives_up_when_the_steps_keep_changing_but_never_finish()
    {
        var (session, _, _) = Make(new AskOptions { MaxSteps = 3 });

        // Different text each time, so nothing is repeated, and the goal is never reached.
        var i = 0;
        var result = session.Run("wander", _ => new AskAction
        {
            Kind = AskActionKind.Wait,
            WaitMs = ++i,
        });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.Equal(3, result.Steps.Count);
    }

    [Fact]
    public void The_answer_to_is_it_finished_is_kept_with_the_step_it_judged()
    {
        var (session, _, _) = Make(new AskOptions { MaxSteps = 3 });

        // A different wait each time, so nothing is repeated and the run keeps asking until the steps run out.
        var i = 0;
        var result = session.Run("save a note",
            _ => new AskAction { Kind = AskActionKind.Wait, WaitMs = ++i },
            _ => new FinishAnswer { Done = false, Said = "no, the status line still says unsaved" });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.All(result.Steps, step => Assert.Equal("no, the status line still says unsaved", step.FinishSaid));
    }

    [Fact]
    public void A_yes_to_is_it_finished_stops_the_run_and_says_who_said_so()
    {
        var (session, _, _) = Make();

        var result = session.Run("save a note",
            Script(new AskAction { Kind = AskActionKind.Click, Target = Save() }),
            _ => new FinishAnswer { Done = true, Said = "done", SawTheScreen = true });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Equal(1, result.Steps.Count);
        Assert.Equal("done", result.Steps[0].FinishSaid);
        Assert.NotNull(result.Recording);
    }

    [Fact]
    public void A_question_that_throws_is_not_taken_as_a_yes()
    {
        var (session, _, _) = Make(new AskOptions { MaxSteps = 2 });

        var result = session.Run("save a note",
            Script(new AskAction { Kind = AskActionKind.Click, Target = Save() }),
            _ => throw new InvalidOperationException("the endpoint went away"));

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.All(result.Steps, step => Assert.Contains("the question failed", step.FinishSaid));
    }

    [Fact]
    public void What_the_app_asked_about_is_written_down_where_the_list_can_grow_from_it()
    {
        var tidy = new ElementTarget
        {
            ControlType = "Button", Name = "Tidy up", AutomationId = "tidy", HelpText = "tidy the folder",
        };
        var line = AskLedger.Line(new DateTimeOffset(2026, 12, 28, 19, 0, 0, TimeSpan.Zero),
            "ask-unpredictedeffect", "click", tidy);

        Assert.StartsWith("2026-12-28T19:00:00Z | ask-unpredictedeffect | Button \"Tidy up\"", line);
        Assert.Contains("#tidy", line);
        Assert.Contains("help \"tidy the folder\"", line);
        Assert.EndsWith("| click", line);

        // A control with nothing written on it says so, rather than arriving as an empty pair of quotes that reads like
        // a name nobody filled in.
        var blank = AskLedger.Line(DateTimeOffset.UtcNow, "ask-unknowncontrol", "click",
            new ElementTarget { ControlType = "Button" });
        Assert.Contains("(nothing written on it)", blank);
    }

    [Fact]
    public void A_press_whose_effect_the_app_cannot_predict_stops_and_asks()
    {
        // The case no words list can catch: "Tidy up" is an honest description of what the control is for, and what it
        // does is the dangerous part. The person is watching while a model chooses steps, so the app asks.
        var (session, resolver, _) = Make();
        var tidy = Build.Button("Tidy up", "tidy", "notepad");
        resolver.Elements.Add(tidy);

        var result = session.Run("tidy the note up", _ => new AskAction { Kind = AskActionKind.Click, Target = tidy });

        Assert.Equal(AskStatus.NeedsApproval, result.Status);
        Assert.Equal("ask-unpredictedeffect", result.ReasonCode);
        Assert.Empty(resolver.Invoked);
    }

    [Fact]
    public void Once_the_person_has_said_yes_the_same_press_does_not_ask_again()
    {
        var (session, resolver, _) = Make();
        var tidy = Build.Button("Tidy up", "tidy", "notepad");
        resolver.Elements.Add(tidy);

        var stopped = session.Run("tidy the note up", _ => new AskAction { Kind = AskActionKind.Click, Target = tidy });
        Assert.Equal(AskStatus.NeedsApproval, stopped.Status);

        // Yes to this one, then the run carries on and clicks it. A second ask about the same control in the same run
        // would be asking the person to approve what they just approved.
        var finished = session.Approve(stopped, _ => new AskAction { Kind = AskActionKind.Done, Why = "done" }, "tidy the note up");

        Assert.Equal(AskStatus.Done, finished.Status);
        Assert.Contains("Tidy up", resolver.Invoked);
    }

    [Fact]
    public void A_control_with_nothing_written_on_it_is_not_pressed_without_asking()
    {
        // The gap the words net could not close: an icon-only Delete has no name to read, so the app would have pressed
        // it and called the result an accident. It stops and asks instead, with its own reason.
        var (session, resolver, _) = Make();
        var unlabelled = new ElementTarget { ControlType = "Button", ClassName = "Button", Process = "notepad" };
        resolver.Elements.Add(unlabelled);

        var result = session.Run("tidy the note up", _ => new AskAction { Kind = AskActionKind.Click, Target = unlabelled });

        Assert.Equal(AskStatus.NeedsApproval, result.Status);
        Assert.Equal("ask-unknowncontrol", result.ReasonCode);
        Assert.Empty(resolver.Invoked);
    }

    [Fact]
    public void What_a_control_says_about_itself_counts_as_a_destructive_word()
    {
        // An icon-only button still has a tooltip or an automation id, and "Delete" in either of them is the same word
        // in a different place.
        var (session, resolver, _) = Make();
        var iconOnly = new ElementTarget
        {
            ControlType = "Button", ClassName = "Button", Process = "notepad", HelpText = "Delete this note",
        };
        resolver.Elements.Add(iconOnly);

        var result = session.Run("tidy the note up", _ => new AskAction { Kind = AskActionKind.Click, Target = iconOnly });

        Assert.Equal(AskStatus.NeedsApproval, result.Status);
        Assert.NotEqual("ask-unknowncontrol", result.ReasonCode);
        Assert.Empty(resolver.Invoked);
    }

    [Fact]
    public void A_task_that_only_puts_words_somewhere_is_finished_when_the_words_are_there()
    {
        // The runner's real-model run, in a test: the model typed "hello" into the note three times over, the note held
        // it, and the app called the task stuck because it was waiting for a save the person never asked for.
        var (session, resolver) = MakeWithScreen();

        var result = session.Run("put the words \"hello\" into the note", _ =>
            new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello" });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Equal("hello", resolver.Values["Text editor"]);
        Assert.Contains("the screen shows what the ask said would mean it worked", result.Message ?? "");
    }

    [Fact]
    public void A_task_that_asks_for_a_save_after_the_words_still_waits_for_it()
    {
        // The other half of the same rule: when the person asked for a save, the words on screen are not the end, and a
        // model that only types never finishes the run.
        var (session, _) = MakeWithScreen(new AskOptions { MaxSteps = 5 });

        var result = session.Run("put the words \"hello\" into the note, then click Save", _ =>
            new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello" });

        Assert.NotEqual(AskStatus.Done, result.Status);
    }

    [Fact]
    public void The_model_is_told_what_the_app_can_already_see()
    {
        var (session, _) = MakeWithScreen(new AskOptions { MaxSteps = 4 });
        var appSees = new List<string>();

        session.Run("put the words \"hello\" into the note, then click Save", context =>
        {
            appSees.Add(context.AppSees);
            return context.Step == 0
                ? new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello" }
                : new AskAction { Kind = AskActionKind.Done, Why = "the note holds the words" };
        });

        // The first turn has nothing to see; the second is told, in the app's own words, that the words are there.
        Assert.Equal("", appSees[0]);
        Assert.Contains(appSees, s => s.Contains("hello"));
    }

    /// <summary>The controls as the screen shows them now, with what each holds taken from the fake's state.</summary>
    private static IReadOnlyList<ElementTarget> Snapshot(FakeResolver resolver) =>
        resolver.Elements.Select(e => new ElementTarget
        {
            Name = e.Name,
            AutomationId = e.AutomationId,
            ControlType = e.ControlType,
            ClassName = e.ClassName,
            LastBounds = e.LastBounds,
            Value = resolver.Texts.TryGetValue(e.Name ?? "", out var shows) ? shows
                : resolver.Values.TryGetValue(e.Name ?? "", out var typed) ? typed
                : e.Value,
        }).ToList();

    private static ElementTarget StatusLine() => new()
    {
        Name = "Status", AutomationId = "status", ControlType = "Text",
    };

    private const string GoalThatSaysHowToTell =
        "Put the words into the body, then click Save. " +
        "When it has worked, the status line says saved.";

    [Fact]
    public void The_app_finishes_on_the_asks_own_evidence_without_asking_a_model_anything()
    {
        var (session, resolver) = MakeWithScreen();
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var asked = 0;
        var result = session.Run(GoalThatSaysHowToTell,
            context =>
            {
                asked++;
                return new AskAction { Kind = AskActionKind.Click, Target = Save() };
            },
            isDone: null);

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Contains("the screen shows what the ask said would mean it worked", result.Message);
        Assert.Contains("\"saved\"", result.Steps[^1].EvidenceSaid);
        Assert.Contains("the status line says saved", result.Evidence);
        Assert.NotNull(result.Recording);
        Assert.Equal(1, asked);
    }

    [Fact]
    public void An_ask_that_does_not_say_how_to_tell_cannot_be_finished_by_the_app()
    {
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 2 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var i = 0;
        var result = session.Run("save the note",
            _ => new AskAction { Kind = AskActionKind.Wait, WaitMs = ++i });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.Contains("does not say how to tell it worked", result.Evidence);
    }

    [Fact]
    public void A_yes_from_a_model_that_was_not_shown_the_screen_does_not_end_the_run()
    {
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 3 });
        resolver.Elements.Add(StatusLine());

        var i = 0;
        var result = session.Run("save the note",
            _ => new AskAction { Kind = AskActionKind.Wait, WaitMs = ++i },
            _ => new FinishAnswer { Done = true, Said = "yes", SawTheScreen = false });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.Equal(result.Steps.Count, result.Disagreements.Count);
        Assert.All(result.Disagreements, d => Assert.Contains("without being shown", d));
        Assert.All(result.Steps, step => Assert.NotNull(step.Disagreement));
    }

    [Fact]
    public void A_yes_from_a_model_that_looked_at_the_screen_ends_the_run()
    {
        var (session, resolver) = MakeWithScreen();
        resolver.Elements.Add(StatusLine());

        var result = session.Run("save the note",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() },
            _ => new FinishAnswer { Done = true, Said = "done", SawTheScreen = true });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Contains("looked at the screen", result.Message);
        Assert.Empty(result.Disagreements);
    }

    [Fact]
    public void The_apps_check_ends_the_run_before_the_model_is_asked_and_is_never_overruled()
    {
        var (session, resolver) = MakeWithScreen();
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var asked = 0;
        var result = session.Run(GoalThatSaysHowToTell,
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() },
            _ =>
            {
                asked++;
                return new FinishAnswer { Done = false, Said = "no", SawTheScreen = true };
            });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Equal(0, asked);
    }

    [Fact]
    public void A_model_saying_done_cannot_end_a_run_the_ask_says_how_to_check()
    {
        // This is the false success the runner caught: a model that types the words and says "done" without saving,
        // while the ask says the status line will say it saved.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 2 });
        resolver.Elements.Add(StatusLine());

        var i = 0;
        var result = session.Run(GoalThatSaysHowToTell,
            _ => new AskAction { Kind = AskActionKind.Wait, WaitMs = ++i },
            _ => new FinishAnswer { Done = true, Said = "done", SawTheScreen = true });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.NotEmpty(result.Disagreements);
        Assert.Contains("the ask says how to tell", result.Disagreements[0]);
    }

    [Fact]
    public void When_the_ask_names_nothing_to_check_a_model_that_looked_can_still_finish()
    {
        var (session, resolver) = MakeWithScreen();
        resolver.Elements.Add(StatusLine());

        var result = session.Run("tidy the note up",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() },
            _ => new FinishAnswer { Done = true, Said = "done", SawTheScreen = true });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Contains("looked at the screen", result.Message);
    }

    [Fact]
    public void A_run_that_saved_an_empty_field_is_not_finished_by_a_status_line_that_says_saved()
    {
        // What the runner caught on the 3b: it pressed Save without typing, the status line said it saved, and the
        // run was kept. The words the person quoted were never on the screen, so the task is not done.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 2 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var i = 0;
        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Wait, WaitMs = ++i });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.Contains("not on the screen yet", result.Steps[0].EvidenceSaid);
    }

    [Fact]
    public void A_run_whose_steps_all_went_where_the_answer_pointed_says_the_check_did_not_pass()
    {
        // The case the model leg exists to show: the answer named a control that is really on the screen, and it is the
        // wrong one. The app cannot see intent, so it says the two facts it has - every step that had a control
        // resolved to one that was there, and the check the person's own words named did not pass - and names no cause.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 2 });
        resolver.Elements.Add(StatusLine());

        var result = session.Run(
            "Put the words \"hello\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.Equal("ask-ran-not-met", result.ReasonCode);
        // The message is the check's own words, because that is the fact the sentence is built on.
        Assert.Contains("not on the screen yet", result.Message);
        Assert.DoesNotContain("without finishing", result.Message);
        Assert.All(result.Steps.Where(st => st.Action.Target is not null), st => Assert.NotNull(st.Found));
    }

    [Fact]
    public void A_run_with_nothing_the_app_can_check_says_it_cannot_tell_whether_the_steps_were_right()
    {
        // The ask named no evidence, so there is no second fact. A message that admits it does not know is worth more
        // than one that guesses between "the answer chose wrong" and "the screen did something else".
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 2 });

        var result = session.Run("tidy the note up",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.GaveUp, result.Status);
        Assert.Equal("ask-ran-unchecked", result.ReasonCode);
        Assert.Equal("", result.Message);
    }

    [Fact]
    public void A_secret_field_that_cannot_be_read_back_is_not_quoted_as_though_it_were_its_content()
    {
        // Found on a real window: the answer typed the person's words into a field that masks what it holds, the read
        // back was refused by the platform, and the app said "the field holds \"Access denied\"" - a fact about the
        // read, presented as a fact about the field. A value the app could not read is not a value it may quote.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 2 });
        var secret = Build.Edit("Passcode", "passcode", "Dastur.TestTarget");
        resolver.Elements.Add(secret);
        resolver.PasswordFields.Add("Passcode");
        resolver.Unreadable.Add("Passcode");

        var result = session.Run("put the words \"hello\" into the passcode field",
            _ => new AskAction { Kind = AskActionKind.SetText, Target = secret, Text = "hello" });

        var said = string.Join(" || ", result.Steps.Select(st => st.Detail ?? ""));
        Assert.NotEqual(AskStatus.Done, result.Status);
        Assert.DoesNotContain("Access denied", said);
        Assert.Contains("cannot confirm", said, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_step_that_never_found_its_control_is_not_called_a_wrong_control()
    {
        // The other half of the distinction: the answer named a control that is not there at all. That is the answer
        // being unusable, which has its own code, and it must not be swallowed by the new one.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 2 });
        var gone = Build.Button("Save", "save-nowhere", "notepad");

        var result = session.Run("save the note. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = gone });

        Assert.Equal("ask-model-nocontrol", result.ReasonCode);
        Assert.NotEqual("ask-ran-not-met", result.ReasonCode);
        Assert.NotEqual("ask-ran-unchecked", result.ReasonCode);
    }

    [Fact]
    public void A_save_that_happened_before_the_words_went_in_does_not_count_as_saving_them()
    {
        // The vision model on the runner: Save on an empty field, then type, and the status line from the first save
        // still said "Saved to ...". The app must not take that as proof the words were saved.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 6 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var steps = new[]
        {
            new AskAction { Kind = AskActionKind.Click, Target = Save() },
            new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello from a model" },
            new AskAction { Kind = AskActionKind.Click, Target = Save() },
        };
        var i = 0;

        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => steps[Math.Min(i++, steps.Length - 1)]);

        Assert.True(result.Status == AskStatus.Done,
            string.Join(" || ", result.Steps.Select(st => $"{st.Index}:{st.Action.Kind}:{st.EvidenceSaid}")));
        Assert.Equal(3, result.Steps.Count);
        Assert.Contains("went in after the last save", result.Steps[1].EvidenceSaid);
        Assert.Contains("the screen shows what the ask said", result.Message);
        Assert.NotNull(result.Recording);
    }

    [Fact]
    public void The_ask_judges_the_program_it_is_working_on_not_whatever_window_is_in_front()
    {
        // The installed app gets out of the way while it works, and reading "the window in front" then depends on which
        // window Windows picked. On the runner the run found the words on screen and never found the word the person
        // named, because it was reading a screen that was not the program's. The program is the stable thing.
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(Body());
        resolver.Elements.Add(Save());
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        // What is in front is not the program: a window with a "Saved" line and none of the person's words.
        IReadOnlyList<ElementTarget> inFront = new List<ElementTarget>
        {
            new() { Process = "terminal", ControlType = "Text", Name = "Saved" },
        };

        // The window the person was looking at, given to the run: the app gets out of the way, and by the time the run
        // starts the window in front can be the app's own.
        var session = new AskSession(resolver, new FakeDesktop(), new AskOptions { MaxSteps = 6 },
            () => Window, null, () => inFront, _ => Snapshot(resolver), Window);

        var i = 0;
        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => (i++ % 2) == 0
                ? new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello from a model" }
                : new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.True(result.Status == AskStatus.Done,
            string.Join(" || ", result.Steps.Select(st => $"{st.Index}:{st.Action.Kind}:{st.EvidenceSaid}")));
        Assert.Contains("Saved to", result.Message);
    }

    [Fact]
    public void The_screen_it_judges_is_the_program_the_action_names_even_when_the_app_itself_was_in_front()
    {
        // The person presses Do it from the app's own window, so that is what is in front when the run starts. The
        // program the run is working on is the one its actions name, and that is the screen it has to judge.
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(Body());
        resolver.Elements.Add(Save());
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        IReadOnlyList<ElementTarget> appItself = new List<ElementTarget>
        {
            new() { Process = "Dastur", ControlType = "Edit", Name = "What do you want done?" },
        };

        var session = new AskSession(resolver, new FakeDesktop(), new AskOptions { MaxSteps = 6 },
            () => Window, null, () => appItself,
            _ => Snapshot(resolver),
            new WindowInfo { Process = "Dastur", Title = "Dastur" });

        var i = 0;
        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => (i++ % 2) == 0
                ? new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello from a model" }
                : new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.True(result.Status == AskStatus.Done,
            string.Join(" || ", result.Steps.Select(st => $"{st.Index}:{st.Action.Kind}:{st.EvidenceSaid}")));
        Assert.Contains("Saved to", result.Message);
    }

    [Fact]
    public void A_save_that_clears_the_field_and_says_saved_is_the_save_working()
    {
        // The runner, exactly: the app typed the words, the save wrote them to the file, the field was cleared, the
        // status line said "Saved" - and the app called the run stuck because the words were no longer in the field.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 6 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";
        resolver.AfterInvokeHook = name =>
        {
            if (name == "Save") resolver.Values["Text editor"] = "";
        };

        var i = 0;
        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => (i++ % 2) == 0
                ? new AskAction { Kind = AskActionKind.SetText, Target = Body(), Text = "hello from a model" }
                : new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.True(result.Status == AskStatus.Done,
            string.Join(" || ", result.Steps.Select(st => $"{st.Index}:{st.Action.Kind}:{st.EvidenceSaid}")));
        Assert.Contains("went into the field at step 1", result.Message);
        Assert.Contains("which is what the ask said to look for", result.Message);
    }

    [Fact]
    public void A_saved_line_that_was_already_there_with_no_words_typed_is_still_not_the_task()
    {
        // The other side of the same rule. The status line already said "Saved" before the run began, and the words
        // never went in - two fields, so the app will not choose one. A word that did not change is not proof.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 6 });
        resolver.Elements.Add(StatusLine());
        resolver.Elements.Add(Build.Edit("Subject", "subject", "notepad"));
        resolver.Texts["Save"] = "Saved to C:\\notes.txt";

        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.NotEqual(AskStatus.Done, result.Status);
    }

    [Fact]
    public void When_the_model_keeps_pressing_save_and_the_field_is_empty_the_app_types_the_words()
    {
        // The 3b and the vision model both spent every step clicking Save without typing. The words are the person's
        // own, and there is one field, so the app puts them in and says that it did.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 8 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var i = 0;
        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.Done, result.Status);
        var typed = Assert.Single(result.Steps.Where(st => st.Detail?.Contains("the app typed the words") == true));
        Assert.Equal("hello from a model", typed.Action.Text);
        Assert.Contains("hello from a model", resolver.Values.Values);
        Assert.NotNull(result.Recording);
    }

    [Fact]
    public void The_app_does_not_choose_between_two_fields()
    {
        // Two fields is a decision, and a decision belongs to the person: the run stops as stuck instead.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 4 });
        resolver.Elements.Add(StatusLine());
        resolver.Elements.Add(new ElementTarget { Name = "Title", AutomationId = "title", ControlType = "Edit" });
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.Stuck, result.Status);
        Assert.DoesNotContain(result.Steps, st => st.Detail?.Contains("the app typed the words") == true);
    }

    [Fact]
    public void A_scrollbar_that_reports_itself_as_an_edit_control_is_not_the_field()
    {
        // Notepad on the runner reports a control named "Vertical" as an Edit control. The app's rescue typed the
        // person's words into it, the typing did not land in the note, and the run carried on as though it had: a
        // rescue that fills the wrong control is worse than no rescue, because it looks like it worked.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 8 });
        resolver.Elements.Add(StatusLine());
        resolver.Elements.Add(new ElementTarget
        {
            Name = "Vertical", ControlType = "Edit", LastBounds = new Dastur.Core.Model.Bounds { Width = 17, Height = 400 },
        });
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.Done, result.Status);
        var typed = Assert.Single(result.Steps.Where(st => st.Detail?.Contains("the app typed the words") == true));
        Assert.Contains("Text editor", typed.Detail);
        Assert.DoesNotContain("Vertical", typed.Detail);
    }

    [Fact]
    public void The_app_types_the_words_once_and_only_after_the_model_has_had_two_steps()
    {
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 8 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Single(result.Steps.Where(st => st.Detail?.Contains("the app typed the words") == true));

        // Save, the app's typing, save again: the model's own wasted steps are behind it, and the skill is small.
        var typing = result.Steps.First(st => st.Detail?.Contains("the app typed the words") == true);
        Assert.True(typing.Index >= 2, $"the app typed at step {typing.Index}, before the model had a chance");
        Assert.True(result.Steps.Count <= 5, $"the run took {result.Steps.Count} steps");
    }

    [Fact]
    public void Every_step_is_numbered_once_even_when_the_app_takes_one_itself()
    {
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 8 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        var numbers = result.Steps.Select(st => st.Index).ToList();
        Assert.Equal(Enumerable.Range(0, numbers.Count), numbers);
    }

    [Fact]
    public void A_save_the_app_refused_is_left_out_of_the_skill_but_not_out_of_its_history()
    {
        // The 3b's run: Save, Save, the app types the words, Save. The two empty saves moved nothing, so the skill
        // must not replay them - and the skill has to say that they were dropped and why.
        var (session, resolver) = MakeWithScreen(new AskOptions { MaxSteps = 8 });
        resolver.Elements.Add(StatusLine());
        resolver.AfterInvoke["Save"] = "Saved to C:\\notes.txt";

        var result = session.Run(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.",
            _ => new AskAction { Kind = AskActionKind.Click, Target = Save() });

        Assert.Equal(AskStatus.Done, result.Status);
        Assert.Equal(2, result.Steps.Count(st => st.Refused is not null));
        Assert.Contains(result.Steps, st => st.Detail?.Contains("the app typed the words") == true);

        var provenance = Assert.Single(result.Provenance);
        Assert.Contains("2 step(s) were left out", provenance);
        Assert.Contains("were not on screen yet", provenance);

        // The recording that becomes the skill has the typing and one save, not the two saves that did nothing.
        Assert.NotNull(result.Recording);
        var kinds = result.Recording!.Events.Select(e => e.Kind).ToList();
        Assert.Contains(EventKind.KeyText, kinds);
        Assert.Single(kinds.Where(k => k == EventKind.Click));
    }
}

/// <summary>
/// An ask that can be stopped, and one that stops itself. A model that never answers must not hold the window: the
/// slowest measured ask took 366,066 ms, and a person watching it go wrong should not have to close the app.
/// </summary>
public class AskStoppingTests
{
    private static (AskSession Session, FakeResolver Resolver) Make(AskOptions? options = null)
    {
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(new ElementTarget { ControlType = "Edit", Name = "Body", AutomationId = "body", Process = "notepad" });
        var session = new AskSession(resolver, new FakeDesktop(), options, () => new WindowInfo { Process = "notepad", Title = "Untitled - Notepad" });
        return (session, resolver);
    }

    [Fact]
    public void An_ask_the_person_stops_says_so_and_does_no_more()
    {
        var (session, _) = Make();
        var asked = 0;
        Func<AskContext, AskAction> next = _ =>
        {
            asked++;
            return new AskAction { Kind = AskActionKind.SetText, Text = "hello", Target = new ElementTarget { ControlType = "Edit", Name = "Body", AutomationId = "body", Process = "notepad" } };
        };

        var result = session.Run("save the note", next, null, () => asked >= 1, null);

        Assert.Equal(AskStatus.Stopped, result.Status);
        Assert.Contains("you stopped it", result.Message);
        Assert.Equal(1, asked);
        Assert.NotEqual(AskStatus.Done, result.Status);
    }

    [Fact]
    public void An_ask_that_runs_too_long_stops_itself_and_says_how_long()
    {
        var (session, _) = Make(new AskOptions { MaxMs = 600_000 });
        var asked = 0;
        Func<AskContext, AskAction> next = _ =>
        {
            asked++;
            return new AskAction { Kind = AskActionKind.SetText, Text = "hello", Target = new ElementTarget { ControlType = "Edit", Name = "Body", AutomationId = "body", Process = "notepad" } };
        };

        var result = session.Run("save the note", next, null, () => false, () => 600_001);

        Assert.Equal(AskStatus.Stopped, result.Status);
        Assert.Contains("after 10 minutes", result.Message);
        Assert.Equal(0, asked);
    }

    [Fact]
    public void An_ask_that_finishes_before_the_ceiling_is_not_touched_by_it()
    {
        var (session, _) = Make(new AskOptions { MaxMs = 600_000 });

        var result = session.Run("save the note", _ => new AskAction { Kind = AskActionKind.Done, Why = "the note is saved" }, null,
            () => false, () => 1_000);

        Assert.Equal(AskStatus.Done, result.Status);
    }
}

/// <summary>
/// What a person is told when the model itself fails, as opposed to a step of the run. They look like each other in the
/// window unless the reason is carried as its own code, and the wrong one sends a person to look at their task when the
/// thing to look at is the model.
/// </summary>
public sealed class AskModelTroubleTests
{
    [Fact]
    public void A_model_that_cannot_be_asked_says_so_rather_than_blaming_a_step()
    {
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        var session = new AskSession(resolver, new FakeDesktop(), null, () => new WindowInfo { Title = "Untitled - Notepad", Process = "notepad" });

        var result = session.Run("save a note", _ => throw new HttpRequestException("connection refused"));

        Assert.Equal("ask-model-silent", result.ReasonCode);
        Assert.Equal(AskStatus.Failed, result.Status);
        // Nothing was tried, so the sentence must not read like a step that went wrong.
        Assert.DoesNotContain("step", result.Message ?? "", StringComparison.OrdinalIgnoreCase);
        Assert.Contains("could not be asked", result.Message ?? "");
    }
}

/// <summary>
/// A model that answers and whose answer cannot be used. The app can say which way it could not be used - a control that
/// is not on the screen, a control that could be two, no control at all - and those are facts about the screen and the
/// answer, not a diagnosis of the model, and not "a step of the run went wrong".
/// </summary>
public sealed class AskModelAnswerTests
{
    private static (AskSession Session, FakeResolver Resolver) Make()
    {
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(new ElementTarget { Process = "notepad", ControlType = "Edit", AutomationId = "body", Name = "Body" });
        var session = new AskSession(resolver, new FakeDesktop(), null,
            () => new WindowInfo { Title = "Untitled - Notepad", Process = "notepad" });
        return (session, resolver);
    }

    [Fact]
    public void A_control_that_is_not_on_the_screen_gets_its_own_answer()
    {
        var (session, _) = Make();
        var result = session.Run("save a note", _ => new AskAction
        {
            Kind = AskActionKind.Click,
            Target = new ElementTarget { Process = "notepad", ControlType = "Button", Name = "No Such Button" },
        });

        Assert.Equal("ask-model-nocontrol", result.ReasonCode);
        Assert.Contains("could not find", result.Message ?? "");
    }

    [Fact]
    public void An_answer_that_names_no_control_at_all_gets_the_same_answer()
    {
        var (session, _) = Make();
        var result = session.Run("save a note", _ => new AskAction { Kind = AskActionKind.Click, Target = null });

        Assert.Equal("ask-model-nocontrol", result.ReasonCode);
    }
}

/// <summary>
/// The three ways a model's answer can fail to be usable, told apart from the model not answering at all. A model that
/// names a control the list it was given does not hold has answered; a model that could not be reached has not. Saying
/// the first is the second sends a person to check whether their model is running when it is.
/// </summary>
public sealed class AskModelAnswerCodesTests
{
    private static AskSession Session()
    {
        var resolver = new FakeResolver { Windows = { "Untitled - Notepad" } };
        resolver.Elements.Add(new ElementTarget { Process = "notepad", ControlType = "Edit", AutomationId = "body", Name = "Body" });
        return new AskSession(resolver, new FakeDesktop(), null,
            () => new WindowInfo { Title = "Untitled - Notepad", Process = "notepad" });
    }

    [Fact]
    public void A_control_the_model_was_not_offered_is_the_answer_being_unusable_not_the_model_being_absent()
    {
        var result = Session().Run("save a note", _ => throw new Dastur.Core.Ask.AskProtocol.AskAnswerUnusableException(
            "ask-model-nocontrol", "the model chose control 9999, which was not on the list it was given"));

        Assert.Equal("ask-model-nocontrol", result.ReasonCode);
    }

    [Fact]
    public void A_reply_that_cannot_be_read_as_an_action_is_its_own_answer()
    {
        var result = Session().Run("save a note", _ => throw new Dastur.Core.Ask.AskProtocol.AskAnswerUnusableException(
            "ask-model-unreadable", "the model did not answer with an action"));

        Assert.Equal("ask-model-unreadable", result.ReasonCode);
    }

    [Fact]
    public void A_model_that_cannot_be_reached_is_the_model_being_absent()
    {
        var result = Session().Run("save a note", _ => throw new HttpRequestException("connection refused"));

        Assert.Equal("ask-model-silent", result.ReasonCode);
    }
}
