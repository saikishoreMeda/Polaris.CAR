using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.Domain.Entities;

public sealed class CarHistory
{
    public Guid Id { get; init; }
    public Guid CarId { get; init; }
    public string ActorId { get; init; } = string.Empty;
    public DateTimeOffset OccurredAt { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string? Field { get; init; }
    public string? OldValue { get; init; }
    public string? NewValue { get; init; }
    public string? Comment { get; init; }
}
