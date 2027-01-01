using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dastur.Core.History;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// Waiting for a run's record. The case that matters is the ordering: a record written in the gap between the wait
/// starting and the wait first sleeping has to be seen by the first read. A wait that slept first would miss it, and the
/// report would then look exactly like a run that never happened - which is what the panel leg's 240-second give-up was.
/// These tests drive the clock and the sleep themselves, so the ordering is the only thing they can be passing on.
/// </summary>
public class RunRecordWaitTests
{
    private static RunRecord Record(string status) => new() { RunId = "r1", SkillId = "s1", Status = status };

    /// <summary>A clock and a sleep that move together, so no test waits in real time.</summary>
    private sealed class FakeClock
    {
        public long Now;
        public int Sleeps;
        public Func<int, Task> Delay => ms => { Sleeps++; Now += ms; return Task.CompletedTask; };
    }

    [Fact]
    public async Task A_record_that_is_already_there_is_seen_by_the_first_read_and_nothing_is_waited_for()
    {
        var clock = new FakeClock();
        var result = await RunRecordWait.ForAsync(
            () => new[] { Record("verified") }, () => clock.Now, delay: clock.Delay);

        Assert.True(result.Returned);
        Assert.Equal(1, result.Polls);
        Assert.Equal(0, clock.Sleeps);
        Assert.Equal(0, result.ElapsedMs);
        Assert.Equal("verified", result.Record!.Status);
    }

    [Fact]
    public async Task A_record_written_between_the_wait_starting_and_the_first_sleep_is_still_found()
    {
        // The completion lands in the gap: the first read finds nothing, and the record is there before the wait sleeps
        // for the first time. The second look has to see it.
        var clock = new FakeClock();
        var reads = 0;
        var result = await RunRecordWait.ForAsync(
            () => ++reads == 1 ? Array.Empty<RunRecord>() : new[] { Record("verified") },
            () => clock.Now, delay: clock.Delay);

        Assert.True(result.Returned);
        Assert.Equal(2, result.Polls);
        Assert.Equal(1, clock.Sleeps);
        Assert.Equal("verified", result.Record!.Status);
    }

    [Fact]
    public async Task A_record_that_never_arrives_expires_and_says_how_many_times_it_looked()
    {
        var clock = new FakeClock();
        var result = await RunRecordWait.ForAsync(
            () => Array.Empty<RunRecord>(), () => clock.Now, timeoutMs: 1000, pollMs: 200, delay: clock.Delay);

        Assert.False(result.Returned);
        Assert.True(result.Expired);
        Assert.Equal(5, result.Polls);
        Assert.Equal("no record yet", result.LastSaid);
        Assert.Contains("the time ran out", RunRecordWait.Said(result));
    }

    [Fact]
    public async Task A_read_that_throws_is_reported_as_its_own_ending_and_not_as_an_expiry()
    {
        // "Could not read" and "nothing was written" look the same from outside and mean opposite things: one is the
        // app unable to see, the other is a run that never happened. A wait that folded them together would send the
        // next reader looking for a run instead of at the reader.
        var clock = new FakeClock();
        var result = await RunRecordWait.ForAsync(
            () => throw new System.IO.IOException("the file is in use"), () => clock.Now, delay: clock.Delay);

        Assert.False(result.Returned);
        Assert.False(result.Expired);
        Assert.NotNull(result.Error);
        Assert.Contains("IOException", result.Error);
        Assert.Contains("the file is in use", result.Error);
        Assert.Contains("could not read", RunRecordWait.Said(result));
    }

    [Fact]
    public async Task Every_ending_says_something_and_the_three_are_told_apart()
    {
        var clock = new FakeClock();
        var found = await RunRecordWait.ForAsync(() => new[] { Record("verified") }, () => clock.Now, delay: clock.Delay);
        var expired = await RunRecordWait.ForAsync(() => Array.Empty<RunRecord>(), () => clock.Now, timeoutMs: 400, pollMs: 200, delay: clock.Delay);
        var broken = await RunRecordWait.ForAsync(() => throw new InvalidOperationException("no"), () => clock.Now, delay: clock.Delay);

        Assert.NotEqual(RunRecordWait.Said(found), RunRecordWait.Said(expired));
        Assert.NotEqual(RunRecordWait.Said(expired), RunRecordWait.Said(broken));
        Assert.NotEqual(RunRecordWait.Said(found), RunRecordWait.Said(broken));
        Assert.DoesNotContain("without a record, an expiry or an error", RunRecordWait.Said(found));
        Assert.DoesNotContain("without a record, an expiry or an error", RunRecordWait.Said(expired));
        Assert.DoesNotContain("without a record, an expiry or an error", RunRecordWait.Said(broken));
    }
}
