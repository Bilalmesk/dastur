using System.Net.Http.Headers;
using System.Text;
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

    public static AskModelOptions FromEnvironment()
    {
        return new AskModelOptions
        {
            BaseUrl = Environment.GetEnvironmentVariable("DASTUR_MODEL_BASE_URL")
                      ?? Environment.GetEnvironmentVariable("DASTUR_HEAL_BASE_URL")
                      ?? "http://localhost:11434/v1",
            Model = Environment.GetEnvironmentVariable("DASTUR_MODEL")
                    ?? Environment.GetEnvironmentVariable("DASTUR_HEAL_MODEL")
                    ?? "",
            ApiKey = Environment.GetEnvironmentVariable("DASTUR_MODEL_KEY")
                     ?? Environment.GetEnvironmentVariable("DASTUR_HEAL_KEY"),
        };
    }
}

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

    public AskAction Next(AskContext context, IReadOnlyList<ElementTarget> candidates, string windowTitle, byte[]? screenshotPng)
    {
        if (!_options.IsConfigured)
            throw new InvalidOperationException("no model is configured: set DASTUR_MODEL (and DASTUR_MODEL_BASE_URL, DASTUR_MODEL_KEY for a hosted one)");

        var offered = candidates.Take(_options.MaxControls).ToList();
        var image = screenshotPng is { Length: > 0 } ? "data:image/png;base64," + Convert.ToBase64String(screenshotPng) : null;
        var payload = AskProtocol.BuildRequest(_options.Model, context, offered, windowTitle, image);

        using var message = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl.TrimEnd('/') + "/chat/completions")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        if (!string.IsNullOrEmpty(_options.ApiKey))
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        using var response = _http.Send(message);
        var body = new StreamReader(response.Content.ReadAsStream()).ReadToEnd();
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"the model endpoint answered {(int)response.StatusCode}: {Short(body)}");

        var answer = AskProtocol.Parse(body)
                     ?? throw new InvalidOperationException("the model did not answer with an action: " + Short(body));

        return AskProtocol.ToAction(answer, offered);
    }

    private static string Short(string s) => s.Length <= 200 ? s : s[..200] + "...";
}
