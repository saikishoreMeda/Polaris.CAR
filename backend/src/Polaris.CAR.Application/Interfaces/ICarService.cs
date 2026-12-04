using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface ICarService
{
    Task<PagedResponse<CarListResponse>> ListAsync(CarFilterRequest filter, CancellationToken ct);
    Task<CarResponse?> GetAsync(Guid id, CancellationToken ct);
    Task<CarResponse> CreateAsync(CreateCarRequest request, CancellationToken ct);
    Task<CarResponse> UpdateAsync(Guid id, UpdateCarRequest request, CancellationToken ct);
}
