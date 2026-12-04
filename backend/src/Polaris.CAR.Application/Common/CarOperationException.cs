namespace Polaris.CAR.Application.Common;

public enum CarFailure { Invalid, Forbidden, Missing, Conflict }

public sealed class CarOperationException(CarFailure failure, string message) : Exception(message)
{
    public CarFailure Failure { get; } = failure;
}
