using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Entities;

namespace Polaris.CAR.Application.Interfaces;

public interface INotificationService
{
    void Enqueue(NotificationOutbox notification);
}
