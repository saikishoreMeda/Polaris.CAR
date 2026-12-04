using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars/{id:guid}/attachments")]
[ProducesResponseType<ProblemDetails>(501)]
public sealed class CarAttachmentsController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CarAttachmentResponse>>(200)]
    public ActionResult<IReadOnlyList<CarAttachmentResponse>> List(Guid id) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpPost]
    [ProducesResponseType<CarAttachmentResponse>(201)]
    public ActionResult<CarAttachmentResponse> Add(Guid id, IFormFile file) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpGet("{attachmentId:guid}")]
    [ProducesResponseType(200)]
    public IActionResult Download(Guid id, Guid attachmentId) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpDelete("{attachmentId:guid}")]
    [ProducesResponseType(204)]
    public IActionResult Remove(Guid id, Guid attachmentId) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);
}
