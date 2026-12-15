using System;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroAlloc.Resilience.Tests;

// A call whose token cannot be cancelled reuses one CancellationTokenSource per proxy. The source
// may go back only after TryReset succeeded, which it must not once its timeout has fired.

// Hangs when told to, until the token passed to it is cancelled; otherwise records the state of
// the token it was given and returns.
public sealed class TokenProbeImpl : ISlowService
{
    public bool HangNext;
    public bool CancelledOnEntry;

    public async ValueTask<string> GetAsync(string id, CancellationToken ct)
    {
        CancelledOnEntry = ct.IsCancellationRequested;
        if (!HangNext) return "ok";
        HangNext = false;
        await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
        return "unreachable";
    }
}

public class PooledTimeoutSourceTests
{
    private static ISlowServiceResilienceProxy Create(TokenProbeImpl inner, int totalMs) =>
        new(inner, new SlowServiceResiliencePolicies { Timeout = new TimeoutPolicy(totalMs) });

    [Fact]
    public async Task AfterATimeout_TheNextCallGetsAFreshSource()
    {
        var inner = new TokenProbeImpl { HangNext = true };
        var proxy = Create(inner, totalMs: 50);

        var timedOut = async () => await proxy.GetAsync("a", CancellationToken.None).ConfigureAwait(true);
        await timedOut.Should().ThrowAsync<OperationCanceledException>().ConfigureAwait(true);

        // The timed-out source was cancelled: handing it to the next call would start that call
        // already cancelled.
        (await proxy.GetAsync("b", CancellationToken.None).ConfigureAwait(true)).Should().Be("ok");
        inner.CancelledOnEntry.Should().BeFalse();
    }

    [Fact]
    public async Task AReusedSource_StillTimesOutALaterCall()
    {
        var inner = new TokenProbeImpl();
        var proxy = Create(inner, totalMs: 50);

        // Several calls finish well within the timeout, so the same source is reused and re-armed.
        for (var i = 0; i < 5; i++)
            (await proxy.GetAsync("a", CancellationToken.None).ConfigureAwait(true)).Should().Be("ok");

        inner.HangNext = true;
        var timedOut = async () => await proxy.GetAsync("b", CancellationToken.None).ConfigureAwait(true);
        await timedOut.Should().ThrowAsync<OperationCanceledException>().ConfigureAwait(true);
    }

    [Fact]
    public async Task AReusedSource_IsNotCancelledByTheTimerOfAnEarlierCall()
    {
        var inner = new TokenProbeImpl();
        var proxy = Create(inner, totalMs: 100);

        (await proxy.GetAsync("a", CancellationToken.None).ConfigureAwait(true)).Should().Be("ok");
        // The first call armed a 100 ms timer. It must have been cancelled by the reset, so a long
        // call that starts later is not cancelled when that timer would have fired.
        inner.HangNext = false;
        await Task.Delay(150).ConfigureAwait(true);

        (await proxy.GetAsync("b", CancellationToken.None).ConfigureAwait(true)).Should().Be("ok");
        inner.CancelledOnEntry.Should().BeFalse();
    }

    // The runtime behaviour the pool relies on, checked on every target framework.
    [Fact]
    public async Task TryReset_ReturnsFalseOnceTheTimerFired_AndTrueBefore()
    {
        using var armed = new CancellationTokenSource();
        armed.CancelAfter(60_000);
        armed.TryReset().Should().BeTrue("a source whose timer has not fired can be reused");
        armed.IsCancellationRequested.Should().BeFalse();

        using var fired = new CancellationTokenSource();
        fired.CancelAfter(20);
        await Task.Delay(Timeout.Infinite, fired.Token).ContinueWith(_ => { }, TaskScheduler.Default).ConfigureAwait(true);
        fired.IsCancellationRequested.Should().BeTrue();
        fired.TryReset().Should().BeFalse("a source whose timer has fired must not be reused");
    }

    [Fact]
    public async Task TryReset_CancelsTheTimerOfTheEarlierArming()
    {
        using var source = new CancellationTokenSource();
        source.CancelAfter(50);
        source.TryReset().Should().BeTrue();

        await Task.Delay(150).ConfigureAwait(true);

        source.IsCancellationRequested.Should().BeFalse("the reset cancelled the 50 ms timer");
    }
}
