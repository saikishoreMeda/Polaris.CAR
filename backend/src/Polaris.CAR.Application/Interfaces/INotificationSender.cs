using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface INotificationSender
{
    Task SendAsync(NotificationOutbox notification, CancellationToken ct);
}
