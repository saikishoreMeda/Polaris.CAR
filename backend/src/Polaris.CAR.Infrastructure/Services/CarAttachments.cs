using Microsoft.EntityFrameworkCore;
using Polaris.CAR.Application.Common;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Infrastructure.Services;

internal sealed partial class CarOperations
{
    public async Task<IReadOnlyList<CarAttachmentResponse>> ListAsync(Guid id, CancellationToken ct)
    {
        await FindAsync(id, false, ct);
        var rows = await db.CarAttachments.AsNoTracking().Where(row => row.CarId == id)
            .OrderByDescending(row => row.UploadedAt).ThenBy(row => row.Id).ToListAsync(ct);
        return rows.Select(AttachmentResponse).ToArray();
    }

    public async Task<CarAttachmentResponse> AddAsync(Guid id, Stream content, string fileName, string contentType, CancellationToken ct)
    {
        var car = await FindAsync(id, true, ct);
        EnsureMutable(car);
        Require(Initiated(car) || Owns(car) || Approver);
        if (await db.CarAttachments.CountAsync(row => row.CarId == id, ct) >= 20)
            throw new CarOperationException(CarFailure.Conflict, "This CAR already has 20 attachments.");

        var stored = await files.WriteAsync(content, fileName, ct);
        var row = new CarAttachment
        {
            Id = Guid.NewGuid(), CarId = id, FileName = stored.Name, ContentType = stored.ContentType,
            StorageKey = stored.Key, Sha256 = stored.Hash, SizeBytes = stored.Size,
            UploadedBy = Actor, UploadedAt = clock.GetUtcNow()
        };
        try
        {
            db.CarAttachments.Add(row);
            Audit(car, "AttachmentAdded", "Attachment", null, row.FileName);
            Touch(car);
            await SaveAsync(ct);
        }
        catch (Exception exception) when (exception is Polaris.CAR.Domain.Exceptions.CarConcurrencyException or DbUpdateException)
        {
            // A concurrency rollback is definitive. Preserve the file on other database failures
            // since a lost connection may leave the commit outcome unknown.
            if (exception is Polaris.CAR.Domain.Exceptions.CarConcurrencyException) files.TryDelete(stored.Key);
            throw;
        }
        return AttachmentResponse(row);
    }

    public async Task<(Stream Content, CarAttachmentResponse Metadata)> DownloadAsync(Guid id, Guid attachmentId, CancellationToken ct)
    {
        var row = await FindAttachmentAsync(id, attachmentId, ct);
        return (files.Open(row.StorageKey), AttachmentResponse(row));
    }

    public async Task RemoveAsync(Guid id, Guid attachmentId, CancellationToken ct)
    {
        var car = await FindAsync(id, true, ct);
        EnsureMutable(car);
        var row = await FindAttachmentAsync(id, attachmentId, ct);
        Require(row.UploadedBy == Actor || Approver);
        row.DeletedAt = clock.GetUtcNow();
        row.DeletedBy = Actor;
        Audit(car, "AttachmentRemoved", "Attachment", row.FileName, null);
        Touch(car);
        await SaveAsync(ct);
    }

    private async Task<CarAttachment> FindAttachmentAsync(Guid id, Guid attachmentId, CancellationToken ct) =>
        await db.CarAttachments.SingleOrDefaultAsync(row => row.CarId == id && row.Id == attachmentId, ct)
        ?? throw new CarOperationException(CarFailure.Missing, "Attachment was not found.");

    private static CarAttachmentResponse AttachmentResponse(CarAttachment row) =>
        new(row.Id, row.FileName, row.ContentType, row.SizeBytes, row.UploadedBy, row.UploadedAt);
}
