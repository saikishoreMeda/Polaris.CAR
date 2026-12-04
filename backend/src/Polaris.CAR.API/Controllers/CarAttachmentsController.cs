using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Application.Interfaces;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars/{id:guid}/attachments")]
public sealed class CarAttachmentsController(IAttachmentService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CarAttachmentResponse>>> List(Guid id, CancellationToken ct) =>
        Ok(await service.ListAsync(id, ct));

    [HttpPost]
    [RequestSizeLimit(26 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 26 * 1024 * 1024)]
    [ProducesResponseType<CarAttachmentResponse>(201)]
    public async Task<ActionResult<CarAttachmentResponse>> Add(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file.Length is <= 0 or > 25 * 1024 * 1024)
            return Problem(title: "Upload a file up to 25 MiB.", statusCode: 400);
        await using var content = file.OpenReadStream();
        var attachment = await service.AddAsync(id, content, file.FileName, file.ContentType, ct);
        return CreatedAtAction(nameof(Download), new { id, attachmentId = attachment.Id }, attachment);
    }

    [HttpGet("{attachmentId:guid}")]
    public async Task<IActionResult> Download(Guid id, Guid attachmentId, CancellationToken ct)
    {
        var (content, metadata) = await service.DownloadAsync(id, attachmentId, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "no-store";
        return File(content, metadata.ContentType, metadata.FileName);
    }

    [HttpDelete("{attachmentId:guid}")]
    public async Task<IActionResult> Remove(Guid id, Guid attachmentId, CancellationToken ct)
    {
        await service.RemoveAsync(id, attachmentId, ct);
        return NoContent();
    }
}
