using System;
using System.Threading;
using System.Threading.Tasks;
using ZeroAlloc.TestHelpers;

namespace ZeroAlloc.Resilience.Tests;

// The failure paths docs/performance.md quotes. Each call here ends in an exception, so the
// figure is mostly the exception the proxy throws, and the exception a failing inner call throws.
// Those are inherent to reporting a failure by throwing: the gates pin them so that a change to
// either the proxy or the stack depth it throws from shows up.

// CB open with every policy: retry, timeout and rate limit never run, because an open circuit is
// checked first and rejects the call (docs/core-concepts/execution-order.md).
[Retry(MaxAttempts = 3, BackoffMs = 1)]
[Timeout(Ms = 5_000)]
[RateLimit(MaxPerSecond = int.MaxValue, BurstSize = int.MaxValue)]
[CircuitBreaker(MaxFailures = 5, ResetMs = 60_000, HalfOpenProbes = 1)]
public interface IAllocAllPoliciesCbOpenService
{
    ValueTask<string> GetAsync(string id, CancellationToken ct);
}

// Retry that waits no time between attempts, so a whole failing call completes on the calling
// thread and its allocation can be counted there.
[Retry(MaxAttempts = 3, BackoffMs = 0)]
public interface IAllocRetryNoBackoffService
{
    ValueTask<string> GetAsync(string id, CancellationToken ct);
}

public sealed class AllocAlwaysFailsImpl : IAllocCircuitService, IAllocAllPoliciesCbOpenService
{
    public ValueTask<string> GetAsync(string id, CancellationToken ct) =>
        throw new InvalidOperationException("always fails");
}

// Fails twice and then succeeds, per call: the third attempt of every call returns.
public sealed class AllocFailsTwiceImpl : IAllocRetryNoBackoffService
{
    private int _calls;

    public ValueTask<string> GetAsync(string id, CancellationToken ct) =>
        ++_calls % 3 != 0 ? throw new InvalidOperationException("simulated failure") : ValueTask.FromResult("ok");
}

public class FailurePathAllocationTests
{
    private const int Iterations = 1_000;

    // The exception a rejected call throws: the ResilienceException, its message and the stack
    // trace the runtime records while it unwinds the proxy and the caller's synchronous wait,
    // measured on .NET 10 x64. docs/performance.md lists it as the cost of load shedding. The
    // benchmark table there awaits the call instead and reads 912 B.
    private const long RejectedCallBytes = 1160;

    // Two InvalidOperationExceptions from the inner call, caught by the retry loop, and the
    // third attempt's result.
    private const long RetryTwoFailuresBytes = 592;

    [OptimizedBuildFact]
    public void CircuitBreakerOpen_FastReject_AllocatesTheRejectionException()
    {
        var breaker = new CircuitBreakerPolicy(maxFailures: 1, resetMs: 60_000, halfOpenProbes: 1);
        var proxy = new IAllocCircuitServiceResilienceProxy(new AllocAlwaysFailsImpl(), new AllocCircuitServiceResiliencePolicies { CircuitBreaker = breaker });
        Trip(proxy, breaker);

        BytesPerRejectedCall(proxy).Should().Be(RejectedCallBytes);
    }

    [OptimizedBuildFact]
    public void RateLimitExhausted_FastReject_AllocatesTheRejectionException()
    {
        var limiter = new RateLimiter(maxPerSecond: 1, burstSize: 0, RateLimitScope.Shared);
        var proxy = new IAllocRateLimitServiceResilienceProxy(Inner, new AllocRateLimitServiceResiliencePolicies { RateLimiter = limiter });

        BytesPerRejectedCall(proxy).Should().Be(RejectedCallBytes);
    }

    [OptimizedBuildFact]
    public void AllPoliciesCircuitBreakerOpen_FastReject_AllocatesTheRejectionException()
    {
        var breaker = new CircuitBreakerPolicy(maxFailures: 1, resetMs: 60_000, halfOpenProbes: 1);
        var proxy = new IAllocAllPoliciesCbOpenServiceResilienceProxy(
            new AllocAlwaysFailsImpl(), new AllocAllPoliciesCbOpenServiceResiliencePolicies { CircuitBreaker = breaker });
        TripAll(proxy, breaker);

        BytesPerRejectedCall(proxy).Should().Be(RejectedCallBytes);
    }

    [OptimizedBuildFact]
    public void Retry_TwoFailuresThenSuccess_AllocatesTheInnerExceptions()
    {
        var proxy = new IAllocRetryNoBackoffServiceResilienceProxy(new AllocFailsTwiceImpl(), new AllocRetryNoBackoffServiceResiliencePolicies());
        Func<ValueTask<string>> call = () => proxy.GetAsync("x", CancellationToken.None);

        call().GetAwaiter().GetResult(); // warm the first call, whose attempts the counter starts on
        AllocationGate.MeasureBytesPerCallValueTask(Iterations, call).Should().Be(RetryTwoFailuresBytes);
    }

    private static readonly AllocSucceedsImpl Inner = new();

    // The failure that opens the circuit surfaces as the inner's own exception.
    private static void Trip(IAllocCircuitService proxy, CircuitBreakerPolicy breaker)
    {
        try { proxy.GetAsync("x", CancellationToken.None).GetAwaiter().GetResult(); }
        catch (InvalidOperationException) { /* the failure that opens the circuit */ }
        breaker.State.Should().Be(CircuitBreakerState.Open);
    }

    private static void TripAll(IAllocAllPoliciesCbOpenService proxy, CircuitBreakerPolicy breaker)
    {
        // The retry loop sees the first attempt fail, and the breaker opens on it; the loop's
        // next attempt is rejected, which reaches the caller as a ResilienceException.
        // The retry loop waits between attempts, so the call is pending: AsTask, because a
        // ValueTask may only be blocked on once it has completed.
        try { proxy.GetAsync("x", CancellationToken.None).AsTask().GetAwaiter().GetResult(); }
        catch (ResilienceException) { /* the circuit opened during the call */ }
        breaker.State.Should().Be(CircuitBreakerState.Open);
    }

    // One rejected call: the proxy throws, the caller catches. A synchronous wait on the returned
    // ValueTask observes the exception on the calling thread, where the gate counts.
    private static long BytesPerRejectedCall(IAllocCircuitService proxy) =>
        BytesPerRejectedCall(() => proxy.GetAsync("x", CancellationToken.None));

    private static long BytesPerRejectedCall(IAllocRateLimitService proxy) =>
        BytesPerRejectedCall(() => proxy.GetAsync("x", CancellationToken.None));

    private static long BytesPerRejectedCall(IAllocAllPoliciesCbOpenService proxy) =>
        BytesPerRejectedCall(() => proxy.GetAsync("x", CancellationToken.None));

    // Both delegates exist before the measurement, so only the rejected call is counted.
    private static long BytesPerRejectedCall(Func<ValueTask<string>> call)
    {
        Action reject = () => Reject(call);
        return AllocationGate.MeasureBytesPerCall(Iterations, reject);
    }

    private static void Reject(Func<ValueTask<string>> call)
    {
        try { call().GetAwaiter().GetResult(); }
        catch (ResilienceException) { /* the rejection under test */ }
    }
}
