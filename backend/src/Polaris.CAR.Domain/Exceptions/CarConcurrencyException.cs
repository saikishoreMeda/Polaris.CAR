namespace Polaris.CAR.Domain.Exceptions;

public sealed class CarConcurrencyException()
    : Exception("This CAR has changed. Reload it before trying again.");

