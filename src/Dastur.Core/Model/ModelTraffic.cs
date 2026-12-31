using System.Threading;

namespace Dastur.Core.Model;

/// <summary>
/// How many times this program has asked a model anything, and the one place it happens.
///
/// The promise Dastur makes is that a task recorded once runs again without a model. "This replay made no model calls" is
/// therefore a claim about every path that can reach a model - and a count kept at the call sites is only as good as the
/// author's list of call sites. A slot filled outside the healer, a fallback added next month, anything at all that asks
/// a model would leave the count at zero and the demo would report a zero that means less than it appears to.
///
/// So the count lives below every caller, in <see cref="ModelPost.Send"/> - the single method this program sends a model
/// request through - and <c>scripts/check-model-traffic.py</c> refuses a second one. The number is the delta across a
/// run, taken by the engine, so nothing has to remember to reset it.
/// </summary>
public static class ModelTraffic
{
    private static int _sent;

    /// <summary>Requests sent since the process started. Read as a delta across a run, never as a total.</summary>
    public static int Sent => Volatile.Read(ref _sent);

    /// <summary>One request to a model is about to be sent.</summary>
    public static void Sending() => Interlocked.Increment(ref _sent);

    /// <summary>Back to zero. For a test that needs to know its own number rather than the process's.</summary>
    public static void Reset() => Interlocked.Exchange(ref _sent, 0);
}

/// <summary>
/// The only place this program sends a request to a model.
///
/// Every model path - the ask, the healer, the slot filler - builds its own request and hands it here. Keeping the send
/// in one method is what makes <see cref="ModelTraffic.Sent"/> a fact rather than an enumeration: a path that does not
/// come through here cannot send anything, and the source check named above fails the build when one tries.
/// </summary>
public static class ModelPost
{
    public static HttpResponseMessage Send(HttpClient http, HttpRequestMessage message)
    {
        ModelTraffic.Sending();
        return http.Send(message);
    }

    public static async Task<HttpResponseMessage> SendAsync(HttpClient http, HttpRequestMessage message, CancellationToken cancellation = default)
    {
        ModelTraffic.Sending();
        return await http.SendAsync(message, cancellation).ConfigureAwait(false);
    }
}
