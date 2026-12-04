using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface IAttachmentService
{
    Task<IReadOnlyList<CarAttachmentResponse>> ListAsync(Guid id, CancellationToken ct);
    Task<CarAttachmentResponse> AddAsync(Guid id, Stream content, string fileName, string contentType, CancellationToken ct);
    Task<(Stream Content, CarAttachmentResponse Metadata)> DownloadAsync(Guid id, Guid attachmentId, CancellationToken ct);
    Task RemoveAsync(Guid id, Guid attachmentId, CancellationToken ct);
}
