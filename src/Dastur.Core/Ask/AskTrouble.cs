using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;

namespace Dastur.Core.Ask;

/// <summary>
/// Turns a failed model call into a sentence a person can act on.
///
/// The exception's own message is not that sentence: it carries an address and a port ("Connection refused
/// (127.0.0.1:9)"), or the name of a type, and a person reading the window learns nothing except that something
/// technical went wrong. The technical text is kept in the record for whoever is diagnosing it; what the person sees
/// says what to check.
/// </summary>
public static class AskTrouble
{
    public static string Explain(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is TaskCanceledException or TimeoutException or OperationCanceledException)
                return "it took too long to answer, so the ask was given up";
            if (e is HttpRequestException { StatusCode: { } code })
                return code switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        "it refused the request, so the name it is set to may be wrong or it may need a key",
                    HttpStatusCode.NotFound =>
                        "it answered, but not at the address this app asks, so check the address under the box",
                    _ => "it answered with an error, so it is not able to take this ask right now",
                };
            if (e is HttpRequestException or SocketException)
                return "nothing answered at the address it is set to, so check that the model is running and that the address is right";
            if (e is JsonException or FormatException)
                return "it answered with something this app cannot read as a reply, so check that it speaks the OpenAI format";
        }

        return "the model could not be asked";
    }
}
