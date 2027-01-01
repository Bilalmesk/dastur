using Dastur.Core.Ask;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>The wire format of ask mode, tested without a network: what is sent, what is accepted back.</summary>
public class AskProtocolTests
{
    private static ElementTarget Body() => Build.Edit("Text editor", "15", "notepad");
    private static ElementTarget Save() => Build.Button("Save", "save", "notepad");

    private static string Completion(string content) =>
        "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":" +
        System.Text.Json.JsonSerializer.Serialize(content) + "}}]}";

    [Fact]
    public void The_request_carries_the_goal_the_history_and_every_control_by_number()
    {
        var context = new AskContext { Goal = "save the note", Step = 1, AlreadyDone = { "open notepad" } };

        var json = AskProtocol.BuildRequest("some-vision-model", context, new[] { Body(), Save() }, "Untitled - Notepad");

        Assert.Contains("save the note", json);
        Assert.Contains("opened notepad", json);
        // The JSON encoder escapes the quotes inside the control list, so match the parts that matter.
        Assert.Contains("0. Edit name=", json);
        Assert.Contains("Text editor", json);
        Assert.Contains("1. Button name=", json);
        Assert.Contains("Save", json);
        Assert.Contains("some-vision-model", json);
        Assert.DoesNotContain("image_url", json);
    }

    [Fact]
    public void A_picture_is_attached_when_there_is_one()
    {
        var json = AskProtocol.BuildRequest("m", new AskContext { Goal = "g" }, Array.Empty<ElementTarget>(),
            "w", "data:image/png;base64,AAAA");

        Assert.Contains("image_url", json);
        Assert.Contains("data:image/png;base64,AAAA", json);
    }

    [Fact]
    public void The_answer_is_read_out_of_the_chat_envelope_even_with_fences_around_it()
    {
        var body = Completion("```json\n{\"action\":\"click\",\"target\":1,\"destructive\":false,\"confidence\":0.9,\"why\":\"the Save button\"}\n```");

        var answer = AskProtocol.Parse(body);

        Assert.NotNull(answer);
        Assert.Equal(AskActionKind.Click, answer!.Kind);
        Assert.Equal(1, answer.Index);
        Assert.Equal(0.9, answer.Confidence);
        Assert.Equal("the Save button", answer.Why);
    }

    [Fact]
    public void A_number_is_matched_back_to_the_control_it_was_offered()
    {
        var candidates = new[] { Body(), Save() };
        var answer = AskProtocol.Parse(Completion("{\"action\":\"setText\",\"target\":0,\"text\":\"hello\",\"why\":\"type the note\"}"))!;

        var action = AskProtocol.ToAction(answer, candidates);

        Assert.Equal(AskActionKind.SetText, action.Kind);
        Assert.Same(candidates[0], action.Target);
        Assert.Equal("hello", action.Text);
    }

    [Fact]
    public void A_control_that_was_never_offered_is_refused_rather_than_invented()
    {
        var answer = AskProtocol.Parse(Completion("{\"action\":\"click\",\"target\":7,\"why\":\"x\"}"))!;

        var refused = Assert.Throws<AskProtocol.AskAnswerUnusableException>(() => AskProtocol.ToAction(answer, new[] { Body() }));
        Assert.Contains("not on the list", refused.Message);
        // And which of the three it is, as the window says it: an answer that names a control the list did not hold.
        Assert.Equal("ask-model-nocontrol", refused.Code);
    }

    [Fact]
    public void Clicking_without_naming_a_control_is_refused_and_the_reason_says_what_was_missing()
    {
        var parsed = AskProtocol.ParseStrict(Completion("{\"action\":\"click\",\"why\":\"somewhere\"}"));

        Assert.Null(parsed.Answer);
        Assert.Contains("needs a \"target\"", parsed.Problem);
    }

    [Fact]
    public void The_reason_a_small_model_got_it_wrong_is_named_so_it_can_be_told()
    {
        Assert.Contains("no JSON object", AskProtocol.ParseStrict(Completion("I would click Save.")).Problem);
        Assert.Contains("not valid", AskProtocol.ParseStrict(Completion("{\"action\":\"click\",\"target\":0,\"why\":\"x}")).Problem);
        Assert.Contains("not an action I know", AskProtocol.ParseStrict(Completion("{\"action\":\"teleport\"}")).Problem);
        Assert.Contains("no \"action\" field", AskProtocol.ParseStrict(Completion("{\"why\":\"nothing\"}")).Problem);
    }

    [Fact]
    public void The_control_list_says_what_each_control_holds_so_a_model_can_see_what_it_did()
    {
        var body = Body();
        body.Value = "hello from a model";

        var prompt = AskProtocol.Instructions(new AskContext { Goal = "save it" }, new[] { body, Save() }, "w");

        Assert.Contains("value=\"hello from a model\"", prompt);
    }

    [Fact]
    public void The_prompt_carries_the_schema_and_one_worked_answer_to_copy()
    {
        var prompt = AskProtocol.Instructions(new AskContext { Goal = "save it" }, new[] { Body(), Save() }, "w");

        Assert.Contains(AskProtocol.Schema, prompt);
        Assert.Contains("exactly one of: click, setText, keys, launch, wait, done, lost", prompt);
        Assert.DoesNotContain("click|setText", prompt);
        Assert.Contains("Worked example", prompt);
        Assert.Contains(AskProtocol.ExampleAnswer, prompt);
        Assert.Contains("Rules:", prompt);
    }

    [Fact]
    public void Done_and_lost_are_recognised_in_the_words_a_model_actually_uses()
    {
        Assert.Equal(AskActionKind.Done, AskProtocol.Parse(Completion("{\"action\":\"done\",\"why\":\"saved\"}"))!.Kind);
        Assert.Equal(AskActionKind.Lost, AskProtocol.Parse(Completion("{\"action\":\"stuck\",\"why\":\"no dialog\"}"))!.Kind);
        Assert.Equal(AskActionKind.Keys, AskProtocol.Parse(Completion("{\"action\":\"shortcut\",\"keys\":[\"ctrl\",\"s\"]}"))!.Kind);
    }

    [Fact]
    public void An_answer_that_is_not_an_action_is_reported_as_nothing_rather_than_guessed()
    {
        Assert.Null(AskProtocol.Parse(Completion("I would click the Save button.")));
        Assert.Null(AskProtocol.Parse(Completion("{\"action\":\"teleport\"}")));
    }

    [Fact]
    public void A_destructive_flag_from_the_model_survives_into_the_action()
    {
        var answer = AskProtocol.Parse(Completion("{\"action\":\"click\",\"target\":0,\"destructive\":true,\"why\":\"delete it\"}"))!;

        var action = AskProtocol.ToAction(answer, new[] { Body() });

        Assert.True(action.Destructive);
    }

    [Fact]
    public void The_model_is_told_what_it_has_already_done_in_the_past_tense()
    {
        var said = AskProtocol.AlreadyDone(new[] { "click Button \"Save note\"", "type into Edit \"Body\"" });

        Assert.Contains("you clicked Button \"Save note\"", said);
        Assert.Contains("you typed into Edit \"Body\"", said);
        Assert.Contains("Do not do any of them a second time", said);
        Assert.Contains("answer \"done\"", said);
    }

    [Fact]
    public void The_first_step_is_told_plainly_that_nothing_has_been_done()
    {
        Assert.Equal("You have not done anything yet. This is the first step.",
            AskProtocol.AlreadyDone(Array.Empty<string>()));
    }

    [Fact]
    public void The_screen_diff_is_passed_through_and_anything_unrecognised_is_still_a_statement()
    {
        Assert.Equal("the screen now shows: Status appeared, holding \"Saved\"",
            AskProtocol.Past("the screen now shows: Status appeared, holding \"Saved\""));
        Assert.Equal("did this: something new", AskProtocol.Past("something new"));
    }

    [Fact]
    public void The_model_is_told_what_the_app_requires_before_the_run_can_be_called_finished()
    {
        var context = new AskContext
        {
            Goal = "put the words in and save",
            FinishRequirement = "the words \"hello\" are on the screen, and a control shows one of: saved",
        };

        var asked = AskProtocol.Instructions(context, new[] { Body(), Save() }, "Untitled - Notepad");
        Assert.Contains("This run is not finished until the words \"hello\" are on the screen", asked);
        Assert.Contains("checked on the screen by the app, not", asked.Replace("\r", "").Replace("\n", " ").Replace("  ", " "));

        var done = AskProtocol.DoneInstructions(context, new[] { Body(), Save() }, "Untitled - Notepad");
        Assert.Contains("This run is not finished until", done);

        // An ask that names nothing the app can check adds no such line.
        var silent = AskProtocol.Instructions(new AskContext { Goal = "tidy up" }, new[] { Body() }, "Note");
        Assert.DoesNotContain("not finished until", silent);
    }

    [Fact]
    public void What_the_app_requires_is_the_same_sentence_the_model_is_told()
    {
        var evidence = GoalEvidence.From(
            "Put the words \"hello from a model\" into the body, then click Save. When it has worked, the status line says saved.");

        Assert.Equal("the words \"hello from a model\" are on the screen, and a control shows one of: saved", evidence.Requirement);

        var file = GoalEvidence.From(@"Save it to C:\notes\today.txt");
        Assert.Equal(@"the file C:\notes\today.txt exists", file.Requirement);

        Assert.Equal("", GoalEvidence.From("Save the note").Requirement);
    }
}

/// <summary>
/// What the instruction says when the goal holds more than one set of the person's words and the screen has more than
/// one field. It says what the goal itself holds and what an empty field means - it does not decide which words go
/// where, which is the model's judgement and the person's task. A model that filled one field and stopped is the case
/// this exists for, and it is measured by the two-field leg on the installer runner.
/// </summary>
public class AskProtocolTwoFieldTests
{
    private static ElementTarget Field(string name) => Build.Edit(name, name.ToLowerInvariant(), "Dastur.TestTarget");

    private static AskContext TwoParts() => new()
    {
        Goal = "put \"hello\" in the Title field and \"from the demo\" in the Body field",
        Quoted = { "hello", "from the demo" },
    };

    [Fact]
    public void Two_parts_and_two_fields_says_so_and_names_both_parts()
    {
        var said = AskProtocol.Instructions(TwoParts(), new[] { Field("Title"), Field("Body") }, "Dastur Target");
        // The instruction is written to a width, so a sentence runs over lines. Compare the words, not the wrapping.
        var flat = string.Join(" ", said.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries));

        Assert.Contains("come in 2 parts", flat);
        Assert.Contains("\"hello\"", flat);
        Assert.Contains("\"from the demo\"", flat);
        Assert.Contains("Each part belongs in a field of its own", flat);
        Assert.Contains("a field that still holds nothing is one that has not been filled yet", flat);
    }

    [Fact]
    public void One_part_is_not_a_two_field_goal_and_gets_no_such_line()
    {
        var context = new AskContext { Goal = "put \"hello\" in the note", Quoted = { "hello" } };

        var said = AskProtocol.Instructions(context, new[] { Field("Title"), Field("Body") }, "Dastur Target");

        Assert.DoesNotContain("belongs in a field of its own", said);
    }

    [Fact]
    public void Two_parts_on_a_screen_with_one_field_gets_no_such_line_because_there_is_nowhere_to_put_them()
    {
        var said = AskProtocol.Instructions(TwoParts(), new[] { Field("Body") }, "Dastur Target");

        Assert.DoesNotContain("belongs in a field of its own", said);
    }
}
