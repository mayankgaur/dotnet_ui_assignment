using System.Collections.Concurrent;
using DocQueue.Api.Models;

namespace DocQueue.Api.Services;

public sealed class BatchStore
{
    private readonly ILogger<BatchStore> _logger;
    private readonly DocumentCaptureHub _captureHub;
    private readonly ConcurrentDictionary<string, BatchDto> _batches = new(StringComparer.OrdinalIgnoreCase);

    public BatchStore(ILogger<BatchStore> logger, DocumentCaptureHub captureHub)
    {
        _logger = logger;
        _captureHub = captureHub;

        Seed(new BatchDto("B-401", "Mailroom-01", 4, "2026-12-27"));
        Seed(new BatchDto("B-402", "AP-Desk-03", 3, "2026-12-27"));
    }

    public IReadOnlyList<BatchDto> GetAll() =>
        _batches.Values.OrderBy(b => b.BatchCode, StringComparer.OrdinalIgnoreCase).ToList();

    public BatchDto? GetByCode(string batchCode) =>
        _batches.TryGetValue(batchCode, out var batch) ? batch : null;

    public (BatchDto? Batch, string? Error) Create(CreateBatchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BatchCode) || string.IsNullOrWhiteSpace(request.Scanner))
        {
            return (null, "BatchCode and Scanner are required.");
        }

        if (request.ItemCount <= 0)
        {
            return (null, "ItemCount must be greater than zero.");
        }

        var dto = new BatchDto(
            request.BatchCode.Trim().ToUpperInvariant(),
            request.Scanner.Trim(),
            request.ItemCount,
            DateTime.UtcNow.ToString("yyyy-MM-dd"));

        if (!_batches.TryAdd(dto.BatchCode, dto))
        {
            return (null, $"Batch '{dto.BatchCode}' already exists.");
        }

        _logger.LogInformation("Created batch {BatchCode} ({Scanner}, {ItemCount} items)", dto.BatchCode, dto.Scanner, dto.ItemCount);
        return (dto, null);
    }

    public IReadOnlyList<DocumentStatusDto>? Ingest(string batchCode)
    {
        if (!_batches.TryGetValue(batchCode, out var batch))
        {
            return null;
        }

        var submitted = new List<DocumentStatusDto>(batch.ItemCount);
        for (var i = 1; i <= batch.ItemCount; i++)
        {
            var fileName = $"{batch.BatchCode.ToLowerInvariant()}-doc-{i:D2}.pdf";
            submitted.Add(_captureHub.Submit(new SubmitDocumentRequest(fileName, Pages: (i % 6) + 1)));
        }

        _logger.LogInformation("Ingested {Count} documents from batch {BatchCode}", submitted.Count, batch.BatchCode);
        return submitted;
    }

    public bool Delete(string batchCode)
    {
        var removed = _batches.TryRemove(batchCode, out _);
        if (removed)
        {
            _logger.LogInformation("Deleted batch {BatchCode}", batchCode);
        }
        return removed;
    }

    private void Seed(BatchDto batch) => _batches[batch.BatchCode] = batch;
}
