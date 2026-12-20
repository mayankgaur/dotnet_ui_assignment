# Challenge 2 — .NET Document Processing Queue

Bounded-concurrency FIFO document processing queue built with `Channel<Document>` and `SemaphoreSlim(3, 3)`.

## Prerequisites

- .NET 10 SDK (`dotnet --version`)

## Run & Test

```bash
dotnet run --project ./DocQueue.csproj
dotnet test ./DocQueue.Tests/DocQueue.Tests.csproj
```

## Layout

- `Contracts.cs` — `IDocumentProcessingQueue`, `Document`, `ProcessDocumentDelegate`, and `DocumentEventArgs`.
- `DocumentProcessingQueue.cs` — non-blocking enqueue, single-reader FIFO dispatch, max 3 concurrent workers, and isolated event notifications.
- `Program.cs` — console sample submitting 6 documents with a simulated failure on document `2`.
- `DocQueue.Tests/DocumentProcessingQueueTests.cs` — xUnit tests covering concurrency cap, FIFO start order, and failure isolation.

## Evaluation Questions & Answers

1. **How is FIFO start order guaranteed when multiple workers run concurrently?**
   A single reader loop drains `Channel<Document>` (`SingleReader = true`) and acquires `_concurrencyGate.WaitAsync(token)` *before* launching `ProcessSingleAsync`. That ensures documents enter processing and emit `DocumentStarted` in strict enqueue order, even though completion order can vary by document size.

2. **Why use `Channel<Document>` + `SemaphoreSlim(3, 3)` instead of `Task.Run` per `Enqueue` or manual `lock`/`Monitor`?**
   Spawning unbounded `Task.Run` calls floods the ThreadPool under burst uploads and breaks FIFO dispatch order. `Channel<T>` gives lock-free non-blocking `TryWrite`, clean completion signaling, and an easy upgrade path to `BoundedChannelOptions` for backpressure.

3. **How are exceptions isolated so one bad document or subscriber cannot kill the queue?**
   `ProcessSingleAsync` wraps `_processor(doc)` in `try/catch/finally` so `_concurrencyGate.Release()` and `DocumentCompleted` always execute. `RaiseEvent` loops over `GetInvocationList()` and isolates exceptions per subscriber.

4. **What happens during `Stop()` when work is already running?**
   `_channel.Writer.TryComplete()` stops further writes, cancellation wakes `WaitToReadAsync`, and the `finally` block awaits `Task.WhenAll` on already-dispatched workers so in-flight documents finish cleanly without leaking tasks.

5. **What would change for production document capture at scale?**
   Switch to `Channel.CreateBounded<Document>` for memory bounds, persist pending jobs in a durable broker or database outbox across process restarts, pass a `CancellationToken` into `ProcessDocumentDelegate`, and add retry/dead-letter handling with structured failure reasons on `DocumentEventArgs`.
