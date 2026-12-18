using System;
using System.Threading;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using ZeroAlloc.Resilience;

namespace ZeroAlloc.Resilience.Benchmarks;

// What the generated proxy costs over the loop and the state a person would write by hand for
// the same behaviour. ResilienceBenchmarks compares a proxy with a direct call, which has no
// retry and no breaker at all, so it cannot say how much of a proxy's time is the library and
// how much is the work any retry loop or circuit breaker does. Each category here pairs a
// hand-written version, the Baseline, with the proxy that does the same.
[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[HideColumns("Error", "StdDev", "Median", "RatioSD")]
public class HandWrittenBaselineBenchmarks
{
    private const string RetryHappy = "Retry, happy path";
    private const string RetryFailures = "Retry, 2 failures then success";
    private const string BreakerClosed = "CircuitBreaker, closed";

    private AlwaysSucceedsImpl _inner = null!;
    private IRetryService _retryProxy = null!;
    private IRetryService _retryFailuresProxy = null!;
    private ICircuitService _breakerProxy = null!;
    private RetryZeroBackoffWith2FailuresImpl _failTwice = null!;

    // The hand-written breaker: consecutive failures, a trip at MaxFailures. No half-open, no
    // timer: the closed state is what is compared.
    private int _failures;
    private const int MaxFailures = 5;

    [GlobalSetup]
    public void Setup()
    {
        _inner = new AlwaysSucceedsImpl();
        _failTwice = new RetryZeroBackoffWith2FailuresImpl();

        _retryProxy = new IRetryServiceResilienceProxy(
            _inner, new RetryServiceResiliencePolicies { Retry = new RetryPolicy(3, 1, false, 0) });
        _retryFailuresProxy = new IRetryServiceResilienceProxy(
            new RetryZeroBackoffWith2FailuresInnerAdapter(), new RetryServiceResiliencePolicies { Retry = new RetryPolicy(3, 0, false, 0) });
        _breakerProxy = new ICircuitServiceResilienceProxy(
            _inner, new CircuitServiceResiliencePolicies { CircuitBreaker = new CircuitBreakerPolicy(MaxFailures, 1_000, 1) });
    }

    // ── Retry, happy path ──────────────────────────────────────────────────────

    [BenchmarkCategory(RetryHappy)]
    [Benchmark(Baseline = true, Description = "Hand-written retry loop — first attempt succeeds")]
    public async ValueTask<string> HandWrittenRetry_HappyPath()
    {
        Exception? last = null;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                return await _inner.GetAsync("x", CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                last = ex;
                if (attempt == 2) break;
                await Task.Delay(1).ConfigureAwait(false);
            }
        }
        throw new InvalidOperationException("All attempts failed.", last);
    }

    [BenchmarkCategory(RetryHappy)]
    [Benchmark(Description = "Retry proxy — first attempt succeeds")]
    public ValueTask<string> Retry_HappyPath() => _retryProxy.GetAsync("x", CancellationToken.None);

    // ── Retry, 2 failures then success, no backoff ─────────────────────────────

    [BenchmarkCategory(RetryFailures)]
    [Benchmark(Baseline = true, Description = "Hand-written retry loop — 2 failures then success")]
    public async ValueTask<string> HandWrittenRetry_TwoFailures()
    {
        Exception? last = null;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                return await _failTwice.GetAsync("x", CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }
        throw new InvalidOperationException("All attempts failed.", last);
    }

    [BenchmarkCategory(RetryFailures)]
    [Benchmark(Description = "Retry proxy — 2 failures then success")]
    public ValueTask<string> Retry_TwoFailures() => _retryFailuresProxy.GetAsync("x", CancellationToken.None);

    // ── Circuit breaker, closed ────────────────────────────────────────────────

    [BenchmarkCategory(BreakerClosed)]
    [Benchmark(Baseline = true, Description = "Hand-written breaker — Closed state")]
    public async ValueTask<string> HandWrittenBreaker_Closed()
    {
        if (Volatile.Read(ref _failures) >= MaxFailures)
            throw new InvalidOperationException("Circuit is open.");
        try
        {
            var result = await _inner.GetAsync("x", CancellationToken.None).ConfigureAwait(false);
            Interlocked.Exchange(ref _failures, 0);
            return result;
        }
        catch
        {
            Interlocked.Increment(ref _failures);
            throw;
        }
    }

    [BenchmarkCategory(BreakerClosed)]
    [Benchmark(Description = "CircuitBreaker proxy — Closed state")]
    public ValueTask<string> CircuitBreaker_Closed() => _breakerProxy.GetAsync("x", CancellationToken.None);

    // Fails twice, then succeeds, through the RetryService interface the proxy wraps.
    private sealed class RetryZeroBackoffWith2FailuresInnerAdapter : IRetryService
    {
        private int _calls;

        public ValueTask<string> GetAsync(string id, CancellationToken ct) =>
            Interlocked.Increment(ref _calls) % 3 != 0
                ? throw new InvalidOperationException("simulated failure")
                : ValueTask.FromResult("ok");
    }
}

// The same proxies called from eight threads at once. A shared Interlocked write, or a shared
// counter every call touches, costs little on one thread and a cache-line transfer per call on
// eight, so a single-thread run cannot show it. Time is per call over all threads; the
// allocation column counts the Parallel.For overhead too, so read it as a smoke figure only and
// take the allocation budgets from HappyPathAllocationTests.
[MemoryDiagnoser]
[HideColumns("Error", "StdDev", "Median", "RatioSD")]
public class MultiThreadBenchmarks
{
    private const int Threads = 8;
    private const int CallsPerThread = 20_000;

    private AlwaysSucceedsImpl _inner = null!;
    private ICircuitService _breakerProxy = null!;
    private IRateLimitService _rateLimitProxy = null!;

    [GlobalSetup]
    public void Setup()
    {
        _inner = new AlwaysSucceedsImpl();
        _breakerProxy = new ICircuitServiceResilienceProxy(
            _inner, new CircuitServiceResiliencePolicies { CircuitBreaker = new CircuitBreakerPolicy(5, 1_000, 1) });
        _rateLimitProxy = new IRateLimitServiceResilienceProxy(
            _inner, new RateLimitServiceResiliencePolicies { RateLimiter = new RateLimiter(int.MaxValue, int.MaxValue, RateLimitScope.Shared) });
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Threads * CallsPerThread, Description = "Direct call — 8 threads")]
    public void Direct_8Threads() =>
        Parallel.For(0, Threads, Parallel8, _ => { for (var i = 0; i < CallsPerThread; i++) _inner.GetAsync("x", CancellationToken.None).GetAwaiter().GetResult(); });

    [Benchmark(OperationsPerInvoke = Threads * CallsPerThread, Description = "CircuitBreaker proxy — Closed state, 8 threads")]
    public void CircuitBreaker_Closed_8Threads() =>
        Parallel.For(0, Threads, Parallel8, _ => { for (var i = 0; i < CallsPerThread; i++) _breakerProxy.GetAsync("x", CancellationToken.None).GetAwaiter().GetResult(); });

    [Benchmark(OperationsPerInvoke = Threads * CallsPerThread, Description = "RateLimit proxy — token available, 8 threads")]
    public void RateLimit_TokenAvailable_8Threads() =>
        Parallel.For(0, Threads, Parallel8, _ => { for (var i = 0; i < CallsPerThread; i++) _rateLimitProxy.GetAsync("x", CancellationToken.None).GetAwaiter().GetResult(); });

    private static readonly ParallelOptions Parallel8 = new() { MaxDegreeOfParallelism = Threads };
}
