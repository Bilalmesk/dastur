using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Dastur.Core.History;

/// <summary>
/// How a wait for a run's record ended, and what it did on the way. Every field is here because a wait that ends badly
/// has to be able to say which of the ways it ended: it saw the record, its time ran out, or it could not read at all.
/// A wait reported as "not returned and not expired" is a report that has told the next reader nothing.
/// </summary>
/// <param name="Returned">The record was found and is in <paramref name="Record"/>.</param>
/// <param name="Expired">The time ran out without a record. Never true together with <paramref name="Returned"/>.</param>
/// <param name="Polls">How many times the wait looked. Zero means it never looked, which is its own fault.</param>
/// <param name="ElapsedMs">How long it waited, by the clock it was given.</param>
/// <param name="LastSaid">What the last look found, in words: "no record yet", or the status of the record it found.</param>
/// <param name="Error">What went wrong, when the wait could not read rather than finding nothing.</param>
/// <param name="Record">The record, when there is one.</param>
public sealed record RunRecordWaitResult(
    bool Returned, bool Expired, int Polls, long ElapsedMs, string LastSaid, string? Error, RunRecord? Record);

/// <summary>
/// Waiting for a run's record to be written.
///
/// It reads first and then sleeps, and it keeps reading until the record is there or the time is up. That order is the
/// point: a record written between the moment the wait begins and the moment it first sleeps is seen by the first read,
/// because the first read is what happens first. A wait that slept first and read afterwards would miss exactly that
/// case - the completion landing in the gap - and then look identical to a run that never happened.
///
/// Three endings, and there is no fourth: the record was found, the time ran out, or the read itself failed. The read
/// failing is not "no record yet" and is reported as its own thing, because a wait that cannot see and a run that never
/// wrote look the same from outside and mean opposite things.
/// </summary>
public static class RunRecordWait
{
    public static async Task<RunRecordWaitResult> ForAsync(
        Func<IReadOnlyList<RunRecord>> read,
        Func<long> clockMs,
        int timeoutMs = 120_000,
        int pollMs = 200,
        Func<int, Task>? delay = null)
    {
        var started = clockMs();
        var polls = 0;
        var lastSaid = "no record yet";
        while (clockMs() - started < timeoutMs)
        {
            polls++;
            RunRecord? found = null;
            try
            {
                var runs = read();
                found = runs.LastOrDefault();
                lastSaid = found is null ? "no record yet" : found.Status;
            }
            catch (Exception ex)
            {
                return new RunRecordWaitResult(false, false, polls, clockMs() - started, lastSaid,
                    ex.GetType().Name + ": " + ex.Message, null);
            }
            if (found is not null)
            {
                return new RunRecordWaitResult(true, false, polls, clockMs() - started, lastSaid, null, found);
            }
            await (delay ?? (ms => Task.Delay(ms)))(pollMs);
        }
        return new RunRecordWaitResult(false, true, polls, clockMs() - started, lastSaid, null, null);
    }

    /// <summary>
    /// The one line a report needs about this wait, so that a red run says which ending it was instead of leaving the
    /// next reader to work it out from three markers that can all be false at once.
    /// </summary>
    public static string Said(RunRecordWaitResult result)
    {
        if (result.Error is { Length: > 0 }) return "could not read the record: " + result.Error;
        if (result.Returned) return $"found the record after {result.Polls} look(s) and {result.ElapsedMs} ms: {result.LastSaid}";
        if (result.Expired) return $"no record after {result.Polls} look(s) and {result.ElapsedMs} ms, and the time ran out";
        return $"the wait ended without a record, an expiry or an error after {result.Polls} look(s) and {result.ElapsedMs} ms";
    }
}
