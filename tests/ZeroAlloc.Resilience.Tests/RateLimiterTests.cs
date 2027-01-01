using Microsoft.Extensions.Time.Testing;
using System.Threading.Tasks;
using ZeroAlloc.Resilience;

namespace ZeroAlloc.Resilience.Tests;

public class RateLimiterTests
{
    [Fact]
    public void BurstTokens_AllAcquirable_Immediately()
    {
        var limiter = new RateLimiter(maxPerSecond: 10, burstSize: 3, scope: RateLimitScope.Shared);
        limiter.TryAcquire().Should().BeTrue();
        limiter.TryAcquire().Should().BeTrue();
        limiter.TryAcquire().Should().BeTrue();
        limiter.TryAcquire().Should().BeFalse(); // bucket empty
    }

    [Fact]
    public void AfterElapsedTime_TokensRefill()
    {
        // Deterministic: the limiter reads this clock, so no wall-clock timing is involved.
        // The previous version ran at 100/s against Environment.TickCount64, whose ~15ms
        // granularity exceeded the 10ms refill interval -- a single tick handed back a whole
        // token and the "bucket is empty" assertion failed roughly two runs in five.
        var time = new FakeTimeProvider();
        var limiter = new RateLimiter(maxPerSecond: 100, burstSize: 1, RateLimitScope.Shared, time);

        limiter.TryAcquire().Should().BeTrue();   // consumes the burst token
        limiter.TryAcquire().Should().BeFalse();  // empty, and the clock cannot have moved

        time.Advance(TimeSpan.FromMilliseconds(50)); // exactly 5 tokens at 100/s
        limiter.TryAcquire().Should().BeTrue();
    }

    [Fact]
    public void BeforeRefillInterval_StaysEmpty()
    {
        // The other half of the contract, which wall-clock timing could never assert:
        // just under one token's worth of time must refill nothing.
        var time = new FakeTimeProvider();
        var limiter = new RateLimiter(maxPerSecond: 100, burstSize: 1, RateLimitScope.Shared, time);

        limiter.TryAcquire().Should().BeTrue();
        time.Advance(TimeSpan.FromMilliseconds(9)); // one token needs 10ms
        limiter.TryAcquire().Should().BeFalse();
    }

    [Fact]
    public void Scope_Property_ReflectsConstructorArg()
    {
        new RateLimiter(10, 1, RateLimitScope.Shared).Scope.Should().Be(RateLimitScope.Shared);
        new RateLimiter(10, 1, RateLimitScope.Instance).Scope.Should().Be(RateLimitScope.Instance);
    }

    // A clock with a chosen frequency, advanced one tick at a time, to test the exact tick at
    // which a token is added.
    private sealed class TickClock(long frequency) : TimeProvider
    {
        public long Ticks;
        public override long TimestampFrequency => frequency;
        public override long GetTimestamp() => Ticks;
    }

    // Refill adds a token once the whole elapsed milliseconds times maxPerSecond reach 1,000.
    // The limiter skips the arithmetic when less than that has passed, and must skip exactly then.
    [Theory]
    [InlineData(100, 10_000_000L)]          // 10 ms, 100,000 ticks at 10 MHz
    [InlineData(100, 1_000_000_000L)]       // the same 10 ms at 1 GHz
    [InlineData(3, 10_000_000L)]            // 1000 / 3 = 333.3, so 334 ms
    [InlineData(3, 1_000_000_000L)]
    [InlineData(1, 1_000_000_000L)]         // one token a second
    [InlineData(1_000, 1_000_000_000L)]     // one a millisecond
    [InlineData(int.MaxValue, 1_000_000_000L)]
    [InlineData(7, 64L)]                    // a coarse clock: 143 ms is 9.1 ticks
    public void TokenIsAddedAtTheFirstTickThatRoundsToEnoughMilliseconds(int maxPerSecond, long frequency)
    {
        // The reference: the formula Refill used before it skipped anything.
        long Added(long ticks) => ticks * 1_000L / frequency * maxPerSecond / 1_000L;

        // Added never decreases as ticks grow, so the first tick that adds a token is found by
        // doubling an upper bound and then halving the interval.
        var high = 1L;
        while (Added(high) < 1) high *= 2;
        var low = 1L;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (Added(middle) < 1) low = middle + 1;
            else high = middle;
        }
        var firstTick = low;

        var clock = new TickClock(frequency);
        var limiter = new RateLimiter(maxPerSecond, burstSize: 1, RateLimitScope.Shared, clock);
        limiter.TryAcquire().Should().BeTrue();

        clock.Ticks = firstTick - 1;
        limiter.TryAcquire().Should().BeFalse("one tick short of the first token");

        clock.Ticks = firstTick;
        limiter.TryAcquire().Should().BeTrue("the first tick that adds a token");
    }

    [Fact]
    public void TimeTooShortForOneToken_Accumulates()
    {
        var time = new FakeTimeProvider();
        var limiter = new RateLimiter(maxPerSecond: 100, burstSize: 1, RateLimitScope.Shared, time);
        limiter.TryAcquire().Should().BeTrue();

        // Five 2 ms steps, each too short for a token on its own, add up to the 10 ms one needs.
        for (var i = 0; i < 4; i++)
        {
            time.Advance(TimeSpan.FromMilliseconds(2));
            limiter.TryAcquire().Should().BeFalse();
        }

        time.Advance(TimeSpan.FromMilliseconds(2));
        limiter.TryAcquire().Should().BeTrue();
    }

    [Fact]
    public void ARefilledBucket_NeverExceedsTheBurst()
    {
        var time = new FakeTimeProvider();
        var limiter = new RateLimiter(maxPerSecond: 100, burstSize: 2, RateLimitScope.Shared, time);

        time.Advance(TimeSpan.FromSeconds(10)); // a full bucket stays full
        limiter.TryAcquire().Should().BeTrue();
        limiter.TryAcquire().Should().BeTrue();
        limiter.TryAcquire().Should().BeFalse();
    }

    [Fact]
    public void ZeroPerSecond_NeverRefills()
    {
        var time = new FakeTimeProvider();
        var limiter = new RateLimiter(maxPerSecond: 0, burstSize: 1, RateLimitScope.Shared, time);
        limiter.TryAcquire().Should().BeTrue();

        time.Advance(TimeSpan.FromDays(1));
        limiter.TryAcquire().Should().BeFalse();
    }

    [Fact]
    public void ClockGoingBackwards_AddsNothingAndDoesNotRewindTheRefillPoint()
    {
        var clock = new TickClock(1_000_000_000L) { Ticks = 5_000_000_000L };
        var limiter = new RateLimiter(maxPerSecond: 100, burstSize: 1, RateLimitScope.Shared, clock);
        limiter.TryAcquire().Should().BeTrue();

        clock.Ticks = 1_000_000_000L;
        limiter.TryAcquire().Should().BeFalse();

        clock.Ticks = 5_000_000_000L + 9_999_999L; // 1 ns short of 10 ms after the construction
        limiter.TryAcquire().Should().BeFalse();
        clock.Ticks = 5_000_000_000L + 10_000_000L;
        limiter.TryAcquire().Should().BeTrue();
    }
}
