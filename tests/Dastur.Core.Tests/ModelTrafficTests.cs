using System.Net;
using Dastur.Core.Healing;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The model counter is the evidence for the one claim the whole promise rests on: a task recorded once runs again
/// without a model. A count kept at the call sites would be only as good as the author's list of call sites, so it is
/// kept below every caller, in the single method that sends a request - and these tests are written the way that claim
/// has to be tested: by making a request from a path nobody would have listed and requiring the number to rise.
/// </summary>
// The traffic counter is process-wide: ModelTraffic.Sent is one number for the whole process, and a run's count is the
// difference across it. So a test that reads it and a test that sends through it must not run at the same time, or one
// test's request lands inside the other's window and a run that asked nothing reports one call. xUnit runs classes in
// parallel by default; these two share a collection, which runs them one after the other.
[Collection("model-traffic")]
public class ModelTrafficTests
{
    /// <summary>A model endpoint that answers nothing useful, so a test can send a real request without a model.</summary>
    private sealed class StubHandler : HttpMessageHandler
    {
        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken) =>
            new(HttpStatusCode.OK) { Content = new StringContent("{\"choices\":[]}") };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(Send(request, cancellationToken));
    }

    private static void AskAModel()
    {
        using var http = new HttpClient(new StubHandler());
        using var message = new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:1/v1/chat/completions")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
        };
        using var response = ModelPost.Send(http, message);
    }

    [Fact]
    public void A_request_sent_anywhere_raises_the_count()
    {
        var before = ModelTraffic.Sent;

        AskAModel();

        Assert.Equal(before + 1, ModelTraffic.Sent);
    }

    [Fact]
    public void A_run_records_the_requests_its_own_work_made()
    {
        // A healer that asks a model the way any caller would: through the one sender. Nothing in the engine knows this
        // test exists, and the number still rises, because the count is below the caller rather than beside it.
        var resolver = new FakeResolver();
        resolver.Windows.Add("Notepad");
        resolver.Elements.Add(Build.Button("Save", "save-v2"));
        var desktop = new FakeDesktop();
        desktop.Files.Add(@"C:\work\note.txt");
        var healer = new SendingHealer();
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop, new FakeClock(), healer, new FakeScreen());

        var skill = new Skill
        {
            Name = "test",
            Steps = { Build.Invoke(Build.Button("Save", "save")) },
            Assertions =
            {
                new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" },
                new Assertion { Kind = AssertionKind.FileExists, Value = @"C:\work\note.txt" },
            },
        };

        var result = engine.Run(skill);

        Assert.True(healer.Asked);
        Assert.Equal(1, result.ModelCalls);
    }

    [Fact]
    public void A_run_that_asks_nothing_records_zero()
    {
        var resolver = new FakeResolver();
        resolver.Windows.Add("Notepad");
        resolver.Elements.Add(Build.Button("Save", "save"));
        var desktop = new FakeDesktop();
        desktop.Files.Add(@"C:\work\note.txt");
        var engine = new ReplayEngine(resolver, new FakeInput(), desktop, new FakeClock(), new FakeHealer(), new FakeScreen());

        var skill = new Skill
        {
            Name = "test",
            Steps = { Build.Invoke(Build.Button("Save", "save")) },
            Assertions =
            {
                new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" },
                new Assertion { Kind = AssertionKind.FileExists, Value = @"C:\work\note.txt" },
            },
        };

        var result = engine.Run(skill);

        Assert.Equal("verified", result.Status);
        Assert.Equal(0, result.ModelCalls);
    }

    /// <summary>A healer that really sends a request before it answers - the "path nobody would list".</summary>
    private sealed class SendingHealer : IHealer
    {
        public bool Asked { get; private set; }

        public HealProposal? Propose(HealRequest request)
        {
            Asked = true;
            AskAModel();
            var control = request.Candidates.FirstOrDefault(c => c.Target.AutomationId == "save-v2");
            return control is null ? null : new HealProposal { Target = control.Target, Confidence = 0.9 };
        }
    }
}
