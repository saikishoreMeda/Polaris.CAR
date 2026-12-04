using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Polaris.CAR.Application.Common;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Application.Interfaces;
using Polaris.CAR.Domain.BusinessRules;
using Polaris.CAR.Domain.Constants;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Domain.Enums;
using Polaris.CAR.Domain.Exceptions;
using Polaris.CAR.Infrastructure.Identity;
using Polaris.CAR.Infrastructure.Persistence;

namespace Polaris.CAR.Infrastructure.Services;

internal sealed partial class CarOperations(
    ApplicationDbContext db, UserManager<ApplicationUser> users, ICurrentUserService user,
    TimeProvider clock, FileStorage.PrivateAttachmentStore files)
    : ICarService, ICarWorkflowService, IAuditService, IDashboardService, ICarDirectoryService, IAttachmentService
{
    private string Actor => user.UserId ?? throw new CarOperationException(CarFailure.Forbidden, "Sign in to proceed.");
    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
    private bool Approver => user.IsInRole(CarRoles.Approver);
    private bool OwnerRole => user.IsInRole(CarRoles.Owner) || Approver;
    private bool CanInitiate => user.IsInRole(CarRoles.Initiator) || OwnerRole;

    private bool Owns(CorrectiveAction car) => OwnerRole && car.OwnerId == Actor;
    private bool Initiated(CorrectiveAction car) => CanInitiate && car.InitiatorId == Actor;

    public async Task<PagedResponse<CarListResponse>> ListAsync(CarFilterRequest filter, CancellationToken ct)
    {
        var query = db.CorrectiveActions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(car => car.CarNumber.Contains(search) || car.Title.Contains(search) ||
                (car.PartNumber != null && car.PartNumber.Contains(search)));
        }
        if (filter.Status is { } status) query = query.Where(car => car.Status == status);
        if (filter.Severity is { } severity) query = query.Where(car => car.Severity == severity);
        if (!string.IsNullOrWhiteSpace(filter.Plant)) query = query.Where(car => car.Plant == filter.Plant);
        if (!string.IsNullOrWhiteSpace(filter.OwnerId)) query = query.Where(car => car.OwnerId == filter.OwnerId);
        if (filter.DueFrom is { } from) query = query.Where(car => car.DueDate >= from);
        if (filter.DueTo is { } to) query = query.Where(car => car.DueDate <= to);
        var today = Today;
        if (filter.Overdue is { } overdue)
            query = query.Where(car => (car.DueDate != null && car.DueDate < today &&
                car.Status != CarStatus.Closed && car.Status != CarStatus.Cancelled) == overdue);
        if (filter.Page < 1 || filter.PageSize is < 1 or > 100 || (long)(filter.Page - 1) * filter.PageSize > int.MaxValue)
            throw new CarOperationException(CarFailure.Invalid, "Paging values are out of range.");
        var ordered = (filter.SortBy, filter.Descending) switch
        {
            ("dueDate", false) => query.OrderBy(car => car.DueDate == null).ThenBy(car => car.DueDate),
            ("dueDate", true) => query.OrderBy(car => car.DueDate == null).ThenByDescending(car => car.DueDate),
            ("createdAt", false) => query.OrderBy(car => car.CreatedAt),
            ("createdAt", true) => query.OrderByDescending(car => car.CreatedAt),
            _ => throw new CarOperationException(CarFailure.Invalid, "Sort by dueDate or createdAt.")
        };
        var total = await query.CountAsync(ct);
        var page = await ordered.ThenBy(car => car.Id).Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize).ToListAsync(ct);
        return new(page.Select(ListRow).ToArray(), filter.Page, filter.PageSize, total);
    }

    public async Task<CarResponse?> GetAsync(Guid id, CancellationToken ct) =>
        Response(await FindAsync(id, false, ct));

    public async Task<CarResponse> CreateAsync(CreateCarRequest request, CancellationToken ct)
    {
        Require(CanInitiate);
        await ValidateAssignmentsAsync(request.OwnerId, request.ApproverId);
        var now = clock.GetUtcNow();
        var number = await db.Database.SqlQueryRaw<long>("SELECT NEXT VALUE FOR [dbo].[CarNumberSequence] AS [Value]")
            .ToListAsync(ct);
        var car = new CorrectiveAction
        {
            Id = Guid.NewGuid(), CarNumber = FormattableString.Invariant($"CAR-{now.Year:D4}-{number.Single():D4}"),
            Title = request.Title.Trim(), Description = request.Description.Trim(), Plant = request.Plant.Trim(),
            Severity = request.Severity, Source = request.Source, Line = Clean(request.Line), PartNumber = Clean(request.PartNumber),
            OwnerId = Clean(request.OwnerId), ApproverId = Clean(request.ApproverId), DueDate = request.DueDate,
            Status = CarStatus.Draft, InitiatorId = Actor, CreatedBy = Actor, CreatedAt = now
        };
        db.CorrectiveActions.Add(car);
        Audit(car, "Created", null, null, JsonSerializer.Serialize(new { car.Status, car.Title, car.Description, car.Source, car.Severity, car.Plant, car.Line, car.PartNumber, car.OwnerId, car.ApproverId, car.DueDate }, OutboxJson));
        await SaveAsync(ct);
        return Response(car);
    }

    public async Task<CarResponse> UpdateAsync(Guid id, UpdateCarRequest request, CancellationToken ct)
    {
        var car = await FindAsync(id, true, ct);
        CheckVersion(car, request.RowVersion);
        EnsureMutable(car);
        switch (car.Status)
        {
            case CarStatus.Draft:
                Require(Initiated(car));
                await ValidateAssignmentsAsync(request.OwnerId, request.ApproverId);
                Change(car, nameof(car.Title), car.Title, request.Title.Trim(), value => car.Title = value!);
                Change(car, nameof(car.Description), car.Description, request.Description.Trim(), value => car.Description = value!);
                Change(car, nameof(car.Plant), car.Plant, request.Plant.Trim(), value => car.Plant = value!);
                Change(car, nameof(car.Source), car.Source, request.Source, value => car.Source = value);
                Change(car, nameof(car.Severity), car.Severity, request.Severity, value => car.Severity = value);
                Change(car, nameof(car.Line), car.Line, Clean(request.Line), value => car.Line = value);
                Change(car, nameof(car.PartNumber), car.PartNumber, Clean(request.PartNumber), value => car.PartNumber = value);
                Change(car, nameof(car.OwnerId), car.OwnerId, Clean(request.OwnerId), value => car.OwnerId = value);
                Change(car, nameof(car.ApproverId), car.ApproverId, Clean(request.ApproverId), value => car.ApproverId = value);
                Change(car, nameof(car.DueDate), car.DueDate, request.DueDate, value => car.DueDate = value);
                break;
            case CarStatus.Containment:
                Require(Owns(car));
                Change(car, nameof(car.ContainmentAction), car.ContainmentAction, Clean(request.ContainmentAction), value => car.ContainmentAction = value);
                break;
            case CarStatus.RootCauseAnalysis:
                Require(Owns(car));
                Change(car, nameof(car.RootCause), car.RootCause, Clean(request.RootCause), value => car.RootCause = value);
                break;
            case CarStatus.CorrectiveAction:
                Require(Owns(car));
                Change(car, nameof(car.CorrectiveActionPlan), car.CorrectiveActionPlan, Clean(request.CorrectiveActionPlan), value => car.CorrectiveActionPlan = value);
                break;
            case CarStatus.Verification:
                Require(Approver);
                Change(car, nameof(car.VerificationNotes), car.VerificationNotes, Clean(request.VerificationNotes), value => car.VerificationNotes = value);
                break;
            default:
                throw new CarOperationException(CarFailure.Forbidden, "No fields are editable at this stage.");
        }
        Touch(car);
        await SaveAsync(ct);
        return Response(car);
    }

    public async Task<CarResponse> TransitionAsync(Guid id, CarTransitionRequest request, CancellationToken ct)
    {
        var car = await FindAsync(id, true, ct);
        CheckVersion(car, request.RowVersion);
        EnsureMutable(car);
        var step = CarWorkflow.From(car.Status).SingleOrDefault(step => step.To == request.TargetStatus)
            ?? throw new CarOperationException(CarFailure.Conflict, "This transition is unavailable in the current state.");
        Require(CanPerform(car, step));
        if (CarWorkflow.Validate(car, step, Today, request.Comment) is { } error)
            throw new CarOperationException(CarFailure.Invalid, error);
        if (step.To == CarStatus.Open) await ValidateAssignmentsAsync(car.OwnerId, car.ApproverId);
        car.Status = step.To;
        if (step.To == CarStatus.Closed)
            Change(car, nameof(car.ClosedAt), car.ClosedAt, clock.GetUtcNow(), value => car.ClosedAt = value);
        if (step.To == CarStatus.Cancelled) car.CancellationComment = Clean(request.Comment);
        var audit = Audit(car, "Transition", nameof(car.Status), step.From.ToString(), step.To.ToString(), Clean(request.Comment));
        Queue(car, audit, step.To switch
        {
            CarStatus.Open => [car.OwnerId, car.ApproverId],
            CarStatus.Verification => [car.ApproverId],
            CarStatus.Closed or CarStatus.Cancelled => [car.InitiatorId, car.OwnerId],
            CarStatus.CorrectiveAction when step.From == CarStatus.Verification => [car.OwnerId],
            _ => []
        }, step.To is CarStatus.Open or CarStatus.Closed or CarStatus.Cancelled);
        Touch(car);
        await SaveAsync(ct);
        return Response(car);
    }

    public async Task<IReadOnlyList<AllowedTransitionResponse>> AllowedAsync(Guid id, CancellationToken ct)
    {
        var car = await FindAsync(id, false, ct);
        return CarWorkflow.From(car.Status).Where(step => CanPerform(car, step))
            .Select(step => new AllowedTransitionResponse(step.To, step.Label, step.RequiresComment)).ToArray();
    }

    public async Task<CarResponse> ReassignAsync(Guid id, ReassignCarRequest request, CancellationToken ct)
    {
        Require(Approver);
        var car = await FindAsync(id, true, ct);
        CheckVersion(car, request.RowVersion);
        EnsureMutable(car);
        if (car.Status == CarStatus.Draft) throw new CarOperationException(CarFailure.Conflict, "Open the CAR before reassigning it.");
        var ownerId = Clean(request.OwnerId) ?? throw new CarOperationException(CarFailure.Invalid, "An owner is required.");
        await ValidateAssignmentsAsync(ownerId, null);
        if (car.OwnerId == ownerId) return Response(car);
        var audit = Audit(car, "Reassigned", nameof(car.OwnerId), car.OwnerId, ownerId, Clean(request.Comment));
        car.OwnerId = ownerId;
        Queue(car, audit, [ownerId], false);
        Touch(car);
        await SaveAsync(ct);
        return Response(car);
    }

    public async Task<IReadOnlyList<CarHistoryResponse>> HistoryAsync(Guid id, CancellationToken ct)
    {
        await FindAsync(id, false, ct);
        return await db.CarHistory.AsNoTracking().Where(row => row.CarId == id)
            .OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id)
            .Select(row => new CarHistoryResponse(row.Id, row.ActorId, row.OccurredAt, row.EventType, row.Field,
                row.OldValue, row.NewValue, row.Comment)).ToListAsync(ct);
    }

    public async Task<DashboardSummaryResponse> SummaryAsync(CancellationToken ct)
    {
        var query = db.CorrectiveActions.AsNoTracking();
        var totals = await query.GroupBy(car => new { car.Status, car.Severity })
            .Select(group => new { group.Key.Status, group.Key.Severity, Count = group.Count() }).ToListAsync(ct);
        var byStatus = Enum.GetValues<CarStatus>().ToDictionary(status => status,
            status => totals.Where(row => row.Status == status).Sum(row => row.Count));
        var bySeverity = Enum.GetValues<CarSeverity>().ToDictionary(severity => severity,
            severity => totals.Where(row => row.Severity == severity).Sum(row => row.Count));
        var today = Today;
        var overdue = await query.CountAsync(car => car.DueDate < today && car.Status != CarStatus.Closed && car.Status != CarStatus.Cancelled, ct);
        var recent = await query.OrderByDescending(car => car.CreatedAt).ThenBy(car => car.Id).Take(5).ToListAsync(ct);
        return new(totals.Sum(row => row.Count), totals.Where(row => row.Status != CarStatus.Draft && !CarWorkflow.IsTerminal(row.Status))
            .Sum(row => row.Count), byStatus[CarStatus.Closed], overdue, bySeverity, byStatus, recent.Select(ListRow).ToArray());
    }

    public async Task<IReadOnlyList<CarUserOption>> ListUsersAsync(CancellationToken ct)
    {
        var assignments = await (from account in db.Users.AsNoTracking()
            join link in db.UserRoles on account.Id equals link.UserId
            join role in db.Roles on link.RoleId equals role.Id
            where role.Name == CarRoles.Owner || role.Name == CarRoles.Approver
            orderby account.DisplayName, account.UserName
            select new { account.Id, Display = account.DisplayName == "" ? account.UserName! : account.DisplayName, Role = role.Name })
            .ToListAsync(ct);
        return assignments.GroupBy(row => (row.Id, row.Display)).Select(group =>
            new CarUserOption(group.Key.Id, group.Key.Display,
                group.Select(row => row.Role!).Distinct().ToArray())).ToArray();
    }

    private async Task<CorrectiveAction> FindAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? db.CorrectiveActions.AsTracking() : db.CorrectiveActions.AsNoTracking();
        return await query.SingleOrDefaultAsync(car => car.Id == id, ct)
            ?? throw new CarOperationException(CarFailure.Missing, "CAR was not found.");
    }

    private bool CanPerform(CorrectiveAction car, WorkflowStep step) => step.Actor switch
    {
        WorkflowActor.Initiator => Initiated(car),
        WorkflowActor.AssignedOwner => Owns(car),
        WorkflowActor.Approver => Approver,
        _ => false
    };

    private async Task ValidateAssignmentsAsync(string? ownerId, string? approverId)
    {
        if (Clean(ownerId) is { } ownerKey)
        {
            var owner = await users.FindByIdAsync(ownerKey);
            if (owner is null || !(await users.IsInRoleAsync(owner, CarRoles.Owner) || await users.IsInRoleAsync(owner, CarRoles.Approver)))
                throw new CarOperationException(CarFailure.Invalid, "Select a user who has the CAR owner or approver role.");
        }
        if (Clean(approverId) is { } approverKey)
        {
            var approver = await users.FindByIdAsync(approverKey);
            if (approver is null || !await users.IsInRoleAsync(approver, CarRoles.Approver))
                throw new CarOperationException(CarFailure.Invalid, "Select a user who has the CAR approver role.");
        }
    }

    private static void Require(bool allowed)
    {
        if (!allowed) throw new CarOperationException(CarFailure.Forbidden, "You do not have permission for this CAR action.");
    }

    private static void EnsureMutable(CorrectiveAction car)
    {
        if (CarWorkflow.IsTerminal(car.Status))
            throw new CarOperationException(CarFailure.Conflict, "Closed and cancelled CARs are read-only.");
    }

    private static void CheckVersion(CorrectiveAction car, string expected)
    {
        if (!StringComparer.Ordinal.Equals(Convert.ToBase64String(car.RowVersion), expected))
            throw new CarConcurrencyException();
    }

    private void Touch(CorrectiveAction car)
    {
        car.UpdatedAt = clock.GetUtcNow();
        car.UpdatedBy = Actor;
        db.Entry(car).Property(row => row.UpdatedAt).IsModified = true;
    }

    private void Change<T>(CorrectiveAction car, string field, T before, T after, Action<T> apply)
    {
        if (EqualityComparer<T>.Default.Equals(before, after)) return;
        apply(after);
        Audit(car, "FieldChanged", field, Format(before), Format(after));
    }

    private static string? Format<T>(T value) => value switch
    {
        null => null,
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)
    };

    private CarHistory Audit(CorrectiveAction car, string kind, string? field, string? before, string? after, string? comment = null)
    {
        var row = new CarHistory
        {
            Id = Guid.NewGuid(), CarId = car.Id, ActorId = Actor, OccurredAt = clock.GetUtcNow(),
            EventType = kind, Field = field, OldValue = before, NewValue = after, Comment = comment
        };
        db.CarHistory.Add(row);
        return row;
    }

    private void Queue(CorrectiveAction car, CarHistory audit, IEnumerable<string?> recipients, bool teams)
    {
        var payload = JsonSerializer.Serialize(new
        {
            car.CarNumber, car.Title, car.Severity, car.Status, car.DueDate,
            change = audit.Field == nameof(car.Status) ? $"{audit.OldValue} → {audit.NewValue}" : "Owner reassigned",
            path = $"/cars/{car.Id}"
        }, OutboxJson);
        foreach (var recipient in recipients.OfType<string>().Distinct(StringComparer.Ordinal))
            Add(NotificationType.Email, recipient);
        if (teams) Add(NotificationType.Teams, "car-channel");

        void Add(NotificationType type, string recipient)
        {
            var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes($"{audit.Id:N}:{type}:{recipient}")));
            db.NotificationOutbox.Add(new NotificationOutbox
            {
                Id = Guid.NewGuid(), CarId = car.Id, Type = type, Status = NotificationStatus.Pending,
                DeduplicationKey = key, Recipient = recipient, Payload = payload,
                CreatedAt = audit.OccurredAt, NextAttemptAt = audit.OccurredAt
            });
        }
    }

    private static readonly JsonSerializerOptions OutboxJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    private async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new CarConcurrencyException(); }
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static CarResponse Response(CorrectiveAction car) => new(
        car.Id, car.CarNumber, car.Title, car.Description, car.Source, car.Severity, car.Plant, car.Line,
        car.PartNumber, car.Status, car.InitiatorId, car.OwnerId, car.ApproverId, car.DueDate, car.ContainmentAction,
        car.RootCause, car.CorrectiveActionPlan, car.VerificationNotes, car.CancellationComment, car.CreatedAt,
        car.CreatedBy, car.UpdatedAt, car.UpdatedBy, car.ClosedAt, Convert.ToBase64String(car.RowVersion));

    private static CarListResponse ListRow(CorrectiveAction car) => new(car.Id, car.CarNumber, car.Title,
        car.Severity, car.Status, car.Plant, car.OwnerId, car.ApproverId, car.DueDate, car.CreatedAt);
}
