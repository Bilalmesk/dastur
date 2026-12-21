using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using Dastur.Core.Ask;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A model that cannot be asked has to produce a sentence a person can act on. The exception's own message carries an
/// address, a port or a type name, and none of those belong in the window.
/// </summary>
public class AskTroubleTests
{
    private static void AssertPlain(string sentence)
    {
        Assert.DoesNotContain("http", sentence, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("127.0.0.1", sentence);
        Assert.DoesNotContain(":", sentence);
        Assert.DoesNotContain("Exception", sentence, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Socket", sentence, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(sentence));
    }

    [Fact]
    public void Nothing_answering_says_to_check_the_model_is_running_and_the_address_is_right()
    {
        var sentence = AskTrouble.Explain(new HttpRequestException("Connection refused (127.0.0.1:9)"));

        AssertPlain(sentence);
        Assert.Contains("nothing answered", sentence);
        Assert.Contains("address", sentence);
    }

    [Fact]
    public void A_refused_key_says_the_name_may_be_wrong()
    {
        var refused = AskTrouble.Explain(new HttpRequestException("unauthorized", null,
            HttpStatusCode.Unauthorized));

        AssertPlain(refused);
        Assert.Contains("refused the request", refused);
    }

    [Fact]
    public void A_slow_model_says_it_took_too_long()
    {
        Assert.Contains("too long", AskTrouble.Explain(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of 100 seconds")));
        Assert.Contains("too long", AskTrouble.Explain(new TimeoutException()));
    }

    [Fact]
    public void An_answer_that_is_not_a_reply_says_so()
    {
        AssertPlain(AskTrouble.Explain(new JsonException("'<' is an invalid start of a value. Path: $ | LineNumber: 0")));
        Assert.Contains("cannot read", AskTrouble.Explain(new JsonException("nope")));
    }

    [Fact]
    public void A_socket_that_is_not_there_and_anything_unexpected_are_both_plain()
    {
        AssertPlain(AskTrouble.Explain(new SocketException((int)SocketError.ConnectionRefused)));
        AssertPlain(AskTrouble.Explain(new InvalidOperationException("something nobody predicted")));
    }
}
