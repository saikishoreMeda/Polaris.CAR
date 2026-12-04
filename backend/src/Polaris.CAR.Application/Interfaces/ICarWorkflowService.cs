using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface ICarWorkflowService
{
    Task<CarResponse> TransitionAsync(Guid id, CarTransitionRequest request, CancellationToken ct);
    Task<IReadOnlyList<AllowedTransitionResponse>> AllowedAsync(Guid id, CancellationToken ct);
    Task<CarResponse> ReassignAsync(Guid id, ReassignCarRequest request, CancellationToken ct);
}
