namespace DocQueue.Api.Models;

public sealed record SubmitDocumentRequest(string FileName, int Pages);

public sealed record UpdateDocumentRequest(string FileName, int Pages);

public sealed record DocumentStatusDto(
    int Id,
    string FileName,
    int Pages,
    string Status,
    DateTime UpdatedAtUtc);
