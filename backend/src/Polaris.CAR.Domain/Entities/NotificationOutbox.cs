using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.Domain.Entities;

public sealed class NotificationOutbox
{
    public Guid Id { get; set; }
    public Guid? CarId { get; set; }
    public NotificationType Type { get; set; }
    public NotificationStatus Status { get; set; }
    public string DeduplicationKey { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? LastError { get; set; }
}
