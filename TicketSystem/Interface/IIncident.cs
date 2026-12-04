using TicketSystem.Middleware;
using TicketSystem.Models.Incidents;

public interface IIncident
{
    Task<IncidentResponse?> GetIncidentByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<IncidentResponse>> GetAllIncidentsAsync(CurrentUser actor, CancellationToken cancellationToken);
    Task<IncidentResponse> CreateIncidentAsync(IncidentRequest request, CurrentUser actor, CancellationToken cancellationToken);
    Task<IncidentResponse?> UpdateIncidentAsync(int id, IncidentRequest request, CurrentUser actor, CancellationToken cancellationToken);
    Task<bool> DeleteIncidentAsync(int id, CurrentUser actor, CancellationToken cancellationToken);
    Task<IReadOnlyList<IncidentAuditResponse>> GetAuditAsync(int id, CancellationToken cancellationToken);
}