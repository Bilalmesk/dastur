using System.Net;
using System.Text;
using Dastur.Core.Ask;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// Ask mode against a stub endpoint that speaks the same shape a real one does. This proves the adapter, the
/// request it sends and the mapping back to a control. It does not prove that any model reads a screenshot well.
/// </summary>
public class AskModelTests : IDisposable
{
    private readonly HttpListener _listener;
    private readonly string _url;
    private readonly Task _serving;
    private readonly List<string> _requests = new();
    private readonly List<string> _authorization = new();

    private string _reply = "";
    private int _status = 200;

    public AskModelTests()
    {
        var port = FreePort();
        _url = $"http://127.0.0.1:{port}/v1";
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _listener.Start();
        _serving = Task.Run(Serve);
    }

    private static int FreePort()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private void Serve()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try { context = _listener.GetContext(); }
            catch { return; }

            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            lock (_requests) _requests.Add(reader.ReadToEnd());
            lock (_authorization) _authorization.Add(context.Request.Headers["Authorization"] ?? "");

            var bytes = Encoding.UTF8.GetBytes(_reply);
            context.Response.StatusCode = _status;
            context.Response.ContentType = "application/json";
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.Close();
        }
    }

    public void Dispose()
    {
        _listener.Stop();
        _listener.Close();
        try { _serving.Wait(TimeSpan.FromSeconds(2)); } catch { /* the listener was closed under it */ }
    }

    private static string Completion(string content) =>
        "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":" + System.Text.Json.JsonSerializer.Serialize(content) + "}}]}";

    private static ElementTarget Body() => Build.Edit("Text editor", "15", "notepad");
    private static ElementTarget Save() => Build.Button("Save", "save", "notepad");

    private AskModel Model(string? key = "secret-key") => new(new AskModelOptions
    {
        BaseUrl = _url,
        Model = "stub-model",
        ApiKey = key,
        TimeoutSeconds = 5,
    });

    [Fact]
    public void It_sends_the_goal_and_the_controls_and_returns_the_control_it_chose()
    {
        _reply = Completion("{\"action\":\"click\",\"target\":1,\"why\":\"the Save button\",\"confidence\":0.9}");
        var candidates = new[] { Body(), Save() };

        var action = Model().Next(new AskContext { Goal = "save the note" }, candidates, "Untitled - Notepad", null);

        Assert.Equal(AskActionKind.Click, action.Kind);
        Assert.Same(candidates[1], action.Target);
        Assert.Equal("the Save button", action.Why);

        var sent = Assert.Single(_requests);
        Assert.Contains("save the note", sent);
        Assert.Contains("0. Edit name=", sent);
        Assert.Contains("1. Button name=", sent);
        Assert.Contains("stub-model", sent);
        Assert.Equal("Bearer secret-key", Assert.Single(_authorization));
    }

    [Fact]
    public void No_key_means_no_authorization_header_so_a_local_model_works()
    {
        _reply = Completion("{\"action\":\"done\",\"why\":\"already saved\"}");

        var action = Model(key: null).Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", null);

        Assert.Equal(AskActionKind.Done, action.Kind);
        Assert.Equal("", Assert.Single(_authorization));
    }

    [Fact]
    public void An_endpoint_that_answers_with_an_error_is_reported_not_swallowed()
    {
        _status = 401;
        _reply = "{\"error\":\"bad key\"}";

        var failed = Assert.Throws<InvalidOperationException>(() =>
            Model().Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", null));

        Assert.Contains("401", failed.Message);
    }

    [Fact]
    public void An_answer_that_is_not_an_action_stops_the_run_rather_than_guessing()
    {
        _reply = Completion("I think you should click Save.");

        var failed = Assert.Throws<InvalidOperationException>(() =>
            Model().Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", null));

        Assert.Contains("did not answer with an action", failed.Message);
    }

    [Fact]
    public void A_model_that_names_a_control_it_was_not_offered_is_refused()
    {
        _reply = Completion("{\"action\":\"click\",\"target\":9,\"why\":\"x\"}");

        var failed = Assert.Throws<InvalidOperationException>(() =>
            Model().Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", null));

        Assert.Contains("not on the list", failed.Message);
    }

    [Fact]
    public void Without_a_model_name_it_says_so_instead_of_calling_anything()
    {
        var model = new AskModel(new AskModelOptions { BaseUrl = _url, Model = "" });

        var failed = Assert.Throws<InvalidOperationException>(() =>
            model.Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", null));

        Assert.Contains("DASTUR_MODEL", failed.Message);
        Assert.Empty(_requests);
    }

    [Fact]
    public void A_screenshot_is_sent_as_an_image_part_when_there_is_one()
    {
        _reply = Completion("{\"action\":\"done\",\"why\":\"ok\"}");

        Model().Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", new byte[] { 1, 2, 3 });

        var sent = Assert.Single(_requests);
        Assert.Contains("image_url", sent);
        Assert.Contains("data:image/png;base64,", sent);
    }
}
