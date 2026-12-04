namespace Polaris.CAR.Domain.Constants;

public static class CarRoles
{
    public const string Initiator = "Car.Initiator";
    public const string Owner = "Car.Owner";
    public const string Approver = "Car.Approver";
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[] { Initiator, Owner, Approver });
}
