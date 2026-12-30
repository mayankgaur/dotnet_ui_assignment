using System.Text.Json;
using DocQueue.Api.Models;
using DocQueue.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DocQueue.Api.Controllers;

[ApiController]
[Route("api/documents")]
public sealed class DocumentsController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly DocumentCaptureHub _hub;

    public DocumentsController(DocumentCaptureHub hub)
    {
        _hub = hub;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<DocumentStatusDto>> GetAll() => Ok(_hub.GetAll());

    [HttpGet("{id:int}")]
    public ActionResult<DocumentStatusDto> GetById(int id)
    {
        var item = _hub.GetById(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public ActionResult<DocumentStatusDto> Submit([FromBody] SubmitDocumentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileName) || request.Pages <= 0)
        {
            return BadRequest("Valid FileName and Pages (> 0) are required.");
        }

        var created = _hub.Submit(request);
        return AcceptedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch("{id:int}")]
    public ActionResult<DocumentStatusDto> Update(int id, [FromBody] UpdateDocumentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileName) || request.Pages <= 0)
        {
            return BadRequest("Valid FileName and Pages (> 0) are required.");
        }

        var updated = _hub.UpdateMetadata(id, request);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var (found, inProgress) = _hub.Remove(id);
        if (!found) return NotFound();
        if (inProgress) return Conflict("Cannot remove a document while processing.");
        return NoContent();
    }

    [HttpGet("events")]
    public async Task StreamEvents(CancellationToken cancellationToken)
    {
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";

        var (subId, reader) = _hub.Subscribe();
        try
        {
            await foreach (var item in reader.ReadAllAsync(cancellationToken))
            {
                var payload = JsonSerializer.Serialize(item, JsonOptions);
                await Response.WriteAsync($"data: {payload}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Client disconnected.
        }
        finally
        {
            _hub.Unsubscribe(subId);
        }
    }
}
