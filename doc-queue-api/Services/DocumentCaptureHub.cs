using System.Collections.Concurrent;
using System.Threading.Channels;
using DocQueue.Api.Models;

namespace DocQueue.Api.Services;

public sealed class DocumentCaptureHub : IHostedService, IDisposable
{
    private readonly ILogger<DocumentCaptureHub> _logger;
    private readonly DocumentProcessingQueue _queue;
    private readonly ConcurrentDictionary<int, DocumentStatusDto> _documents = new();
    private readonly ConcurrentDictionary<Guid, Channel<DocumentStatusDto>> _subscribers = new();
    private int _nextId = 100;

    public DocumentCaptureHub(ILogger<DocumentCaptureHub> logger)
    {
        _logger = logger;
        _queue = new DocumentProcessingQueue(ProcessDocumentAsync);
        _queue.DocumentStarted += (_, e) => UpdateStatus(e.DocumentId, "Processing", e.Timestamp);
        _queue.DocumentCompleted += (_, e) => UpdateStatus(e.DocumentId, "Indexed", e.Timestamp);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting document processing queue");
        return _queue.StartAsync();
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping document processing queue");
        _queue.Stop();
        foreach (var channel in _subscribers.Values)
        {
            channel.Writer.TryComplete();
        }
        return Task.CompletedTask;
    }

    public IReadOnlyList<DocumentStatusDto> GetAll() =>
        _documents.Values.OrderBy(d => d.Id).ToList();

    public DocumentStatusDto? GetById(int id) =>
        _documents.TryGetValue(id, out var dto) ? dto : null;

    public DocumentStatusDto Submit(SubmitDocumentRequest request)
    {
        var id = Interlocked.Increment(ref _nextId);
        var dto = new DocumentStatusDto(
            id,
            request.FileName.Trim(),
            request.Pages,
            "Queued",
            DateTime.UtcNow);

        _documents[id] = dto;
        Broadcast(dto);
        _queue.Enqueue(new Document(id, dto.FileName));
        _logger.LogInformation("Enqueued document {DocumentId} ({FileName}, {Pages} pages)", id, dto.FileName, dto.Pages);
        return dto;
    }

    public DocumentStatusDto? UpdateMetadata(int id, UpdateDocumentRequest request)
    {
        if (!_documents.TryGetValue(id, out var existing))
        {
            return null;
        }

        var updated = existing with
        {
            FileName = request.FileName.Trim(),
            Pages = request.Pages,
            UpdatedAtUtc = DateTime.UtcNow
        };
        _documents[id] = updated;
        Broadcast(updated);
        _logger.LogInformation("Updated metadata for document {DocumentId}", id);
        return updated;
    }

    public (bool Found, bool InProgress) Remove(int id)
    {
        if (!_documents.TryGetValue(id, out var existing))
        {
            return (false, false);
        }

        if (existing.Status == "Processing")
        {
            return (true, true);
        }

        _documents.TryRemove(id, out _);
        _logger.LogInformation("Removed document {DocumentId}", id);
        return (true, false);
    }

    public (Guid SubscriptionId, ChannelReader<DocumentStatusDto> Reader) Subscribe()
    {
        var subId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<DocumentStatusDto>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
        _subscribers[subId] = channel;
        return (subId, channel.Reader);
    }

    public void Unsubscribe(Guid subscriptionId)
    {
        if (_subscribers.TryRemove(subscriptionId, out var channel))
        {
            channel.Writer.TryComplete();
        }
    }

    private void UpdateStatus(int id, string status, DateTime timestamp)
    {
        if (!_documents.TryGetValue(id, out var current))
        {
            return;
        }

        var updated = current with { Status = status, UpdatedAtUtc = timestamp };
        _documents[id] = updated;
        Broadcast(updated);
        _logger.LogInformation("Document {DocumentId} transitioned to {Status}", id, status);
    }

    private void Broadcast(DocumentStatusDto dto)
    {
        foreach (var channel in _subscribers.Values)
        {
            channel.Writer.TryWrite(dto);
        }
    }

    private async Task ProcessDocumentAsync(Document document)
    {
        await Task.Delay(800);
        if (document.FileName.Contains("corrupt", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Simulated failure while processing document {DocumentId} ({FileName})", document.Id, document.FileName);
            throw new InvalidOperationException("Unreadable scan");
        }
    }

    public void Dispose() => _queue.Dispose();
}
