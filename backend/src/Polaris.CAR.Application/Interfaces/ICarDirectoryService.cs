using Polaris.CAR.Application.DTOs;

namespace Polaris.CAR.Application.Interfaces;

public interface ICarDirectoryService
{
    Task<IReadOnlyList<CarUserOption>> ListUsersAsync(CancellationToken ct);
}
