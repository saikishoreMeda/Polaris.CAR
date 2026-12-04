namespace TicketSystem.Services;

public sealed class IncidentAssignmentException : Exception
{
    public IncidentAssignmentException(Exception? innerException = null)
        : base("Owner or approver does not exist.", innerException)
    {
    }
}
