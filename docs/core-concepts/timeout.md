---
id: timeout
title: Timeout
sidebar_position: 2
---

# Timeout

The `[Timeout]` policy sets a wall-clock deadline for the entire operation — including all retry attempts and the backoff delays between them. If the deadline expires, the operation is cancelled regardless of which attempt is currently running.

---

## Configuration

```csharp
[Timeout(Ms = 5_000)]
public interface IExternalService
{
    ValueTask<string> FetchAsync(string id, CancellationToken ct);
}
```

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Ms` | `int` | required | Total operation timeout in milliseconds |

---

## How it works

The generator emits a `CancellationTokenSource` that is linked to the caller's `CancellationToken` and cancelled after `Ms` milliseconds:

```csharp
// Generated
using var __totalCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
__totalCts.CancelAfter(5_000);
```

The linked token `__totalCts.Token` is passed as the effective `CancellationToken` to all inner calls. This means:

1. The inner method can observe the timeout normally — it receives a cancellation token that fires at the deadline.
2. The caller's own cancellation token also fires the linked source — whichever expires first wins.
3. The proxy tells the two apart: when the caller's own token is what fired, `OperationCanceledException` propagates unchanged instead of being treated as the timeout.

---

## Total vs. per-attempt timeout

Two timeout concepts are available and can be combined:

| Concept | Set via | Scope |
|---------|---------|-------|
| Total timeout | `[Timeout(Ms = 5_000)]` | Wraps the entire operation including all retries and backoff |
| Per-attempt timeout | `PerAttemptTimeoutMs` on `[Retry]` | Cancels each individual attempt independently |

When both are configured, the per-attempt CTS is linked to the total CTS:

```csharp
// Generated — per-attempt is linked to total
using var __attemptCts = CancellationTokenSource.CreateLinkedTokenSource(__totalCts.Token);
__attemptCts.CancelAfter(perAttemptMs);
var __ct = __attemptCts.Token;
```

The earliest deadline always wins. If the total budget expires mid-attempt, the attempt CTS fires immediately (because they are linked).

---

## Cancellation token requirement

A timeout only propagates if the method accepts a `CancellationToken` parameter. If a method has `[Timeout]` but no `CancellationToken`, the generator emits diagnostic **ZR0002** (warning) — the timeout cannot cancel the inner call.

```csharp
// ZR0002: no CancellationToken — timeout cannot propagate
[Timeout(Ms = 1_000)]
ValueTask<string> LegacyCallAsync(string id);
```

Add a `CancellationToken` parameter to fix this:

```csharp
ValueTask<string> LegacyCallAsync(string id, CancellationToken ct);
```

---

## Allocation note

A warmed, sequential call whose `CancellationToken` can never be cancelled, `CancellationToken.None` or `default`, and whose inner call completes synchronously, allocates nothing when there is no per-attempt timeout: the proxy keeps one `CancellationTokenSource` and re-arms it for the next call. A first call, or one that overlaps another still holding the source, creates its own, and a pending call also boxes its state machine. The source goes back only when `TryReset` succeeds, which it does not once the timeout has fired, so a source that timed out is disposed and never reused.

A token that can be cancelled needs a source linked to it, and a linked source cannot be reused. Each such call allocates that source, its `CancelAfter` timer and the registration on the caller's token: 160 B per call on .NET 10. A method without a `CancellationToken` parameter uses the reused source too. `HappyPathAllocationTests` asserts both figures.

The reused source is shared by the calls of one proxy, one at a time: a call that finds it taken makes its own. The `CancellationToken` an inner method receives is therefore the source's token, valid for the length of the call. An inner method that keeps that token past the call, in a background task for example, would see it reset and armed for a later call; keep a copy of the caller's own token for that.

---

## Timeout without retry

`[Timeout]` can be used without `[Retry]`. The generated code creates the total CTS, makes a single inner call, and rethrows or returns failures:

```csharp
[Timeout(Ms = 500)]
public interface IFastService
{
    ValueTask<string> GetAsync(string id, CancellationToken ct);
}
```

Generated:
```csharp
using var __totalCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
__totalCts.CancelAfter(500);
var __ct = __totalCts.Token;
return await _inner.GetAsync(id, __ct).ConfigureAwait(false);
```
