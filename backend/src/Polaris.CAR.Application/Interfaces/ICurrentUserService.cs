using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }
    bool IsInRole(string role);
}
