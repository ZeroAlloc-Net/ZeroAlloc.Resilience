using System;
using System.Threading;

namespace ZeroAlloc.Resilience;

/// <summary>
/// Thread-safe circuit breaker backed by <see cref="CircuitBreakerFsm"/> (ZeroAlloc.StateMachine, concurrent mode).
/// All state transitions use <see cref="Interlocked.CompareExchange"/> on a single <c>long</c> field.
/// </summary>
public sealed class CircuitBreakerPolicy : IDisposable
{
    private readonly CircuitBreakerFsm _fsm = new();
    private readonly int _maxFailures;
    private readonly int _resetMs;
    private readonly int _halfOpenProbes;
    private readonly TimeProvider _timeProvider;
    private long _failureCount;
    private long _probeSuccessCount;
    private ITimer? _resetTimer;

    /// <param name="maxFailures">Consecutive failures that trip Closed → Open.</param>
    /// <param name="resetMs">Milliseconds before Open → HalfOpen probe.</param>
    /// <param name="halfOpenProbes">Successes required to close from HalfOpen.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxFailures"/> or <paramref name="halfOpenProbes"/> is less than 1, or
    /// <paramref name="resetMs"/> is negative.
    /// </exception>
    public CircuitBreakerPolicy(int maxFailures, int resetMs, int halfOpenProbes)
        : this(maxFailures, resetMs, halfOpenProbes, TimeProvider.System)
    {
    }

    /// <param name="maxFailures">Consecutive failures that trip Closed → Open.</param>
    /// <param name="resetMs">Milliseconds before Open → HalfOpen probe.</param>
    /// <param name="halfOpenProbes">Successes required to close from HalfOpen.</param>
    /// <param name="timeProvider">
    /// Creates the timer that moves the circuit from Open to HalfOpen after <paramref name="resetMs"/>.
    /// Pass a controlled provider to make that transition deterministic; the default uses the system
    /// clock.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxFailures"/> or <paramref name="halfOpenProbes"/> is less than 1, or
    /// <paramref name="resetMs"/> is negative.
    /// </exception>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is <c>null</c>.</exception>
    public CircuitBreakerPolicy(int maxFailures, int resetMs, int halfOpenProbes, TimeProvider timeProvider)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxFailures, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(resetMs);
        ArgumentOutOfRangeException.ThrowIfLessThan(halfOpenProbes, 1);
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _maxFailures = maxFailures;
        _resetMs = resetMs;
        _halfOpenProbes = halfOpenProbes;
    }

    /// <summary>Current FSM state.</summary>
    public CircuitBreakerState State => _fsm.Current;

    /// <summary>Returns <c>false</c> when the circuit is Open (fast-reject path, no allocation).</summary>
    public bool CanExecute() => _fsm.Current != CircuitBreakerState.Open;

    /// <summary>Call after a successful inner invocation.</summary>
    public void OnSuccess()
    {
        if (_fsm.Current == CircuitBreakerState.HalfOpen)
        {
            var count = Interlocked.Increment(ref _probeSuccessCount);
            if (count >= _halfOpenProbes)
            {
                ResetFailureCount();
                Interlocked.Exchange(ref _probeSuccessCount, 0);
                CancelProbe();
                _fsm.TryFire(CircuitBreakerTrigger.Success);
            }
        }
        else
        {
            ResetFailureCount();
        }
    }

    // A success in Closed state is the common call. The count is usually 0 already, and a plain
    // read leaves the cache line shared between threads where an Interlocked write would take it
    // exclusive on every call.
    private void ResetFailureCount()
    {
        if (Volatile.Read(ref _failureCount) != 0)
            Interlocked.Exchange(ref _failureCount, 0);
    }

    /// <summary>Call after an inner invocation that threw.</summary>
    /// <param name="_">The exception the inner invocation threw. It is not inspected.</param>
    public void OnFailure(Exception _) => OnFailure();

    /// <summary>
    /// Call after an inner invocation that failed without throwing, such as a failed Result that
    /// the retry policy's RetryWhen calls transient.
    /// </summary>
    public void OnFailure()
    {
        var state = _fsm.Current;

        if (state == CircuitBreakerState.HalfOpen)
        {
            if (_fsm.TryFire(CircuitBreakerTrigger.FailInHalfOpen))
                ScheduleProbe();
            return;
        }

        if (state == CircuitBreakerState.Closed)
        {
            var failures = Interlocked.Increment(ref _failureCount);
            if (failures >= _maxFailures && _fsm.TryFire(CircuitBreakerTrigger.Trip))
                ScheduleProbe();
        }
    }

    private void ScheduleProbe()
    {
        // Create the new timer first, then atomically swap and dispose the old one.
        var newTimer = _timeProvider.CreateTimer(static s =>
        {
            var self = (CircuitBreakerPolicy)s!;
            Interlocked.Exchange(ref self._probeSuccessCount, 0);
            self._fsm.TryFire(CircuitBreakerTrigger.Probe);
        }, this, TimeSpan.FromMilliseconds(_resetMs), Timeout.InfiniteTimeSpan);

        Interlocked.Exchange(ref _resetTimer, newTimer)?.Dispose();
    }

    private void CancelProbe()
    {
        Interlocked.Exchange(ref _resetTimer, null)?.Dispose();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Interlocked.Exchange(ref _resetTimer, null)?.Dispose();
    }
}
