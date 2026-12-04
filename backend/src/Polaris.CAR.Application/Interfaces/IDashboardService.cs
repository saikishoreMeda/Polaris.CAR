using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> SummaryAsync(CancellationToken ct);
}
