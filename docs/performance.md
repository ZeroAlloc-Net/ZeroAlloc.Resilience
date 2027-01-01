---
id: performance
title: Performance
sidebar_position: 4
---

# Performance

ZeroAlloc.Resilience is designed so that the proxy adds **zero heap allocation** on the happy path of a warmed, sequential call whose inner call completes synchronously and that has no per-attempt timeout, `[Timeout]` included whenever the caller's token cannot be cancelled. The tests assert it for methods that return `ValueTask<T>`; a `Task<T>` method also allocates the `Task<T>` it returns, unless the runtime has one cached for the result. Every 0 B on this page holds under those conditions (see [Allocation gates](#allocation-gates)). All benchmarks are measured with [BenchmarkDotNet](https://benchmarkdotnet.org/) (.NET 10, Release mode, `[MemoryDiagnoser]`).

## Head-to-head vs Polly v8

<!-- BENCH:START -->
_Last refreshed: 2026-10-21. Polly.Core 8.8.0, BenchmarkDotNet 0.15.8, .NET 10.0.13 on Windows 11, i9-12900HK, on an otherwise idle machine. Every benchmark ran out of process in three launches, pinned to two performance cores. Allocations are exact. Speed is shown as same-run ratios; absolute timings are not published._

[Polly](https://github.com/App-vNext/Polly) v8 (`ResiliencePipeline`) is the de-facto resilience library in .NET. Every row was measured side by side in one BenchmarkDotNet run. "ZA vs Polly" divides the Polly row's mean by the ZA row's for the same operation; the brackets give the lowest and highest of the three launches.

| Operation | ZA vs Polly | Launch range | Polly alloc | ZA alloc |
|---|---:|---:|---:|---:|
| Retry, happy path | **20.0× faster** | 18.8–21.0 | 64 B | **0 B** |
| CircuitBreaker, closed | **23.3× faster** | 21.6–24.7 | 64 B | **0 B** |
| Retry with 2/3 failures | parity, 1.00× | 0.99–1.01 | 3,108 B ¶ | **952 B** ¶ |
| Retry with 2/3 failures, **backoff=0** (isolates loop overhead) | **2.8× faster** | 2.78–2.80 | 1,984 B | **576 B** |
| All-policies stacked, happy path | **7.7× faster** | 6.95–8.21 | 104 B | **0 B** ‖ |
| All-policies stacked, retry triggers (2/3 fail) | parity, 1.01× † | 1.01–1.02 | 3,322 B ¶ | **1,320 B** ¶ |
| All-policies stacked, CB open (fast-reject) | **1.30× faster** | 1.26–1.33 | 1,352 B | **912 B** |

† These two rows need a per-iteration reset, so BenchmarkDotNet ran them as a separate job with one invocation per iteration; the comparison divides their means from the same run.

‖ Since that capture the proxy reuses one `CancellationTokenSource` per proxy when the caller's token cannot be cancelled, so the row allocates 0 B for warmed, sequential calls that complete synchronously, asserted by `HappyPathAllocationTests`. A token that can be cancelled needs a linked source and costs 160 B. The timing ratio is the earlier capture and is not re-measured here.

¶ These four rows wait on `Task.Delay`, so their timers and continuations allocate on other threads, and BenchmarkDotNet's figure moved between runs: the previous capture reported 7,904 B and 6,008 B for the all-policies pair, and this run 4,464 B for Polly's. They were re-measured with the precise process-wide counter, `GC.GetTotalAllocatedBytes(true)`, over 100 calls each after warm-up, and the table shows those figures.

The happy-path gap is driven by Polly's `ResiliencePipeline.ExecuteAsync` walking the strategy chain via delegate dispatch and allocating a `ResilienceContext` per call (64 B). ZA emits one direct method per interface — the retry/CB checks are inline `if` statements and `Volatile.Read` calls. No context object, no closure, no delegate.

**Retry with failures.** With a 1 ms backoff both libraries spend almost all of each call in two `Task.Delay(1)` waits, which on Windows each last a timer tick of about 15.6 ms, so they are level and the timer, not the retry loop, sets the figure. At backoff 0 the loop itself is measured, and ZA is 2.8× faster with 71% less allocation.

**All-policies stacked comparison.** Three rows compare a 4-policy stack (Retry + Timeout + RateLimit + CircuitBreaker). **Happy path** measures cumulative dispatch overhead — ZA wins because the generator emits one flat method with inline policy checks, while Polly walks the strategy chain with delegate dispatch. The timings and the Polly column are the capture above, in which ZA allocated 144 B, the `CancellationTokenSource` and timer of `[Timeout]`; the proxy now reuses that source (‖). **Retry triggers** measures the most realistic prod failure mode — inner fails 2/3, retry recovers; both libraries are bound by the same `Task.Delay(1ms)` floor, and ZA allocates 60% less.

**CB open (fast-reject)** measures the steady-state cost when the circuit is open. The generated proxy checks `CanExecute()` once, before it creates the timeout's `CancellationTokenSource` or enters the retry loop, and throws `ResilienceException` straight away, so an open circuit is never retried; see [Execution Order](core-concepts/execution-order.md). Polly's retry is configured not to handle `BrokenCircuitException`, so it too rejects once per call. The 912 B ZA allocates is the cost of throwing that one `ResilienceException` and catching it through the awaited `ValueTask`: the single-policy CircuitBreaker-open and RateLimit-exhausted rows in the self-benchmark below have no retry at all and allocate the same 912 B. Polly's rejection costs 1,352 B.

Rate-limit and timeout limits in the all-policies harness are set to `int.MaxValue` permits / 60s ResetMs so neither policy trips during measurement. The rate-limiter apples-to-apples comparison is deferred because the two libraries' rate-limiter implementations differ (Polly wraps `System.Threading.RateLimiting.ConcurrencyLimiter`; ZA has its own throughput-based impl).
<!-- BENCH:END -->

## Self-benchmark (all ZA scenarios)

Measured in the same session as the Polly comparison, in one BenchmarkDotNet run. Allocations are exact. Speed is shown as same-run ratios; absolute timings are not published. `Ratio` is each row's mean relative to the retry proxy's happy path: the direct call takes well under a nanosecond, too little to divide by.

| Benchmark | Ratio to retry proxy | Launch range | Allocated |
|---|---:|---:|---:|
| Direct call (no proxy) | 0.06 | 0.04–0.07 | 0 B |
| Retry proxy — first attempt succeeds | 1.00 | | 0 B |
| CircuitBreaker proxy — Closed state | 1.00 | 0.85–1.09 | 0 B |
| RateLimit proxy — token available | 2.67 | 2.29–2.91 | 0 B |
| All-policies proxy — happy path | 9.54 | 8.11–10.54 | 0 B † |
| CircuitBreaker proxy — Open (fast-reject) | 329 | 285–353 | 912 B § |
| RateLimit proxy — exhausted (fast-reject) | 321 | 277–347 | 912 B § |
| Retry proxy — 2 failures then success | ‡ | | 952 B ‡ |

† The timing is the earlier capture, in which this row allocated 144 B: the `CancellationTokenSource` created by `[Timeout]` plus the timer its `CancelAfter` starts. The proxy now reuses that source for a token that cannot be cancelled, and `HappyPathAllocationTests` asserts 0 B for warmed, sequential, synchronously completing calls on every test run; a token that can be cancelled still allocates 160 B.

‡ The 2-failure retry benchmark includes real `Task.Delay(backoff)` pauses (`BackoffMs = 1`), two Windows timer ticks of about 15.6 ms each, so its time measures the timer, not the proxy, and no ratio is given. The allocation includes the two exceptions the inner implementation throws, re-measured process-wide like the ¶ rows above.

§ The rejection check allocates nothing; the 912 B is the `ResilienceException` the proxy throws and the benchmark catches through the awaited `ValueTask`. Both fast-reject paths throw the same exception, so they allocate the same.

## Re-measured against hand-written baselines

Measured 2026-12-15 on an Intel Core i9-12900HK laptop (AC power, Windows 11, .NET 10.0.16, BenchmarkDotNet 0.15.8), out of process, three launches per benchmark, not pinned to cores, with chat clients and a browser open. Allocations are exact; speed is a same-run ratio, shown as the mean of the three launches and the lowest to highest launch. The Polly comparison and the earlier self-benchmark table above are not re-run here.

**Proxy against a hand-written equivalent** (`HandWrittenBaselineBenchmarks`; the hand-written code is each category's `Baseline`):

| Benchmark | Proxy / hand-written | Launch range | Proxy alloc | Hand-written alloc |
|---|---:|---:|---:|---:|
| Circuit breaker, closed | 0.84 | 0.82–0.85 | 0 B | 0 B |
| Retry, first attempt succeeds | 1.35 | 1.28–1.46 | 0 B | 0 B |
| Retry, 2 failures then success, no backoff | 1.09 | 1.09–1.10 | 432 B | 432 B |

The retry happy-path baseline is a few nanoseconds and BenchmarkDotNet flagged it as multimodal, so its ratio carries the widest range here. The two-failure row allocates what the hand-written loop allocates, which is the two exceptions the inner call throws.

**Single-thread cost of each policy, same run** (`ResilienceBenchmarks`, three benchmarks selected). There is no hand-written baseline for these, so the ratio is to the closed circuit breaker proxy, the cheapest of the three:

| Benchmark | Ratio to circuit breaker closed | Launch range | Allocated |
|---|---:|---:|---:|
| Circuit breaker, closed | 1.00 | | 0 B |
| Rate limit, token available | 3.04 | 2.95–3.17 | 0 B |
| All four policies, happy path, `CancellationToken.None` | 10.37 | 9.65–11.58 | 0 B |

The all-policies row allocates 0 B now, down from the 144 B of the earlier capture. Its time relative to the circuit breaker is about what the earlier table showed relative to the retry proxy (9.5), so the reuse of the timeout source removed the allocation without a visible change in time.

**Eight threads** (`MultiThreadBenchmarks`; each figure is per call). These ratios come from an earlier version of the harness, which used `Parallel.For` and so ran at most eight workers, not necessarily eight; the harness now starts eight threads and has not been re-timed:

| Benchmark | Ratio to circuit breaker closed | Launch range |
|---|---:|---:|
| Circuit breaker, closed, 8 threads | 1.00 | |
| Rate limit, token available, 8 threads | 37.9 | 35.2–40.5 |

No allocation figure is published for these rows. BenchmarkDotNet printed none, but the figure comes from the benchmark thread and `Parallel.For` ran the calls on worker threads, so it could not show their allocations. The single-thread rows above and the gates in `HappyPathAllocationTests` carry the 0 B claim.

The benchmark's own direct-call baseline measured 0.08 ns per call, below what BenchmarkDotNet can resolve, so ratios to it are not published. The rate limiter is far more costly than the breaker under contention: its token bucket is a shared atomic that all eight threads update, while the closed breaker only reads. No before-and-after of R4 or R5 was run, so these rows show the current state, not the effect of those changes.

## What drives each result

**Direct call** — `ValueTask.FromResult("ok")` from the inner implementation. Baseline reference.

**Retry — first attempt succeeds** — enters the retry loop, runs the `for` iteration once, calls the inner method, returns. Zero allocation.

**CircuitBreaker — Closed** — `CanExecute()` is a `Volatile.Read` on a `long` field. Call passes through. Zero allocation.

**RateLimit — token available** — `TryAcquire()` is a `Volatile.Read` + `Interlocked.CompareExchange`. Token decremented, call passes through. Zero allocation.

**All-policies — happy path** — rate-limit check, CB check, take the proxy's spare `CancellationTokenSource` and `CancelAfter`, inner call, `OnSuccess`, `TryReset` and put the source back, return. With a token that can be cancelled, the source is linked to it instead, and neither it nor its timer can be reused: 160 B. A per-attempt linked CTS is added only when `PerAttemptTimeoutMs` is set.

**CB — Open (fast-reject)** — `CanExecute()` returns `false` immediately and the proxy throws `ResilienceException`. The check itself allocates nothing; throwing and catching the exception costs 912 B and is why this row's ratio, 705.49, is far above the closed-circuit call's 4.29.

**RateLimit — exhausted** — `TryAcquire()` returns `false` after seeing zero tokens and the proxy throws `ResilienceException`. The check allocates nothing; the exception costs the same 912 B as the open circuit.

## Allocation gates

Every figure in this section is asserted exactly by a test on each run (.NET 10, x64, Linux), in `HappyPathAllocationTests`, `PendingAllocationTests` and `FailurePathAllocationTests`.

**Inner call still pending.** A real inner call finishes after the proxy has returned, so the proxy's `async` state machine is boxed on the heap, and the box is the proxy's cost for the call. It holds the method's locals, so it grows with the policies:

| Policies on the method | Box | A call still pending also holds |
|---|---:|---:|
| `[CircuitBreaker]` or `[RateLimit]` | 144 B | |
| `[Retry]`, with or without those | 176 B | |
| `[Timeout]` | 152 B | the 144 B source and timer |
| All four | 192 B | the 144 B source and timer |

A sequential call whose token cannot be cancelled gives the `[Timeout]` source back when it finishes in time, so once finished it costs the box alone; that is the case the gates measure. A source is disposed instead when its timeout fired, when it is linked to a token that can be cancelled, or when another call has already put one back. A call that is still pending holds the proxy's spare source, and the next call makes another. The gates are `PendingAllocationTests`.

**Failure paths.** A rejected call allocates the `ResilienceException` it throws and the stack trace recorded while it unwinds: 1,160 B for an open circuit, an exhausted rate limit and an open circuit under all policies, the same exception each time. A retry that fails twice and then succeeds, with no backoff so that the whole call runs on one thread, allocates 592 B, which is the two exceptions the inner call throws. The benchmark rows above that read 912 B and 952 B come from other captures, which await the call and, for the retry, wait on `Task.Delay`; the gates measure a synchronous wait on the calling thread, so the figures differ by the way the exception is observed.

## Design invariants

- **No boxing** — `CircuitBreakerFsm` and `RateLimiter` use `long` fields; enum values cast to/from `long` is a no-op at the CPU level.
- **No closures, no delegates** — the proxy is a concrete class with a concrete method. Nothing is captured.
- **No LINQ on the hot path** — branching is compiled into `if` checks and a `for` loop. Values are read from `readonly` fields holding sealed policy objects; no allocation per call, and the per-attempt `CancellationTokenSource` is created only when a per-attempt timeout is set.
- **A linked `CancellationTokenSource` is the only per-call allocation on a warmed, synchronously completing happy path of a method that does not return `Task<T>`** — one per call when `[Timeout]` is configured and the caller's token can be cancelled. Calls that are still pending, first or overlapping `[Timeout]` calls and per-attempt timeouts allocate as described above.

## Running the benchmarks yourself

```bash
cd benchmarks/ZeroAlloc.Resilience.Benchmarks
dotnet run -c Release -- --filter '*PollyComparisonBenchmark*' '*ResilienceBenchmarks*' --launchCount 3
```

To run a specific benchmark:

```bash
dotnet run -c Release -- --filter "*HappyPath*" --inProcess
```
