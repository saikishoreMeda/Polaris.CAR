using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Npgsql;
using TicketSystem.Data;
using TicketSystem.Middleware;
using TicketSystem.Models.Auth;
using TicketSystem.Models.Incidents;
using TicketSystem.Services;

public sealed class IncidentService(CarIncidentDbContext dbContext) : IIncident
{
    private static readonly JsonSerializerOptions AuditJsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IncidentResponse?> GetIncidentByIdAsync(int id, CancellationToken cancellationToken)
    {
        var incident = await dbContext.Incidents.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return incident is null ? null : ToResponse(incident);
    }

    public async Task<IReadOnlyList<IncidentResponse>> GetAllIncidentsAsync(
        CurrentUser actor, CancellationToken cancellationToken)
    {
        var query = dbContext.Incidents.AsNoTracking();
        if (actor.RoleName is not (RegistrationRoles.Owner or RegistrationRoles.Approver))
        {
            query = query.Where(item => item.InitiatorId == actor.Id);
        }

        var incidents = await query.OrderBy(item => item.Id).ToListAsync(cancellationToken);
        return incidents.Select(ToResponse).ToList();
    }

    public async Task<IncidentResponse> CreateIncidentAsync(
        IncidentRequest request, CurrentUser actor, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await ValidateAssignmentsAsync(request, cancellationToken);

        var incident = new Incident
        {
            InitiatorId = actor.Id,
            UpdatedAt = DateTime.UtcNow
        };
        ApplyRequest(incident, request);
        dbContext.Incidents.Add(incident);
        await SaveChangesAsync(cancellationToken);

        dbContext.Audits.Add(CreateAudit(incident, actor, "Created", Snapshot(dbContext.Entry(incident), true)));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(incident);
    }

    public async Task<IncidentResponse?> UpdateIncidentAsync(
        int id, IncidentRequest request, CurrentUser actor, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var incident = await LockIncidentAsync(id, cancellationToken);
        if (incident is null)
        {
            return null;
        }

        await ValidateAssignmentsAsync(request, cancellationToken);
        ApplyRequest(incident, request);
        dbContext.ChangeTracker.DetectChanges();
        var entry = dbContext.Entry(incident);
        if (!entry.Properties.Any(property => property.IsModified))
        {
            await transaction.CommitAsync(cancellationToken);
            return ToResponse(incident);
        }

        incident.UpdatedAt = DateTime.UtcNow;
        dbContext.ChangeTracker.DetectChanges();
        var changes = entry.Properties
            .Where(property => property.IsModified && !property.Metadata.IsShadowProperty())
            .ToDictionary(property => property.Metadata.Name,
                property => new AuditValue(property.OriginalValue, property.CurrentValue));
        dbContext.Audits.Add(CreateAudit(incident, actor, "Updated", changes));
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(incident);
    }

    public async Task<bool> DeleteIncidentAsync(int id, CurrentUser actor, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var incident = await LockIncidentAsync(id, cancellationToken);
        if (incident is null)
        {
            return false;
        }

        dbContext.Audits.Add(CreateAudit(incident, actor, "Deleted", Snapshot(dbContext.Entry(incident), false)));
        dbContext.Incidents.Remove(incident);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<IncidentAuditResponse>> GetAuditAsync(int id, CancellationToken cancellationToken)
    {
        var audits = await dbContext.Audits.AsNoTracking()
            .Where(item => item.IncidentId == id)
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);
        return audits.Select(item => new IncidentAuditResponse(
            item.Id, item.IncidentId, item.IncidentNumber, item.ActorId, item.ActorRole,
            item.Action, new DateTimeOffset(item.CreatedAt),
            JsonSerializer.Deserialize<JsonElement>(item.Changes))).ToList();
    }

    private async Task<Incident?> LockIncidentAsync(int id, CancellationToken cancellationToken)
    {
        var incidents = await dbContext.Incidents
            .FromSqlInterpolated($"""SELECT * FROM "Incidents" WHERE "Id" = {id} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        return incidents.SingleOrDefault();
    }

    private async Task ValidateAssignmentsAsync(IncidentRequest request, CancellationToken cancellationToken)
    {
        var ids = new[] { request.OwnerId, request.ApproverId }
            .Where(id => id.HasValue).Select(id => id.GetValueOrDefault()).Distinct().ToArray();
        var count = await dbContext.Users.CountAsync(user => ids.Contains(user.Id), cancellationToken);
        if (count != ids.Length)
        {
            throw new IncidentAssignmentException();
        }
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ForeignKeyViolation,
            ConstraintName: "FK_Incidents_Users_OwnerId" or "FK_Incidents_Users_ApproverId"
        })
        {
            throw new IncidentAssignmentException(exception);
        }
    }

    private static void ApplyRequest(Incident incident, IncidentRequest request)
    {
        incident.Title = request.Title;
        incident.Description = request.Description;
        incident.Source = request.Source;
        incident.Severity = request.Severity;
        incident.Plant = request.Plant;
        incident.Line = request.Line;
        incident.PartNumber = request.PartNumber;
        incident.OwnerId = request.OwnerId;
        incident.ApproverId = request.ApproverId;
        incident.DueDate = request.DueDate?.UtcDateTime;
        incident.ContainmentAction = request.ContainmentAction;
        incident.RootCause = request.RootCause;
        incident.CorrectiveActionPlan = request.CorrectiveActionPlan;
        incident.VerificationNotes = request.VerificationNotes;
        incident.Status = request.Status;
        incident.ClosedAt = request.ClosedAt?.UtcDateTime;
        incident.CancellationComment = request.CancellationComment;
    }

    private static Dictionary<string, AuditValue> Snapshot(EntityEntry<Incident> entry, bool created) =>
        entry.Properties.Where(property => !property.Metadata.IsShadowProperty())
            .ToDictionary(property => property.Metadata.Name,
                property => created
                    ? new AuditValue(null, property.CurrentValue)
                    : new AuditValue(property.CurrentValue, null));

    private static Audit CreateAudit(
        Incident incident, CurrentUser actor, string action, Dictionary<string, AuditValue> changes)
    {
        var now = DateTime.UtcNow;
        return new Audit
        {
            IncidentId = incident.Id,
            IncidentNumber = incident.Number ?? throw new InvalidOperationException("Incident number was not generated."),
            ActorId = actor.Id,
            ActorRole = actor.RoleName,
            Action = action,
            Changes = JsonSerializer.Serialize(changes, AuditJsonOptions),
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private static IncidentResponse ToResponse(Incident incident) => new(
        incident.Id,
        incident.Number ?? throw new InvalidOperationException("Incident number was not generated."),
        incident.Title, incident.Description, incident.Source, incident.Severity,
        incident.Plant, incident.Line, incident.PartNumber, incident.InitiatorId,
        incident.OwnerId, incident.ApproverId,
        incident.DueDate is { } dueDate ? new DateTimeOffset(dueDate) : null,
        incident.ContainmentAction, incident.RootCause, incident.CorrectiveActionPlan,
        incident.VerificationNotes, incident.Status, new DateTimeOffset(incident.CreatedAt),
        new DateTimeOffset(incident.UpdatedAt),
        incident.ClosedAt is { } closedAt ? new DateTimeOffset(closedAt) : null,
        incident.CancellationComment);

    private sealed record AuditValue(object? Old, object? New);
}