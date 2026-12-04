using System.ComponentModel.DataAnnotations;
using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.Application.DTOs;

public sealed record LoginRequest(
    [Required, StringLength(256)] string UsernameOrEmail,
    [Required, StringLength(256)] string Password);

public sealed record LoginResponse(
    string UserId,
    string DisplayName,
    IReadOnlyList<string> Roles);

public sealed record CreateCarRequest(
    [Required, StringLength(200)] string Title,
    [Required, StringLength(4000)] string Description,
    CarSource Source,
    CarSeverity Severity,
    [Required, StringLength(150)] string Plant,
    [StringLength(100)] string? Line,
    [StringLength(100)] string? PartNumber,
    string? OwnerId,
    string? ApproverId,
    DateOnly? DueDate);

public sealed record UpdateCarRequest(
    [Required, StringLength(200)] string Title,
    [Required, StringLength(4000)] string Description,
    CarSource Source,
    CarSeverity Severity,
    [Required, StringLength(150)] string Plant,
    [StringLength(100)] string? Line,
    [StringLength(100)] string? PartNumber,
    string? OwnerId,
    string? ApproverId,
    DateOnly? DueDate,
    [StringLength(4000)] string? ContainmentAction,
    [StringLength(4000)] string? RootCause,
    [StringLength(4000)] string? CorrectiveActionPlan,
    [StringLength(4000)] string? VerificationNotes,
    [Required, RegularExpression("^[A-Za-z0-9+/]{11}=$")] string RowVersion);

public sealed record CarResponse(
    Guid Id,
    string CarNumber,
    string Title,
    string Description,
    CarSource Source,
    CarSeverity Severity,
    string Plant,
    string? Line,
    string? PartNumber,
    CarStatus Status,
    string InitiatorId,
    string? OwnerId,
    string? ApproverId,
    DateOnly? DueDate,
    [StringLength(4000)] string? ContainmentAction,
    [StringLength(4000)] string? RootCause,
    [StringLength(4000)] string? CorrectiveActionPlan,
    [StringLength(4000)] string? VerificationNotes,
    string? CancellationComment,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    DateTimeOffset? UpdatedAt,
    string? UpdatedBy,
    DateTimeOffset? ClosedAt,
    string RowVersion);

public sealed record CarListResponse(
    Guid Id,
    string CarNumber,
    string Title,
    CarSeverity Severity,
    CarStatus Status,
    string Plant,
    string? OwnerId,
    string? ApproverId,
    DateOnly? DueDate,
    DateTimeOffset CreatedAt);

public sealed record CarFilterRequest(
    string? Search = null,
    CarStatus? Status = null,
    CarSeverity? Severity = null,
    string? Plant = null,
    string? OwnerId = null,
    DateOnly? DueFrom = null,
    DateOnly? DueTo = null,
    bool? Overdue = null,
    string SortBy = "dueDate",
    bool Descending = false,
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 10);

public sealed record CarTransitionRequest(
    CarStatus TargetStatus,
    [Required, RegularExpression("^[A-Za-z0-9+/]{11}=$")] string RowVersion,
    [StringLength(4000)] string? Comment);

public sealed record AllowedTransitionResponse(
    CarStatus TargetStatus,
    string Label,
    bool RequiresComment);

public sealed record ReassignCarRequest(
    string OwnerId,
    [Required, RegularExpression("^[A-Za-z0-9+/]{11}=$")] string RowVersion,
    [StringLength(4000)] string? Comment);

public sealed record CarHistoryResponse(
    Guid Id,
    string ActorId,
    DateTimeOffset OccurredAt,
    string EventType,
    string? Field,
    string? OldValue,
    string? NewValue,
    [StringLength(4000)] string? Comment);

public sealed record CarAttachmentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string UploadedBy,
    DateTimeOffset UploadedAt);

public sealed record DashboardSummaryResponse(
    int Total,
    int Active,
    int Closed,
    int Overdue,
    IReadOnlyDictionary<CarSeverity, int> BySeverity,
    IReadOnlyDictionary<CarStatus, int> ByStatus,
    IReadOnlyList<CarListResponse> Recent);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);


public sealed record CarUserOption(string Id, string DisplayName, IReadOnlyList<string> Roles);
