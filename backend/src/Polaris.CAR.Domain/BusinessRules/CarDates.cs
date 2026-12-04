using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.Domain.BusinessRules;

public static class CarDates
{
    public static bool IsOverdue(CorrectiveAction car, DateOnly today) =>
        car.DueDate < today && car.Status is not (CarStatus.Closed or CarStatus.Cancelled);
}
