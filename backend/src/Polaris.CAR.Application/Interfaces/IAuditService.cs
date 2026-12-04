using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface IAuditService
{
    Task<IReadOnlyList<CarHistoryResponse>> HistoryAsync(Guid id, CancellationToken ct);
}
