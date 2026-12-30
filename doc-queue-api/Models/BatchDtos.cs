namespace DocQueue.Api.Models;

public sealed record CreateBatchRequest(string BatchCode, string Scanner, int ItemCount);

public sealed record BatchDto(
    string BatchCode,
    string Scanner,
    int ItemCount,
    string CreatedAt);
