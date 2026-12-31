using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Dastur.Core.Model;

namespace Dastur.Core.Ask;

/// <summary>
/// Where the model lives: a base URL, a model name and a key, all from the environment or the command line.
/// No vendor is baked in; anything that speaks the OpenAI chat shape works, and a different shape is one
/// adapter next to this one rather than a change anywhere else.
/// </summary>
public sealed class AskModelOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434/v1";
    public string Model { get; set; } = "";
    public string? ApiKey { get; set; }
    public int TimeoutSeconds { get; set; } = 60;
    public int MaxControls { get; set; } = 200;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Model);

    public static AskModelOptions FromEnvironment() => Load(null);

    /// <summary>
    /// The model to use, in the order a person would expect: what the environment says for this run, then what they
    /// typed into the window, then nothing. The key is only ever read from the environment.
    /// </summary>
    public static AskModelOptions Load(string? libraryRoot)
    {
        var saved = Dastur.Core.Store.ModelSettings.Load(libraryRoot);
        var endpoint = Environment.GetEnvironmentVariable("DASTUR_MODEL_BASE_URL")
                       ?? Environment.GetEnvironmentVariable("DASTUR_HEAL_BASE_URL")
                       ?? (string.IsNullOrWhiteSpace(saved.Endpoint) ? "http://localhost:11434/v1" : saved.Endpoint);
        return new AskModelOptions
        {
            BaseUrl = endpoint,
            Model = Environment.GetEnvironmentVariable("DASTUR_MODEL")
                    ?? Environment.GetEnvironmentVariable("DASTUR_HEAL_MODEL")
                    ?? saved.Model,
            ApiKey = Environment.GetEnvironmentVariable("DASTUR_MODEL_KEY")
                     ?? Environment.GetEnvironmentVariable("DASTUR_HEAL_KEY"),
        };
    }
}

/// <summary>
/// What one question to the model actually was: whether it was shown a picture of the screen, how long it took,
/// what came back. Kept so a run can say in its own trail that the model never saw the screen, instead of
/// quietly answering from the control list.
/// </summary>
/// <summary>What one Test press found: whether the endpoint answered as a model, what it said, and how long it took.</summary>
/// <param name="Code">Which answer this is, as a token the window's own table has a sentence for: ok, no-name,
/// no-answer, http, not-a-model. The window says the sentence; the code is what a check reads, so a check never has to
/// know the words of the language the window is in, and an Arabic window is not left with an English answer.</param>
/// <param name="Status">The HTTP status the address answered with, when there was one: the sentence for an address that
/// answers but not as a model names it.</param>
public sealed record ModelProbe(bool Ok, string Said, long Ms, string? Trouble = null, string Code = "", int Status = 0);

public sealed record ModelCall(bool SawTheScreen, long LatencyMs, int Status, bool AskedAgainWithoutThePicture, string? Note);

/// <summary>One question to a model, one action back. The protocol itself lives in the engine, so it is tested without a network.</summary>
public sealed class AskModel
{
    private readonly AskModelOptions _options;
    private readonly HttpClient _http;

    public AskModel(AskModelOptions options, HttpClient? http = null)
    {
        _options = options;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds) };
    }

    public AskModelOptions Options => _options;

    /// <summary>How the last question was actually asked. Null until the model has been asked once.</summary>
    public ModelCall? LastCall { get; private set; }

    public AskAction Next(AskContext context, IReadOnlyList<ElementTarget> candidates, string windowTitle, byte[]? screenshotPng)
    {
        if (!_options.IsConfigured)
            throw new InvalidOperationException("no model is configured: set DASTUR_MODEL (and DASTUR_MODEL_BASE_URL, DASTUR_MODEL_KEY for a hosted one)");

        var offered = candidates.Take(_options.MaxControls).ToList();
        var image = screenshotPng is { Length: > 0 } ? "data:image/png;base64," + Convert.ToBase64String(screenshotPng) : null;

        var started = Environment.TickCount64;
        var (status, body) = Post(AskProtocol.BuildRequest(_options.Model, context, offered, windowTitle, image));

        // A model that cannot see pictures is not a reason to give up: the numbered list of controls is the
        // real signal, and the picture is help. The second attempt is recorded, so a step answered without the
        // screen says so rather than looking like it was shown one.
        var firstStatus = status;
        var askedAgain = false;
        string? note = null;
        if (!Ok(status) && image is not null && RefusesPictures(status))
        {
            (status, body) = Post(AskProtocol.BuildRequest(_options.Model, context, offered, windowTitle, null));
            askedAgain = true;
            note = $"the endpoint refused the picture ({(int)firstStatus}), so this step was answered from the control list alone";
        }

        LastCall = new ModelCall(
            SawTheScreen: image is not null && !askedAgain,
            LatencyMs: Environment.TickCount64 - started,
            Status: (int)status,
            AskedAgainWithoutThePicture: askedAgain,
            Note: note);

        if (!Ok(status))
            throw new InvalidOperationException($"the model endpoint answered {(int)status}: {Short(body)}");

        var parsed = AskProtocol.ParseStrict(body);

        // Small models miss the shape the first time. Ask once more, with its own answer and exactly what was wrong
        // with it in the conversation, before deciding it cannot do this.
        if (parsed.Answer is null)
        {
            var repair = AskProtocol.BuildRequest(
                _options.Model, context, offered, windowTitle, image, AskProtocol.Said(body) ?? "", parsed.Problem);
            var (retryStatus, retryBody) = Post(repair);
            if (Ok(retryStatus))
            {
                var second = AskProtocol.ParseStrict(retryBody);
                body = retryBody;
                parsed = second.Answer is null && parsed.Problem is not null
                    ? new AskProtocol.Parsed(null, parsed.Problem + "; and then: " + second.Problem)
                    : second;
            }
        }

        if (parsed.Answer is null)
            throw new AskProtocol.AskAnswerUnusableException("ask-model-unreadable",
                "the model did not answer with an action (" + (parsed.Problem ?? "no reason given") +
                "); it said: " + (AskProtocol.Said(body) ?? Short(body)));

        return AskProtocol.ToAction(parsed.Answer, offered);
    }

    /// <summary>
    /// Asks whether the screen shows the finished task. One word back, and anything that is not a clear yes counts
    /// as no: a run may only end when the answer is unambiguous.
    /// </summary>
    public FinishAnswer IsDone(AskContext context, IReadOnlyList<ElementTarget> candidates, string windowTitle)
    {
        if (!_options.IsConfigured) return new FinishAnswer { Said = "no model is configured to ask" };

        var offered = candidates.Take(_options.MaxControls).ToList();
        var words = AskProtocol.DoneInstructions(context, offered, windowTitle);

        // The same rule as the action question: the picture is help, and a model that cannot take one is asked
        // without it. Whether it actually saw the screen is recorded, because a yes from a model that only read a
        // list of control names is a guess and must not end a run.
        var image = context.Screenshot is { Length: > 0 }
            ? "data:image/png;base64," + Convert.ToBase64String(context.Screenshot)
            : null;

        var (status, body) = Post(DoneRequest(words, image));
        var sawTheScreen = image is not null;

        if (!Ok(status) && image is not null && RefusesPictures(status))
        {
            (status, body) = Post(DoneRequest(words, null));
            sawTheScreen = false;
        }

        if (!Ok(status))
            return new FinishAnswer { Said = $"the endpoint refused the question ({(int)status})" };

        var raw = (AskProtocol.Said(body) ?? "").Trim();
        var said = raw.Trim('.').ToLowerInvariant();
        var done = said.StartsWith("done") || said == "yes" || said.StartsWith("yes,");
        return new FinishAnswer
        {
            Done = done,
            SawTheScreen = sawTheScreen,
            Said = raw.Length == 0 ? "it answered with nothing" : raw,
        };
    }

    private string DoneRequest(string words, string? image)
    {
        var messages = new List<object>
        {
            new { role = "system", content = "You check whether a Windows task has finished. You answer with one word: done or no." },
        };

        if (image is not null)
        {
            messages.Add(new
            {
                role = "user",
                content = new object[]
                {
                    new { type = "text", text = words },
                    new { type = "image_url", image_url = new { url = image } },
                },
            });
        }
        else
        {
            messages.Add(new { role = "user", content = words });
        }

        return JsonSerializer.Serialize(new
        {
            model = _options.Model,
            temperature = 0,
            max_tokens = 8,
            messages,
        });
    }

    /// <summary>
    /// Asks the endpoint one small question and says whether it answered. This is what the window's Test button calls:
    /// a person who has typed an address and a name has no way to know whether the pair works until a run fails, and a
    /// failure at the end of a task is the worst moment to learn it. The question is the same shape Ask uses, because
    /// "it lists its models" and "it can answer" are different facts and only the second one matters here.
    /// </summary>
    public ModelProbe Probe()
    {
        if (!_options.IsConfigured) return new ModelProbe(false, "no model name was given, so there is nothing to ask", 0, null, "no-name");

        var started = Environment.TickCount64;
        string payload = JsonSerializer.Serialize(new
        {
            model = _options.Model,
            messages = new[]
            {
                new { role = "system", content = "Answer with the single word ready and nothing else." },
                new { role = "user", content = "ready?" },
            },
            max_tokens = 8,
            temperature = 0,
        });

        try
        {
            var (status, body) = Post(payload);
            var ms = Environment.TickCount64 - started;
            if (!Ok(status))
                return new ModelProbe(false, $"the address answered {(int)status}, so it is there but it would not answer as a model", ms,
                    null, "http", (int)status);

            var said = AskProtocol.Said(body) ?? "";
            // An endpoint that answers 200 with an error object has answered, but not as a model. Both halves are
            // required: something that reads as a reply, out of a body shaped like a chat completion.
            return string.IsNullOrWhiteSpace(said) || !body.Contains("choices", StringComparison.OrdinalIgnoreCase)
                ? new ModelProbe(false, "the address answered, but with nothing that reads as a model's reply", ms, null, "not-a-model", (int)status)
                : new ModelProbe(true, said.Trim(), ms, null, "ok", (int)status);
        }
        catch (Exception ex)
        {
            // The same sentence a person gets from a run that could not reach its model: no address, port or exception
            // name, because none of that is something they can act on.
            return new ModelProbe(false,
                "nothing answered at that address, so check that the model is running and that the address is right", 
                Environment.TickCount64 - started, ex.GetType().Name, "no-answer");
        }
    }

    private (HttpStatusCode Status, string Body) Post(string payload)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl.TrimEnd('/') + "/chat/completions")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        if (!string.IsNullOrEmpty(_options.ApiKey))
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        using var response = Dastur.Core.Model.ModelPost.Send(_http, message);
        var body = new StreamReader(response.Content.ReadAsStream()).ReadToEnd();
        return (response.StatusCode, body);
    }

    private static bool Ok(HttpStatusCode status) => (int)status is >= 200 and < 300;

    /// <summary>
    /// The endpoint would not take the message as it was sent. With a picture attached that means it cannot read
    /// one, so the same question is worth asking again in words.
    /// </summary>
    private static bool RefusesPictures(HttpStatusCode status) => status is
        HttpStatusCode.BadRequest or
        HttpStatusCode.RequestEntityTooLarge or
        HttpStatusCode.UnsupportedMediaType or
        HttpStatusCode.UnprocessableEntity;

    private static string Short(string s) => s.Length <= 200 ? s : s[..200] + "...";
}
