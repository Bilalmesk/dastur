using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Dastur.Core.Healing;
using Dastur.Core.Model;
using Dastur.Core.Targeting;

namespace Dastur.Windows;

public sealed class HealOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434/v1";
    public string Model { get; set; } = "";
    public string? ApiKey { get; set; }
    public int TimeoutSeconds { get; set; } = 25;
    public int MaxCandidates { get; set; } = 250;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Model);

    public static HealOptions FromEnvironment()
    {
        return new HealOptions
        {
            BaseUrl = Environment.GetEnvironmentVariable("DASTUR_HEAL_BASE_URL") ?? "http://localhost:11434/v1",
            Model = Environment.GetEnvironmentVariable("DASTUR_HEAL_MODEL") ?? "",
            ApiKey = Environment.GetEnvironmentVariable("DASTUR_HEAL_KEY"),
        };
    }
}

/// <summary>
/// Asks a vision model which control on screen does what the step meant. It is given the candidates, so it
/// chooses from what is there rather than inventing a target, and it must answer with JSON. Everything it
/// returns is a proposal: whether it may be applied is decided by <see cref="HealPolicy"/>, not by the model.
/// </summary>
public sealed class ModelHealer : IHealer
{
    private readonly HealOptions _options;
    private readonly HttpClient _http;

    public ModelHealer(HealOptions options, HttpClient? http = null)
    {
        _options = options;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds) };
    }

    private string? _lastNote;

    private static bool RefusesPictures(System.Net.HttpStatusCode status) => status is
        System.Net.HttpStatusCode.BadRequest or
        System.Net.HttpStatusCode.RequestEntityTooLarge or
        System.Net.HttpStatusCode.UnsupportedMediaType or
        System.Net.HttpStatusCode.UnprocessableEntity;

    public HealProposal? Propose(HealRequest request)
    {
        if (!_options.IsConfigured)
            throw new InvalidOperationException("healing is not configured: set DASTUR_HEAL_MODEL (and DASTUR_HEAL_BASE_URL if it is not a local Ollama)");

        var started = Environment.TickCount64;
        var candidates = request.Candidates.Take(_options.MaxCandidates).ToList();
        _lastNote = null;
        var payload = BuildPayload(request, candidates, request.ScreenshotPng);
        var url = _options.BaseUrl.TrimEnd('/') + "/chat/completions";

        using var message = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        if (!string.IsNullOrEmpty(_options.ApiKey))
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        using var response = Dastur.Core.Model.ModelPost.Send(_http, message);
        var body = new StreamReader(response.Content.ReadAsStream()).ReadToEnd();
        var sawTheScreen = request.ScreenshotPng is { Length: > 0 };

        // A model that cannot read a picture answers 400 to one, and a healer that gives up there is a healer that
        // never works on a text-only model - which is the common case on a laptop. The same question is asked again
        // with the control list alone, and what happened is recorded rather than hidden.
        if (!response.IsSuccessStatusCode && sawTheScreen && RefusesPictures(response.StatusCode))
        {
            var firstStatus = (int)response.StatusCode;
            using var second = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(BuildPayload(request, candidates, null), Encoding.UTF8, "application/json"),
            };
            if (!string.IsNullOrEmpty(_options.ApiKey))
                second.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            using var retried = Dastur.Core.Model.ModelPost.Send(_http, second);
            body = new StreamReader(retried.Content.ReadAsStream()).ReadToEnd();
            sawTheScreen = false;
            if (!retried.IsSuccessStatusCode)
                throw new InvalidOperationException(
                    $"the healer endpoint answered {firstStatus} with the picture and {(int)retried.StatusCode} without it: {Short(body)}");
            _lastNote = $"the endpoint refused the picture ({firstStatus}), so the healer answered from the control list alone";
        }
        else if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"the healer endpoint answered {(int)response.StatusCode}: {Short(body)}");
        }

        var answer = ParseAnswer(body);
        if (answer is null) return null;

        var latency = Environment.TickCount64 - started;
        if (answer.Index is null)
        {
            return new HealProposal
            {
                Target = null,
                Confidence = answer.Confidence,
                Rationale = answer.Rationale,
                Model = _options.Model,
                LatencyMs = latency,
                SawTheScreen = sawTheScreen,
                Note = _lastNote,
            };
        }

        if (answer.Index < 0 || answer.Index >= candidates.Count)
            throw new InvalidOperationException($"the healer chose candidate {answer.Index}, which was not offered");

        return new HealProposal
        {
            Target = candidates[answer.Index.Value].Target,
            Confidence = answer.Confidence,
            Rationale = answer.Rationale,
            Model = _options.Model,
            LatencyMs = latency,
            SawTheScreen = sawTheScreen,
            Note = _lastNote,
        };
    }

    private string BuildPayload(HealRequest request, IReadOnlyList<FoundElement> candidates, byte[]? screenshot)
    {
        var list = new StringBuilder();
        for (var i = 0; i < candidates.Count; i++)
        {
            var t = candidates[i].Target;
            list.AppendLine($"{i}. {t.ControlType ?? "control"} name=\"{t.Name ?? ""}\" id=\"{t.AutomationId ?? ""}\" class=\"{t.ClassName ?? ""}\" at={(t.LastBounds is null ? "?" : $"{t.LastBounds.X},{t.LastBounds.Y}")}");
        }

        // Kept out of the raw string so the braces are literal.
        const string shape = "{\"index\": <number or null>, \"confidence\": <0 to 1>, \"rationale\": \"<one short sentence>\"}";
        var text = $"""
            Repair one step of a recorded Windows task.

            The step meant to: {request.Intent}
            It was looking for: {request.Wanted.Describe()}
            Why that failed: {request.WhyItFailed}
            Window on screen: {request.WindowTitle}

            Controls on screen right now:
            {list}

            Choose the one control that does what the step meant. If none of them does, choose null.
            Answer with JSON only, no prose and no code fences:
            {shape}
            """;

        var messages = new List<object>
        {
            new { role = "system", content = "You repair automation steps. You answer with JSON and nothing else." },
        };

        if (screenshot is { Length: > 0 })
        {
            var dataUrl = "data:image/png;base64," + Convert.ToBase64String(screenshot);
            messages.Add(new
            {
                role = "user",
                content = new object[]
                {
                    new { type = "text", text },
                    new { type = "image_url", image_url = new { url = dataUrl } },
                },
            });
        }
        else
        {
            messages.Add(new { role = "user", content = text });
        }

        var body = new
        {
            model = _options.Model,
            temperature = 0,
            max_tokens = 300,
            messages,
        };
        return JsonSerializer.Serialize(body);
    }

    internal sealed record Answer(int? Index, double Confidence, string Rationale);

    /// <summary>Tolerant of a model that wraps its JSON in prose or fences, strict about what the JSON says.</summary>
    internal static Answer? ParseAnswer(string body)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }

        using var _ = doc;
        if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            return null;

        var content = choices[0].GetProperty("message").GetProperty("content").GetString() ?? "";
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start < 0 || end <= start) return null;

        JsonDocument inner;
        try
        {
            inner = JsonDocument.Parse(content[start..(end + 1)]);
        }
        catch (JsonException)
        {
            return null;
        }

        using var _inner = inner;
        var root = inner.RootElement;

        int? index = null;
        if (root.TryGetProperty("index", out var indexElement))
        {
            if (indexElement.ValueKind == JsonValueKind.Number) index = indexElement.GetInt32();
            else if (indexElement.ValueKind == JsonValueKind.String && int.TryParse(indexElement.GetString(), out var parsed)) index = parsed;
        }

        double confidence = 0;
        if (root.TryGetProperty("confidence", out var confidenceElement) && confidenceElement.ValueKind == JsonValueKind.Number)
            confidence = confidenceElement.GetDouble();

        var rationale = root.TryGetProperty("rationale", out var r) ? r.GetString() ?? "" : "";
        return new Answer(index, Math.Clamp(confidence, 0, 1), rationale);
    }

    private static string Short(string s) => s.Length <= 200 ? s : s[..200] + "...";
}
