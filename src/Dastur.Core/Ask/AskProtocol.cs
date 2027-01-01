using System.Linq;
using System.Text;
using System.Text.Json;
using Dastur.Core.Model;

namespace Dastur.Core.Ask;

/// <summary>
/// Everything about talking to a model that does not need a network: the request it is sent and the answer it
/// has to give. Kept in one place so a different provider is a different adapter, not a rewrite, and so the
/// whole exchange can be tested without an endpoint.
/// </summary>
public static class AskProtocol
{
    /// <summary>The answer a model is asked to give, before it is matched to anything on screen.</summary>
    public sealed record AskAnswer(
        AskActionKind? Kind,
        int? Index,
        string? Text,
        List<string>? Keys,
        string? Process,
        bool Destructive,
        double Confidence,
        string Why);

    public static string SystemPrompt =>
        "You operate a Windows desktop one step at a time for a person. " +
        "You answer with one JSON object and nothing else: no prose before it, no code fences around it, no second " +
        "object. You never invent a control: you pick one by its number from the list you were given. " +
        "If the screen does not contain what the next step needs, you answer lost.";

    /// <summary>
    /// The answer shape, kept out of the interpolated text so its braces stay literal. Every field shows one concrete
    /// value: a schema that offers a menu ("click|setText|...") gets copied verbatim by a literal-minded model.
    /// </summary>
    public const string Schema = """
        {"action": "setText", "target": 0, "text": "a note", "keys": ["ctrl","s"], "process": "notepad.exe",
         "destructive": false, "confidence": 0.9, "why": "one short sentence"}
        """;

    /// <summary>The values "action" may take, written as a sentence because that is how a model reads them.</summary>
    public const string Actions = "click, setText, keys, launch, wait, done, lost";

    /// <summary>One answer, in the shape asked for, so a small model has something to copy rather than to infer.</summary>
    public const string ExampleAnswer =
        """{"action":"setText","target":0,"text":"a note","keys":null,"process":null,"destructive":false,"confidence":0.9,"why":"type the note into the body field"}""";

    /// <summary>
    /// What the run has already done, said as things the model did rather than as a description of the screen.
    ///
    /// This is the sentence that decides whether a small model repeats itself. Told only what the screen looks like,
    /// a model will do the same step again; told "you have already clicked Save note", repeating it means
    /// contradicting a statement about its own work. A model that types, saves and then saves again is not confused
    /// about the screen, it has simply never been told that the saving is behind it.
    /// </summary>
    public static string AlreadyDone(IReadOnlyList<string> done)
    {
        if (done.Count == 0) return "You have not done anything yet. This is the first step.";

        var sb = new StringBuilder();
        sb.AppendLine("You have already done these, in this order:");
        for (var i = 0; i < done.Count; i++)
            sb.AppendLine($"{i + 1}. you {Past(done[i])}");
        sb.AppendLine("Those steps are finished. Do not do any of them a second time. If they are together what the person asked for, answer \"done\" instead of doing anything.");
        return sb.ToString().TrimEnd();
    }

    /// <summary>One step as a thing that has happened: "click X" becomes "clicked X".</summary>
    public static string Past(string done)
    {
        var s = (done ?? "").Trim();
        if (s.StartsWith("the screen", StringComparison.OrdinalIgnoreCase)) return s;
        foreach (var (verb, past) in new[]
                 {
                     ("click ", "clicked "), ("type into ", "typed into "), ("press ", "pressed "),
                     ("open ", "opened "), ("wait ", "waited for "),
                 })
        {
            if (s.StartsWith(verb, StringComparison.OrdinalIgnoreCase)) return past + s[verb.Length..];
        }
        return "did this: " + s;
    }

    public static string Instructions(AskContext context, IReadOnlyList<ElementTarget> candidates, string windowTitle)
    {
        var list = new StringBuilder();
        for (var i = 0; i < candidates.Count; i++)
        {
            var t = candidates[i];
            var holds = string.IsNullOrWhiteSpace(t.Value)
                ? ""
                : $" value=\"{(t.Value!.Length <= 80 ? t.Value : t.Value[..80] + "...")}\"";
            // What the control says it is for, when it says anything: an icon-only button has no name and often has
            // this, and a model choosing by number needs it more than the app does.
            var help = string.IsNullOrWhiteSpace(t.HelpText)
                ? ""
                : $" help=\"{(t.HelpText!.Length <= 60 ? t.HelpText : t.HelpText[..60] + "...")}\"";
            list.AppendLine($"{i}. {t.ControlType ?? "control"} name=\"{t.Name ?? ""}\" id=\"{t.AutomationId ?? ""}\" class=\"{t.ClassName ?? ""}\" at={(t.LastBounds is null ? "?" : $"{t.LastBounds.X},{t.LastBounds.Y} {t.LastBounds.Width}x{t.LastBounds.Height}")}{holds}{help}");
        }

        var done = AlreadyDone(context.AlreadyDone);
        // What the app can see for itself, said in the model's own turn. A model shown an unchanged screen and told
        // nothing repeats the step it already did; a model told what the app can see has something to act on.
        var sees = string.IsNullOrWhiteSpace(context.AppSees) ? "" : "\n" + context.AppSees;

        var finish = string.IsNullOrWhiteSpace(context.FinishRequirement)
            ? ""
            : $"""

            This run is not finished until {context.FinishRequirement}. That is checked on the screen by the app, not
            by you, so do not press a button that saves or submits before that is true.
            """;

        // Two sets of words in the goal and two fields on the screen: say so before the first step. The app cannot know
        // which words belong in which field - that is the model's judgement - but it can say what the goal itself holds
        // and what a field with nothing in it means, and a model that filled one field and stopped is the case this is
        // for. Nothing here decides anything for the person: it counts what the goal quoted and what the screen has.
        var fields = candidates.Count(c =>
            string.Equals(c.ControlType, "Edit", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(c.ControlType, "Document", StringComparison.OrdinalIgnoreCase));
        var spread = context.Quoted.Count >= 2 && fields >= 2
            ? $"""

            The person's words come in {context.Quoted.Count} parts: {string.Join(", ", context.Quoted.Select(q => "\"" + q + "\""))}.
            There are {fields} fields on this screen. Each part belongs in a field of its own, and a field that still holds
            nothing is one that has not been filled yet - the run is not finished while a part of the person's words is
            nowhere on the screen.
            """
            : "";

        return $"""
            The person wants: {context.Goal}
            Window on screen: {windowTitle}
            Step number: {context.Step + 1}{finish}{spread}

            {done}{sees}

            Controls on this screen:
            {list}

            Answer with the single next action, as JSON:
            {Schema}

            The value of "action" must be exactly one of: {Actions}. Use null for a field that does not apply.

            Rules:
            - "target" is the number in front of a control in the list above, and nothing else.
            - Use "setText" to type into a field, "click" to press a button, "keys" for a shortcut.
            - A control that holds something shows it as value="...". Use it: if the field already holds the text
              you were going to type, do not type it again.
            - If the screen already shows the goal is done, answer "done" instead of doing it again.
            - Answer "lost" when you cannot see what the next step needs.
            - Never answer with more than one action.

            Worked example. The person wants: "put a note in the file and save it". Window on screen: "Note".
            Controls on this screen:
            0. Edit name="Body" id="body" class="Edit" at=16,16 512x150 value="a note"
            1. Button name="Save note" id="save" class="Button" at=16,180 140x32
            The next action is:
            {ExampleAnswer}
            """;
    }

    /// <summary>
    /// The one question that ends a run: is this screen the finished state? It is separate from "what next" on
    /// purpose - a model that is asked to choose an action keeps choosing one, while a model asked whether the work
    /// is done will say so.
    /// </summary>
    public static string DoneInstructions(AskContext context, IReadOnlyList<ElementTarget> candidates, string windowTitle)
    {
        var list = new StringBuilder();
        for (var i = 0; i < candidates.Count; i++)
        {
            var t = candidates[i];
            var holds = string.IsNullOrWhiteSpace(t.Value) ? "" : $" value=\"{t.Value}\"";
            var help = string.IsNullOrWhiteSpace(t.HelpText) ? "" : $" help=\"{t.HelpText}\"";
            list.AppendLine($"{i}. {t.ControlType ?? "control"} name=\"{t.Name ?? ""}\"{holds}{help}");
        }

        var finish = string.IsNullOrWhiteSpace(context.FinishRequirement)
            ? ""
            : $"\nThis run is not finished until {context.FinishRequirement}.\n";

        return $"""
            The person wants: {context.Goal}
            Window on screen: {windowTitle}
            {finish}
            {AlreadyDone(context.AlreadyDone)}{(string.IsNullOrWhiteSpace(context.AppSees) ? "" : "\n" + context.AppSees)}

            The screen right now:
            {list}

            Has the goal been reached, looking at this screen? Answer with one word: done or no.
            """;
    }

    /// <summary>The request body, in the shape an OpenAI-compatible chat endpoint expects.</summary>
    /// <param name="repair">What the model said last time, when it did not say it as JSON. Asking again with its own
    /// words in the conversation is what turns a small model's prose into an answer.</param>
    public static string BuildRequest(string model, AskContext context, IReadOnlyList<ElementTarget> candidates, string windowTitle, string? imageDataUrl = null, string? repair = null, string? problem = null)
    {
        var text = Instructions(context, candidates, windowTitle);
        var messages = new List<object>
        {
            new { role = "system", content = SystemPrompt },
        };

        if (imageDataUrl is { Length: > 0 })
        {
            messages.Add(new
            {
                role = "user",
                content = new object[]
                {
                    new { type = "text", text },
                    new { type = "image_url", image_url = new { url = imageDataUrl } },
                },
            });
        }
        else
        {
            messages.Add(new { role = "user", content = text });
        }

        if (repair is not null)
        {
            messages.Add(new { role = "assistant", content = repair });
            messages.Add(new
            {
                role = "user",
                content = "That answer could not be used: " + (problem ?? "it was not the JSON object asked for") + ". " +
                          "Answer again with the JSON object only, no prose and no code fences, using the same " +
                          "schema, a number from the list for \"target\", and nothing else.",
            });
        }

        return JsonSerializer.Serialize(new
        {
            model,
            temperature = 0,
            // A small model pads, repeats itself and still has to fit the object inside the answer.
            max_tokens = 800,
            messages,
        });
    }

    /// <summary>An answer, or the reason there is not one, in words the model can be told.</summary>
    public sealed record Parsed(AskAnswer? Answer, string? Problem);

    /// <summary>Tolerant of a model that wraps its JSON in prose or fences, strict about what the JSON says.</summary>
    public static AskAnswer? Parse(string body) => ParseStrict(body).Answer;

    /// <summary>
    /// The same parse, but it says what was wrong: no JSON at all, broken JSON, an action it does not know, a
    /// missing target. That sentence is what the model is told on the second attempt, which is what turns a
    /// small model's near-miss into an answer.
    /// </summary>
    public static Parsed ParseStrict(string body)
    {
        var content = Said(body);
        if (content is null) return new Parsed(null, "the answer was empty");

        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start < 0 || end <= start)
            return new Parsed(null, "there was no JSON object in the answer at all");

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(content[start..(end + 1)]);
        }
        catch (JsonException ex)
        {
            // A truncated or broken object is an answer nobody can use, not a reason to end the run with a
            // stack trace. The caller asks once more, and the trail keeps what the model actually said.
            return new Parsed(null, "the JSON was not valid: " + ex.Message);
        }

        using var _ = doc;
        var root = doc.RootElement;

        var said = root.TryGetProperty("action", out var a) ? a.GetString() : null;
        var kind = ParseKind(said);
        if (kind is null)
            return new Parsed(null, said is null
                ? "the JSON had no \"action\" field"
                : $"\"{said}\" is not an action I know (click, setText, keys, launch, wait, done, lost)");

        int? index = null;
        if (root.TryGetProperty("target", out var target))
        {
            if (target.ValueKind == JsonValueKind.Number) index = target.GetInt32();
            else if (target.ValueKind == JsonValueKind.String && int.TryParse(target.GetString(), out var parsed)) index = parsed;
        }

        var text = root.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;
        var process = root.TryGetProperty("process", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
        var why = root.TryGetProperty("why", out var w) && w.ValueKind == JsonValueKind.String ? w.GetString() ?? "" : "";

        List<string>? keys = null;
        if (root.TryGetProperty("keys", out var k) && k.ValueKind == JsonValueKind.Array)
            keys = k.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList();

        var destructive = root.TryGetProperty("destructive", out var d) &&
                          (d.ValueKind == JsonValueKind.True || (d.ValueKind == JsonValueKind.String && bool.TryParse(d.GetString(), out var b) && b));

        var confidence = root.TryGetProperty("confidence", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetDouble() : 0;

        if (kind is AskActionKind.Click or AskActionKind.SetText && index is null)
            return new Parsed(null, $"the action {kind} needs a \"target\" number and the answer had none");

        return new Parsed(new AskAnswer(kind, index, text, keys, process, destructive, Math.Clamp(confidence, 0, 1), why), null);
    }

    /// <summary>
    /// An answer the app cannot use, with the code the window says it by. Thrown rather than returned so a caller cannot
    /// forget it, and typed rather than matched on its words: the session used to read the exception's text to decide
    /// which of three things had happened, and a message that changed its wording would have moved every one of them
    /// into the same bucket without a test failing. It is an InvalidOperationException because that is what this always
    /// was to every caller, and a caller that catches one still catches this.
    /// </summary>
    public sealed class AskAnswerUnusableException : InvalidOperationException
    {
        public AskAnswerUnusableException(string code, string message) : base(message) => Code = code;

        /// <summary>ask-model-nocontrol, ask-model-ambiguous or ask-model-unreadable.</summary>
        public string Code { get; }
    }

    /// <summary>Matches the chosen number back to the control that was offered, and refuses anything else.</summary>
    public static AskAction ToAction(AskAnswer answer, IReadOnlyList<ElementTarget> candidates)
    {
        ElementTarget? target = null;
        if (answer.Index is { } index)
        {
            if (index < 0 || index >= candidates.Count)
                throw new AskAnswerUnusableException("ask-model-nocontrol",
                    $"the model chose control {index}, which was not on the list it was given");
            target = candidates[index];
        }

        if (answer.Kind is AskActionKind.Click or AskActionKind.SetText or AskActionKind.Keys && target is null)
            throw new AskAnswerUnusableException("ask-model-nocontrol",
                $"the model answered {answer.Kind} without naming a control");

        return new AskAction
        {
            Kind = answer.Kind!.Value,
            Target = target,
            Text = answer.Text,
            Keys = answer.Keys,
            Process = answer.Process,
            Destructive = answer.Destructive,
            Why = answer.Why,
        };
    }

    private static AskActionKind? ParseKind(string? action) => action?.Trim().ToLowerInvariant() switch
    {
        "click" or "invoke" or "press" => AskActionKind.Click,
        "settext" or "type" or "set_text" => AskActionKind.SetText,
        "keys" or "hotkey" or "shortcut" => AskActionKind.Keys,
        "launch" or "open" or "start" => AskActionKind.Launch,
        "wait" or "sleep" => AskActionKind.Wait,
        "done" or "finished" or "complete" => AskActionKind.Done,
        "lost" or "cannot_see" or "stuck" => AskActionKind.Lost,
        _ => null,
    };

    /// <summary>What the model actually said, for a message a person will read. Never the whole envelope.</summary>
    public static string? Said(string body)
    {
        var content = ContentOf(body);
        if (string.IsNullOrWhiteSpace(content)) return null;
        return content.Length <= 400 ? content : content[..400] + "...";
    }

    /// <summary>Pulls the assistant's text out of a chat completion, or the whole body if it is already the answer.</summary>
    private static string? ContentOf(string body)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            // Some endpoints answer with plain text when they are unhappy. That text is the answer, and it is
            // more useful than a parse error.
            return body;
        }

        using var _ = doc;
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
        {
            var first = choices[0];
            if (first.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var content) &&
                content.ValueKind == JsonValueKind.String)
                return content.GetString();
            if (first.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                return text.GetString();
            return null;
        }
        return body;
    }
}
