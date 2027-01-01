using System;
using System.Threading;
using System.Threading.Tasks;
using ZeroAlloc.TestHelpers;

namespace ZeroAlloc.Resilience.Tests;

// Real I/O completes after the proxy has returned, so the proxy's async state machine is boxed
// on the heap for every call. HappyPathAllocationTests covers an inner call that completes
// synchronously, where nothing is boxed; these gates cover the other case, with an inner call
// that is still pending when the proxy returns. The figures are what the proxy itself costs per
// call, on top of the inner call's own task, which the fake builds up front.
//
// Every async method of a proxy boxes its state machine on the heap when the inner call is not
// finished yet: that box is the cost of the call. Two shapes are measured. Pending gates leave
// every call pending until the measurement ends. Completed-after-call gates finish each call
// right after it returned, as real I/O does; the box is still allocated, and what differs from
// the pending shape is that a [Timeout] call has given its source back by then.

// An inner service whose every call returns a task that stays pending until Complete. Each call
// takes its own source, so no task collects more than one continuation: a shared task would grow
// a continuation list and count that growth as the proxy's. The sources are built up front, so
// the inner call allocates nothing.
public sealed class PendingImpl
    : IAllocRetryService, IAllocCircuitService, IAllocCircuitFallbackService, IAllocRateLimitService,
      IAllocNoTimeoutPoliciesService, IAllocTimeoutService, IAllocAllPoliciesService
{
    private readonly TaskCompletionSource<string>[] _sources;
    private int _next;

    // runContinuationsInline: the proxy resumes on the thread that completes the call, which
    // lets a gate finish a call right after making it and measure the steady state.
    public PendingImpl(int capacity, bool runContinuationsInline = false)
    {
        var options = runContinuationsInline ? TaskCreationOptions.None : TaskCreationOptions.RunContinuationsAsynchronously;
        _sources = new TaskCompletionSource<string>[capacity];
        for (var i = 0; i < capacity; i++)
            _sources[i] = new TaskCompletionSource<string>(options);
    }

    public int Calls => _next;

    public ValueTask<string> GetAsync(string id, CancellationToken ct) => new(_sources[_next++].Task);

    public ValueTask<string> GetFallback(string id, CancellationToken ct) => ValueTask.FromResult("fallback");

    public void CompleteLast() => _sources[_next - 1].SetResult("ok");

    public void CompleteAll()
    {
        for (var i = 0; i < _next; i++)
            _sources[i].SetResult("ok");
    }
}

public class PendingAllocationTests
{
    private const int Iterations = 1_000;

    // AllocationGate makes 2,000 warmup calls and then three windows of Iterations calls. The
    // margin covers the gate's own settling calls.
    private const int Capacity = 20_000;

    // The state-machine box of a ValueTask<string> method, measured on .NET 10 x64. It holds the
    // method's locals, so it grows with the policies the method runs: a plain circuit breaker
    // or rate limiter, the retry loop's __lastEx and attempt counter, the timeout source and its
    // token, and all of them together.
    private const long BoxCircuitBreakerOrRateLimit = 144;
    private const long BoxRetry = 176;
    private const long BoxTimeout = 152;
    private const long BoxAllPolicies = 192;

    // The source a pending call holds until it finishes: a CancellationTokenSource and the timer
    // CancelAfter arms. Every pending call holds the proxy's one spare source, so the next call
    // makes another.
    private const long PendingTimeoutSource = 144;

    // The bytes per call, with the generated proxy called until the task it returns is stored
    // and left pending, and the tasks completed and awaited afterwards.
    private static async Task<long> BytesPerPendingCall(Func<PendingImpl, Func<ValueTask<string>>> proxy)
    {
        var inner = new PendingImpl(Capacity);
        var call = proxy(inner);
        var results = new ValueTask<string>[Capacity];
        var next = 0;

        var bytes = AllocationGate.MeasureBytesPerCall(Iterations, () => results[next++] = call());

        next.Should().BeLessThan(Capacity);
        inner.Calls.Should().Be(next);
        results[0].IsCompleted.Should().BeFalse("the measured calls must be pending");
        inner.CompleteAll();
        for (var i = 0; i < next; i++)
            (await results[i].ConfigureAwait(true)).Should().Be("ok");
        return bytes;
    }

    // The bytes per call when each call finishes right after it returned. Runs on a pool thread:
    // a test framework's synchronization context would queue the proxy's continuation instead of
    // running it inside CompleteLast.
    private static Task<long> BytesPerCompletedCall(Func<PendingImpl, Func<ValueTask<string>>> proxy) =>
        Task.Run(() =>
        {
            var inner = new PendingImpl(Capacity, runContinuationsInline: true);
            var call = proxy(inner);

            var bytes = AllocationGate.MeasureBytesPerCall(Iterations, () =>
            {
                var pending = call();
                if (pending.IsCompleted) throw new InvalidOperationException("The inner call must still be pending.");
                inner.CompleteLast();
                if (!string.Equals(pending.GetAwaiter().GetResult(), "ok", StringComparison.Ordinal))
                    throw new InvalidOperationException("Expected 'ok'.");
            });

            inner.Calls.Should().BeLessThan(Capacity);
            return bytes;
        });

    private static Func<PendingImpl, Func<ValueTask<string>>> Retry => i =>
    {
        var p = new IAllocRetryServiceResilienceProxy(i, new AllocRetryServiceResiliencePolicies());
        return () => p.GetAsync("x", CancellationToken.None);
    };

    private static Func<PendingImpl, Func<ValueTask<string>>> CircuitBreaker => i =>
    {
        var p = new IAllocCircuitServiceResilienceProxy(i, new AllocCircuitServiceResiliencePolicies());
        return () => p.GetAsync("x", CancellationToken.None);
    };

    private static Func<PendingImpl, Func<ValueTask<string>>> CircuitBreakerWithFallback => i =>
    {
        var p = new IAllocCircuitFallbackServiceResilienceProxy(i, new AllocCircuitFallbackServiceResiliencePolicies());
        return () => p.GetAsync("x", CancellationToken.None);
    };

    private static Func<PendingImpl, Func<ValueTask<string>>> RateLimit => i =>
    {
        var p = new IAllocRateLimitServiceResilienceProxy(i, new AllocRateLimitServiceResiliencePolicies());
        return () => p.GetAsync("x", CancellationToken.None);
    };

    private static Func<PendingImpl, Func<ValueTask<string>>> NoTimeoutPolicies => i =>
    {
        var p = new IAllocNoTimeoutPoliciesServiceResilienceProxy(i, new AllocNoTimeoutPoliciesServiceResiliencePolicies());
        return () => p.GetAsync("x", CancellationToken.None);
    };

    private static Func<PendingImpl, Func<ValueTask<string>>> Timeout => i =>
    {
        var p = new IAllocTimeoutServiceResilienceProxy(i, new AllocTimeoutServiceResiliencePolicies());
        return () => p.GetAsync("x", CancellationToken.None);
    };

    private static Func<PendingImpl, Func<ValueTask<string>>> AllPolicies => i =>
    {
        var p = new IAllocAllPoliciesServiceResilienceProxy(i, new AllocAllPoliciesServiceResiliencePolicies());
        return () => p.GetAsync("x", CancellationToken.None);
    };

    [OptimizedBuildFact]
    public async Task Retry_PendingInner() =>
        (await BytesPerPendingCall(Retry).ConfigureAwait(true)).Should().Be(BoxRetry, "[Retry] pending inner");

    [OptimizedBuildFact]
    public async Task CircuitBreaker_PendingInner() =>
        (await BytesPerPendingCall(CircuitBreaker).ConfigureAwait(true)).Should().Be(BoxCircuitBreakerOrRateLimit, "[CircuitBreaker] pending inner");

    [OptimizedBuildFact]
    public async Task CircuitBreakerWithFallback_PendingInner() =>
        (await BytesPerPendingCall(CircuitBreakerWithFallback).ConfigureAwait(true)).Should().Be(BoxCircuitBreakerOrRateLimit, "[CircuitBreaker] with fallback, pending inner");

    [OptimizedBuildFact]
    public async Task RateLimit_PendingInner() =>
        (await BytesPerPendingCall(RateLimit).ConfigureAwait(true)).Should().Be(BoxCircuitBreakerOrRateLimit, "[RateLimit] pending inner");

    [OptimizedBuildFact]
    public async Task RetryRateLimitAndCircuitBreaker_PendingInner() =>
        (await BytesPerPendingCall(NoTimeoutPolicies).ConfigureAwait(true)).Should().Be(BoxRetry, "[Retry] [RateLimit] [CircuitBreaker] pending inner");

    // Every pending call holds the proxy's one spare source until it finishes, so the next call
    // makes another: a new source per call, plus the box. A call that has finished gave its
    // source back, which is why the completed-after-call gates below carry the box alone.
    [OptimizedBuildFact]
    public async Task Timeout_PendingInner() =>
        (await BytesPerPendingCall(Timeout).ConfigureAwait(true)).Should().Be(BoxTimeout + PendingTimeoutSource, "[Timeout] pending inner");

    [OptimizedBuildFact]
    public async Task AllPolicies_PendingInner() =>
        (await BytesPerPendingCall(AllPolicies).ConfigureAwait(true)).Should().Be(BoxAllPolicies + PendingTimeoutSource, "[Retry] [Timeout] [RateLimit] [CircuitBreaker] pending inner");

    [OptimizedBuildFact]
    public async Task Retry_CompletedAfterCall() =>
        (await BytesPerCompletedCall(Retry).ConfigureAwait(true)).Should().Be(BoxRetry, "[Retry] completed after the call");

    [OptimizedBuildFact]
    public async Task CircuitBreaker_CompletedAfterCall() =>
        (await BytesPerCompletedCall(CircuitBreaker).ConfigureAwait(true)).Should().Be(BoxCircuitBreakerOrRateLimit, "[CircuitBreaker] completed after the call");

    [OptimizedBuildFact]
    public async Task CircuitBreakerWithFallback_CompletedAfterCall() =>
        (await BytesPerCompletedCall(CircuitBreakerWithFallback).ConfigureAwait(true)).Should().Be(BoxCircuitBreakerOrRateLimit, "[CircuitBreaker] with fallback, completed after the call");

    [OptimizedBuildFact]
    public async Task RateLimit_CompletedAfterCall() =>
        (await BytesPerCompletedCall(RateLimit).ConfigureAwait(true)).Should().Be(BoxCircuitBreakerOrRateLimit, "[RateLimit] completed after the call");

    [OptimizedBuildFact]
    public async Task RetryRateLimitAndCircuitBreaker_CompletedAfterCall() =>
        (await BytesPerCompletedCall(NoTimeoutPolicies).ConfigureAwait(true)).Should().Be(BoxRetry, "[Retry] [RateLimit] [CircuitBreaker] completed after the call");

    [OptimizedBuildFact]
    public async Task Timeout_CompletedAfterCall() =>
        (await BytesPerCompletedCall(Timeout).ConfigureAwait(true)).Should().Be(BoxTimeout, "[Timeout] completed after the call");

    [OptimizedBuildFact]
    public async Task AllPolicies_CompletedAfterCall() =>
        (await BytesPerCompletedCall(AllPolicies).ConfigureAwait(true)).Should().Be(BoxAllPolicies, "[Retry] [Timeout] [RateLimit] [CircuitBreaker] completed after the call");
}
