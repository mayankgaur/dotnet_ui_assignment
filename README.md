# Principal Software Developer (UI) Assignment

Implementations for both coding challenges plus an optional ASP.NET Core controller host connecting them:

- [`assignment-1-data-grid`](./assignment-1-data-grid/README.md) — Angular 19 standalone reusable grid (`OnPush`, Signals state service, no third-party grid libraries).
- [`assignment-2-doc-queue`](./assignment-2-doc-queue/README.md) — .NET 10 bounded-concurrency FIFO document queue (`Channel<Document>` + `SemaphoreSlim` + xUnit tests).
- `doc-queue-api` — ASP.NET Core 10 controller API exposing `DocumentProcessingQueue` over REST + Server-Sent Events with rolling file logging.
