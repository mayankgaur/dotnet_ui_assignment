using System.Threading.Channels;

namespace DocQueue;

public sealed class DocumentProcessingQueue : IDocumentProcessingQueue, IDisposable
{
    private const int DefaultMaxConcurrency = 3;

    private readonly ProcessDocumentDelegate _processor;
    private readonly Channel<Document> _channel;
    private readonly SemaphoreSlim _concurrencyGate;
    private readonly object _lifecycleLock = new();
    private readonly List<Task> _inFlight = new();

    private CancellationTokenSource? _cts;
    private Task? _dispatchLoop;
    private bool _disposed;

    public event EventHandler<DocumentEventArgs>? DocumentStarted;
    public event EventHandler<DocumentEventArgs>? DocumentCompleted;

    public DocumentProcessingQueue(
        ProcessDocumentDelegate processor,
        int maxConcurrency = DefaultMaxConcurrency)
    {
        ArgumentNullException.ThrowIfNull(processor);
        if (maxConcurrency <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxConcurrency), "Must be at least 1.");
        }

        _processor = processor;
        _concurrencyGate = new SemaphoreSlim(maxConcurrency, maxConcurrency);
        _channel = Channel.CreateUnbounded<Document>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
    }

    public void Enqueue(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!_channel.Writer.TryWrite(document))
        {
            throw new InvalidOperationException("Queue is no longer accepting documents.");
        }
    }

    public Task StartAsync()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        lock (_lifecycleLock)
        {
            if (_dispatchLoop is not null && !_dispatchLoop.IsCompleted)
            {
                return Task.CompletedTask;
            }

            _cts = new CancellationTokenSource();
            _dispatchLoop = Task.Run(() => DispatchAsync(_cts.Token));
        }

        return Task.CompletedTask;
    }

    public void Stop()
    {
        Task? loop;
        CancellationTokenSource? cts;

        lock (_lifecycleLock)
        {
            cts = _cts;
            loop = _dispatchLoop;
            _cts = null;
            _dispatchLoop = null;
        }

        _channel.Writer.TryComplete();
        cts?.Cancel();

        try
        {
            loop?.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            // Expected on stop.
        }
        finally
        {
            cts?.Dispose();
        }
    }

    private async Task DispatchAsync(CancellationToken token)
    {
        try
        {
            while (await _channel.Reader.WaitToReadAsync(token).ConfigureAwait(false))
            {
                while (_channel.Reader.TryRead(out var doc))
                {
                    await _concurrencyGate.WaitAsync(token).ConfigureAwait(false);

                    var worker = ProcessSingleAsync(doc);
                    lock (_inFlight)
                    {
                        _inFlight.RemoveAll(t => t.IsCompleted);
                        _inFlight.Add(worker);
                    }
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Graceful shutdown requested via Stop().
        }
        finally
        {
            Task[] remaining;
            lock (_inFlight)
            {
                remaining = _inFlight.ToArray();
            }

            await Task.WhenAll(remaining).ConfigureAwait(false);
        }
    }

    private async Task ProcessSingleAsync(Document doc)
    {
        RaiseEvent(DocumentStarted, doc.Id);
        try
        {
            await _processor(doc).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Keep queue alive when an individual document fails.
        }
        finally
        {
            RaiseEvent(DocumentCompleted, doc.Id);
            _concurrencyGate.Release();
        }
    }

    private void RaiseEvent(EventHandler<DocumentEventArgs>? handler, int documentId)
    {
        if (handler is null) return;

        var args = new DocumentEventArgs
        {
            DocumentId = documentId,
            Timestamp = DateTime.UtcNow
        };

        foreach (var subscriber in handler.GetInvocationList().Cast<EventHandler<DocumentEventArgs>>())
        {
            try
            {
                subscriber(this, args);
            }
            catch
            {
                // Isolate faulty event listeners from queue workers.
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _concurrencyGate.Dispose();
    }
}
