using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Dastur.Core.Ask;
using Dastur.Core.Replay;

namespace Dastur.Windows;

/// <summary>
/// Fills a generative slot with a model. It is handed the prompt the compiler wrote, the shape the answer has to
/// take and the facts the run already knows, so the same slot can be filled by a cheap local model or by an
/// expensive one without changing the skill. Anything it returns is a value, never an action: the run still
/// verifies the result before it calls itself finished.
/// </summary>
public sealed class ModelSlotFiller : ISlotFiller
{
    private readonly AskModelOptions _options;
    private readonly HttpClient _http;

    public ModelSlotFiller(AskModelOptions options, HttpClient? http = null)
    {
        _options = options;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(Math.Max(60, options.TimeoutSeconds)) };
    }

    public static ModelSlotFiller? FromEnvironment()
    {
        var options = AskModelOptions.FromEnvironment();
        return options.IsConfigured ? new ModelSlotFiller(options) : null;
    }

    public SlotFill Fill(SlotRequest request)
    {
        if (!_options.IsConfigured)
            return new SlotFill(null, "no model is configured: set DASTUR_MODEL", null);

        var payload = JsonSerializer.Serialize(new
        {
            model = _options.Model,
            temperature = 0.4,
            max_tokens = 500,
            messages = new object[]
            {
                new
                {
                    role = "system",
                    content = "You write one value for a Windows task that runs again and again. " +
                              "Answer with the value only: no quotes, no label, no explanation, nothing around it.",
                },
                new { role = "user", content = Prompt(request) },
            },
        });

        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl.TrimEnd('/') + "/chat/completions")
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json"),
            };
            if (!string.IsNullOrEmpty(_options.ApiKey))
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

            using var response = Dastur.Core.Model.ModelPost.Send(_http, message);
            var body = new StreamReader(response.Content.ReadAsStream()).ReadToEnd();
            if (!response.IsSuccessStatusCode)
                return new SlotFill(null, $"the model endpoint answered {(int)response.StatusCode}: {Short(body)}", _options.Model);

            var value = Answer(body);
            return string.IsNullOrWhiteSpace(value)
                ? new SlotFill(null, "the model answered with nothing", _options.Model)
                : new SlotFill(value!.Trim().Trim('"'), null, _options.Model);
        }
        catch (Exception ex)
        {
            return new SlotFill(null, ex.Message, _options.Model);
        }
    }

    /// <summary>What the model is asked, built from what the compiler stored with the slot.</summary>
    internal static string Prompt(SlotRequest request)
    {
        var known = request.Known.Count == 0
            ? "(nothing else is known about this run)"
            : string.Join("\n", request.Known.Select(kv => $"- {kv.Key} = {kv.Value}"));

        return $"""
            The task: {request.Skill.Name}
            What this value is for: {request.Slot.Prompt ?? request.Slot.Description}
            The shape of the answer: {request.Slot.Shape ?? "plain text"}
            What this run already knows:
            {known}

            Answer with the value only.
            """;
    }

    private static string? Answer(string body)
    {
        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0) return null;
        var first = choices[0];
        if (!first.TryGetProperty("message", out var message) || !message.TryGetProperty("content", out var content)) return null;
        return content.ValueKind == JsonValueKind.String ? content.GetString() : null;
    }

    private static string Short(string s) => s.Length <= 200 ? s : s[..200] + "...";
}
