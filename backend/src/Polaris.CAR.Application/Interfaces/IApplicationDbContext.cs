using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface IApplicationDbContext
{
    IQueryable<CorrectiveAction> Cars { get; }
    IQueryable<CarHistory> History { get; }
    IQueryable<CarAttachment> Attachments { get; }
    IQueryable<NotificationOutbox> Outbox { get; }
    Task<int> SaveChangesAsync(CancellationToken ct);
}
