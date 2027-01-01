using System;
using System.Threading;

namespace ZeroAlloc.Resilience;

/// <summary>
/// Lock-free token-bucket rate limiter.
/// Uses <see cref="Interlocked.CompareExchange"/> — zero allocation on <see cref="TryAcquire"/>.
/// </summary>
public sealed class RateLimiter
{
    private long _tokens;
    private long _lastRefillTimestamp;
    private readonly int _maxPerSecond;
    private readonly long _burstSize;
    private readonly TimeProvider _timeProvider;
    private readonly long _timestampFrequency;
    private readonly long _minRefillTicks;

    /// <summary>The configured scope for this limiter.</summary>
    public RateLimitScope Scope { get; }

    /// <param name="maxPerSecond">Tokens added per second.</param>
    /// <param name="burstSize">Initial and maximum token count.</param>
    /// <param name="scope">Whether this limiter is shared or per-instance.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxPerSecond"/> or <paramref name="burstSize"/> is negative.
    /// </exception>
    public RateLimiter(int maxPerSecond, int burstSize, RateLimitScope scope)
        : this(maxPerSecond, burstSize, scope, TimeProvider.System)
    {
    }

    /// <param name="maxPerSecond">Tokens added per second.</param>
    /// <param name="burstSize">Initial and maximum token count.</param>
    /// <param name="scope">Whether this limiter is shared or per-instance.</param>
    /// <param name="timeProvider">
    /// Clock used to measure refill intervals. Pass a controlled provider to make refill
    /// behaviour deterministic; the default reads the system clock.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxPerSecond"/> or <paramref name="burstSize"/> is negative.
    /// </exception>
    /// <remarks>
    /// Refill is measured with <see cref="TimeProvider.GetTimestamp"/> rather than a wall clock,
    /// so it is monotonic and unaffected by system time changes.
    /// </remarks>
    public RateLimiter(int maxPerSecond, int burstSize, RateLimitScope scope, TimeProvider timeProvider)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxPerSecond);
        ArgumentOutOfRangeException.ThrowIfNegative(burstSize);
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _maxPerSecond = maxPerSecond;
        _burstSize = burstSize;
        Scope = scope;
        _tokens = burstSize;
        _timestampFrequency = _timeProvider.TimestampFrequency;
        _minRefillTicks = MinTicksForOneToken(maxPerSecond, _timestampFrequency);
        _lastRefillTimestamp = _timeProvider.GetTimestamp();
    }

    // The fewest timestamp ticks that can add one token, so Refill can leave before it divides
    // when less time than that has passed. Refill adds a token once the whole elapsed
    // milliseconds times maxPerSecond reach 1,000. That takes ceil(1000 / maxPerSecond) whole
    // milliseconds, which is ceil(that * frequency / 1000) ticks: the same threshold, in ticks.
    // A limiter that adds no tokens never refills.
    private static long MinTicksForOneToken(int maxPerSecond, long frequency)
    {
        if (maxPerSecond <= 0) return long.MaxValue;
        var minMs = (1_000L + maxPerSecond - 1) / maxPerSecond;
        return (minMs * frequency + 999L) / 1_000L;
    }

    /// <summary>Attempts to consume one token. Returns <c>false</c> if the bucket is empty.</summary>
    public bool TryAcquire()
    {
        Refill();
        while (true)
        {
            var current = Volatile.Read(ref _tokens);
            if (current <= 0) return false;
            if (Interlocked.CompareExchange(ref _tokens, current - 1, current) == current)
                return true;
        }
    }

    /// <summary>
    /// The limiter a generated proxy uses: this limiter when <see cref="Scope"/> is
    /// <see cref="RateLimitScope.Shared"/>, or a new limiter with the same settings and time
    /// provider when it is <see cref="RateLimitScope.Instance"/>, so each proxy has its own budget.
    /// </summary>
    public RateLimiter ForProxyInstance() =>
        Scope == RateLimitScope.Instance
            ? new RateLimiter(_maxPerSecond, (int)_burstSize, Scope, _timeProvider)
            : this;

    private void Refill()
    {
        var now = _timeProvider.GetTimestamp();
        var last = Volatile.Read(ref _lastRefillTimestamp);
        // Less time than one token takes: nothing to add, and no divide or CAS to pay for. A
        // timestamp that went backwards lands here too. _lastRefillTimestamp stays as it is, so
        // time that is too short for one token accumulates instead of being discarded.
        if (now - last < _minRefillTicks) return;

        // Timestamps are in TimestampFrequency units, so convert to milliseconds before the
        // token maths.
        var elapsedMs = (now - last) * 1_000L / _timestampFrequency;
        if (elapsedMs <= 0) return;

        var toAdd = elapsedMs * _maxPerSecond / 1_000L;
        if (toAdd <= 0) return;

        // Only one thread wins the CAS on _lastRefillTimestamp — prevents double-refill
        if (Interlocked.CompareExchange(ref _lastRefillTimestamp, now, last) != last) return;

        // CAS loop on _tokens so concurrent TryAcquire() consumptions are not overwritten
        long current, next;
        do
        {
            current = Volatile.Read(ref _tokens);
            next = Math.Min(current + toAdd, _burstSize);
            if (next == current) return;
        }
        while (Interlocked.CompareExchange(ref _tokens, next, current) != current);
    }
}
