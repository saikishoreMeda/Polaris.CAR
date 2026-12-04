using Polaris.CAR.Domain.BusinessRules;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.UnitTests;

public class CarDatesTests
{
    [Theory]
    [InlineData(CarStatus.Open, -1, true)]
    [InlineData(CarStatus.Open, 0, false)]
    [InlineData(CarStatus.Open, 1, false)]
    [InlineData(CarStatus.Closed, -1, false)]
    [InlineData(CarStatus.Cancelled, -1, false)]
    public void DeterminesOverdueStatus(CarStatus status, int offset, bool expected)
    {
        var today = new DateOnly(2026, 10, 1);
        var car = new CorrectiveAction { Status = status, DueDate = today.AddDays(offset) };
        Assert.Equal(expected, CarDates.IsOverdue(car, today));
    }
}
