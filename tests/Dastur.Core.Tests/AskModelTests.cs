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
// The traffic counter is process-wide: ModelTraffic.Sent is one number for the whole process, and a run's count is the
// difference across it. So a test that reads it and a test that sends through it must not run at the same time, or one
// test's request lands inside the other's window and a run that asked nothing reports one call. xUnit runs classes in
// parallel by default; these two share a collection, which runs them one after the other.
[Collection("model-traffic")]
public class AskModelTests : IDisposable
{
    private readonly HttpListener _listener;
    private readonly string _url;
    private readonly Task _serving;
    private readonly List<string> _requests = new();
    private readonly List<string> _authorization = new();

    private string _reply = "";
    private readonly Queue<string> _replies = new();
    private int _status = 200;
    private bool _refusePictures;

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
            var sent = reader.ReadToEnd();
            lock (_requests) _requests.Add(sent);
            lock (_authorization) _authorization.Add(context.Request.Headers["Authorization"] ?? "");

            // An endpoint that will not take a picture answers the way a real one does, so the adapter's
            // second attempt can be proven without a network.
            var status = _status;
            string reply;
            lock (_replies) reply = _replies.Count > 0 ? _replies.Dequeue() : _reply;
            if (_refusePictures && sent.Contains("image_url"))
            {
                status = 400;
                reply = "{\"error\":\"this model does not accept images\"}";
            }

            var bytes = Encoding.UTF8.GetBytes(reply);
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.Close();
        }
    }

    // The window's Test button asks the same question a run would, so a person can find out that their address works
    // before a task fails at the end. These are the three answers it can give.
    [Fact]
    public void Probe_says_it_answered_when_the_endpoint_answers_as_a_model()
    {
        _reply = "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"ready\"}}]}";
        var probe = new AskModel(new AskModelOptions { BaseUrl = _url, Model = "stub" }).Probe();
        Assert.True(probe.Ok);
        Assert.Equal("ready", probe.Said);
        lock (_requests) Assert.Contains(_requests, r => r.Contains("\"max_tokens\""));
    }

    [Fact]
    public void Probe_says_nothing_answered_when_nothing_is_listening()
    {
        // A port that was free a moment ago and has nothing on it: the same thing a person gets when the model is not
        // started, and the sentence has to name what to check rather than what the operating system said.
        var port = FreePort();
        var probe = new AskModel(new AskModelOptions { BaseUrl = $"http://127.0.0.1:{port}/v1", Model = "stub" }).Probe();
        Assert.False(probe.Ok);
        Assert.Contains("nothing answered at that address", probe.Said);
        Assert.Contains("check that the model is running", probe.Said);
        Assert.DoesNotContain(port.ToString(), probe.Said);
    }

    [Fact]
    public void Probe_says_it_answered_but_not_as_a_model_when_the_body_is_an_error()
    {
        _reply = "{\"error\":\"model not found\"}";
        var probe = new AskModel(new AskModelOptions { BaseUrl = _url, Model = "stub" }).Probe();
        Assert.False(probe.Ok);
        Assert.Contains("nothing that reads as a model", probe.Said);
    }

    [Fact]
    public void Probe_says_there_is_nothing_to_ask_without_a_model_name()
    {
        var probe = new AskModel(new AskModelOptions { BaseUrl = _url, Model = "" }).Probe();
        Assert.False(probe.Ok);
        Assert.Contains("no model name", probe.Said);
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

        var failed = Assert.Throws<AskProtocol.AskAnswerUnusableException>(() =>
            Model().Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", null));

        Assert.Contains("did not answer with an action", failed.Message);
        Assert.Equal("ask-model-unreadable", failed.Code);
    }

    [Fact]
    public void A_model_that_names_a_control_it_was_not_offered_is_refused()
    {
        _reply = Completion("{\"action\":\"click\",\"target\":9,\"why\":\"x\"}");

        var failed = Assert.Throws<AskProtocol.AskAnswerUnusableException>(() =>
            Model().Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", null));

        Assert.Contains("not on the list", failed.Message);
        Assert.Equal("ask-model-nocontrol", failed.Code);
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

        var model = Model();
        model.Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", new byte[] { 1, 2, 3 });

        var sent = Assert.Single(_requests);
        Assert.Contains("image_url", sent);
        Assert.Contains("data:image/png;base64,", sent);
        Assert.True(model.LastCall!.SawTheScreen);
        Assert.False(model.LastCall.AskedAgainWithoutThePicture);
    }

    [Fact]
    public void A_model_that_cannot_see_pictures_is_asked_again_without_one_and_the_run_says_so()
    {
        _refusePictures = true;
        _reply = Completion("{\"action\":\"click\",\"target\":0,\"why\":\"the Save button\"}");

        var model = Model();
        var action = model.Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", new byte[] { 1, 2, 3 });

        Assert.Equal(AskActionKind.Click, action.Kind);
        Assert.Equal(2, _requests.Count);
        Assert.Contains("image_url", _requests[0]);
        Assert.DoesNotContain("image_url", _requests[1]);

        Assert.NotNull(model.LastCall);
        Assert.False(model.LastCall!.SawTheScreen);
        Assert.True(model.LastCall.AskedAgainWithoutThePicture);
        Assert.Equal(200, model.LastCall.Status);
        Assert.Contains("control list alone", model.LastCall.Note);
    }

    [Fact]
    public void A_model_that_answers_with_prose_is_asked_once_more_and_the_second_answer_is_used()
    {
        _replies.Enqueue(Completion("I would click the Save button."));
        _replies.Enqueue(Completion("{\"action\":\"click\",\"target\":0,\"why\":\"the Save button\"}"));

        var action = Model().Next(new AskContext { Goal = "save" }, new[] { Save() }, "w", null);

        Assert.Equal(AskActionKind.Click, action.Kind);
        Assert.Equal(2, _requests.Count);
        Assert.Contains("I would click the Save button.", _requests[1]);
        Assert.Contains("could not be used", _requests[1]);
    }

    [Fact]
    public void A_broken_object_is_an_unusable_answer_and_not_a_crash()
    {
        _replies.Enqueue(Completion("{\"action\":\"click\",\"target\":0,\"why\":\"unterminated}"));
        _replies.Enqueue(Completion("{\"action\":\"done\",\"why\":\"already saved\"}"));

        var action = Model().Next(new AskContext { Goal = "save" }, new[] { Save() }, "w", null);

        Assert.Equal(AskActionKind.Done, action.Kind);
        Assert.Equal(2, _requests.Count);
    }

    [Fact]
    public void An_answer_that_never_becomes_json_reports_what_the_model_actually_said()
    {
        _replies.Enqueue(Completion("Sure! Here is my plan: click things."));
        _replies.Enqueue(Completion("Still prose, sorry."));

        var failed = Assert.Throws<AskProtocol.AskAnswerUnusableException>(() =>
            Model().Next(new AskContext { Goal = "save" }, new[] { Save() }, "w", null));

        Assert.Contains("it said", failed.Message);
        Assert.Equal("ask-model-unreadable", failed.Code);
        Assert.Contains("Still prose", failed.Message);
        Assert.DoesNotContain("choices", failed.Message);
    }

    [Fact]
    public void An_error_that_is_not_about_the_picture_is_reported_without_a_second_attempt()
    {
        _status = 401;
        _reply = "{\"error\":\"bad key\"}";

        var model = Model();
        var failed = Assert.Throws<InvalidOperationException>(() =>
            model.Next(new AskContext { Goal = "g" }, new[] { Save() }, "w", new byte[] { 1, 2, 3 }));

        Assert.Contains("401", failed.Message);
        Assert.Single(_requests);
        Assert.False(model.LastCall!.AskedAgainWithoutThePicture);
    }
}
