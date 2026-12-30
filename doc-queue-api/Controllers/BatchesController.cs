using DocQueue.Api.Models;
using DocQueue.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DocQueue.Api.Controllers;

[ApiController]
[Route("api/batches")]
public sealed class BatchesController : ControllerBase
{
    private readonly BatchStore _store;

    public BatchesController(BatchStore store)
    {
        _store = store;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<BatchDto>> GetAll() => Ok(_store.GetAll());

    [HttpGet("{batchCode}")]
    public ActionResult<BatchDto> GetByCode(string batchCode)
    {
        var batch = _store.GetByCode(batchCode);
        return batch is null ? NotFound() : Ok(batch);
    }

    [HttpPost]
    public ActionResult<BatchDto> Create([FromBody] CreateBatchRequest request)
    {
        var (batch, error) = _store.Create(request);
        if (error is not null)
        {
            return error.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                ? Conflict(error)
                : BadRequest(error);
        }

        return CreatedAtAction(nameof(GetByCode), new { batchCode = batch!.BatchCode }, batch);
    }

    [HttpPost("{batchCode}/ingest")]
    public ActionResult<IReadOnlyList<DocumentStatusDto>> Ingest(string batchCode)
    {
        var docs = _store.Ingest(batchCode);
        return docs is null ? NotFound() : Accepted(docs);
    }

    [HttpDelete("{batchCode}")]
    public IActionResult Delete(string batchCode) =>
        _store.Delete(batchCode) ? NoContent() : NotFound();
}
