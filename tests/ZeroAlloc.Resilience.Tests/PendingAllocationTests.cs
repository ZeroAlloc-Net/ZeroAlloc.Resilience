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
// Two shapes. Pending gates leave every call pending until the measurement ends, so each call
// rents a fresh state-machine box and nothing is ever handed back: the cost of a call that
// nobody has consumed yet. Steady-state gates finish each call right after it returned, as real
// I/O does, so the generated ValueTask methods reuse one pooled box (PoolingAsyncValueTaskMethodBuilder)
// and the cost per call is what the proxy allocates once it is warm.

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

    // Pooled state-machine box of a ValueTask<string> method that is still pending, measured on
    // .NET 10 x64. It is 8 B more than the unpooled box (144 B) it replaces, the price of the
    // fields that let it be rented again.
    private const long PooledBox = 152;

    // The same box with the retry loop's locals: __lastEx, the attempt counter and the token.
    private const long PooledRetryBox = 184;

    // The box of the method with every policy: the retry loop's locals plus the timeout source.
    private const long PooledAllPoliciesBox = 192;

    // The source a pending call holds until it finishes: a CancellationTokenSource and the timer
    // CancelAfter arms.
    private const long PendingTimeoutSource = 152;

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
        (await BytesPerPendingCall(Retry).ConfigureAwait(true)).Should().Be(PooledRetryBox, "[Retry] pending inner");

    [OptimizedBuildFact]
    public async Task CircuitBreaker_PendingInner() =>
        (await BytesPerPendingCall(CircuitBreaker).ConfigureAwait(true)).Should().Be(PooledBox, "[CircuitBreaker] pending inner");

    [OptimizedBuildFact]
    public async Task CircuitBreakerWithFallback_PendingInner() =>
        (await BytesPerPendingCall(CircuitBreakerWithFallback).ConfigureAwait(true)).Should().Be(PooledBox, "[CircuitBreaker] with fallback, pending inner");

    [OptimizedBuildFact]
    public async Task RateLimit_PendingInner() =>
        (await BytesPerPendingCall(RateLimit).ConfigureAwait(true)).Should().Be(PooledBox, "[RateLimit] pending inner");

    [OptimizedBuildFact]
    public async Task RetryRateLimitAndCircuitBreaker_PendingInner() =>
        (await BytesPerPendingCall(NoTimeoutPolicies).ConfigureAwait(true)).Should().Be(PooledRetryBox, "[Retry] [RateLimit] [CircuitBreaker] pending inner");

    // Every pending call holds the proxy's one spare source until it finishes, so the next call
    // makes another: a new source per call, plus the box.
    [OptimizedBuildFact]
    public async Task Timeout_PendingInner() =>
        (await BytesPerPendingCall(Timeout).ConfigureAwait(true)).Should().Be(PooledBox + PendingTimeoutSource, "[Timeout] pending inner");

    [OptimizedBuildFact]
    public async Task AllPolicies_PendingInner() =>
        (await BytesPerPendingCall(AllPolicies).ConfigureAwait(true)).Should().Be(PooledAllPoliciesBox + PendingTimeoutSource, "[Retry] [Timeout] [RateLimit] [CircuitBreaker] pending inner");

    [OptimizedBuildFact]
    public async Task Retry_CompletedAfterCall_AllocatesNothing() =>
        (await BytesPerCompletedCall(Retry).ConfigureAwait(true)).Should().Be(0, "[Retry] steady state");

    [OptimizedBuildFact]
    public async Task CircuitBreaker_CompletedAfterCall_AllocatesNothing() =>
        (await BytesPerCompletedCall(CircuitBreaker).ConfigureAwait(true)).Should().Be(0, "[CircuitBreaker] steady state");

    [OptimizedBuildFact]
    public async Task CircuitBreakerWithFallback_CompletedAfterCall_AllocatesNothing() =>
        (await BytesPerCompletedCall(CircuitBreakerWithFallback).ConfigureAwait(true)).Should().Be(0, "[CircuitBreaker] with fallback, steady state");

    [OptimizedBuildFact]
    public async Task RateLimit_CompletedAfterCall_AllocatesNothing() =>
        (await BytesPerCompletedCall(RateLimit).ConfigureAwait(true)).Should().Be(0, "[RateLimit] steady state");

    [OptimizedBuildFact]
    public async Task RetryRateLimitAndCircuitBreaker_CompletedAfterCall_AllocatesNothing() =>
        (await BytesPerCompletedCall(NoTimeoutPolicies).ConfigureAwait(true)).Should().Be(0, "[Retry] [RateLimit] [CircuitBreaker] steady state");

    [OptimizedBuildFact]
    public async Task Timeout_CompletedAfterCall_AllocatesNothing() =>
        (await BytesPerCompletedCall(Timeout).ConfigureAwait(true)).Should().Be(0, "[Timeout] steady state");

    [OptimizedBuildFact]
    public async Task AllPolicies_CompletedAfterCall_AllocatesNothing() =>
        (await BytesPerCompletedCall(AllPolicies).ConfigureAwait(true)).Should().Be(0, "[Retry] [Timeout] [RateLimit] [CircuitBreaker] steady state");
}
