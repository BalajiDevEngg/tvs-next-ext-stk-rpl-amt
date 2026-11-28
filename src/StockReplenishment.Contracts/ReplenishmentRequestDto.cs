namespace StockReplenishment.Contracts;

public sealed record ReplenishmentRequestDto(
    int Id,
    StockLocationDto Location,
    RequestPriority Priority,
    RequestStatus Status,
    string RequestedBy,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime? SubmittedAtUtc,
    string? ReviewedBy,
    DateTime? ReviewedAtUtc,
    string? RejectionReason,
    DateTime? FulfilledAtUtc,
    StockCheckStatus StockCheckStatus,
    DateTime? StockCheckCompletedAtUtc,
    string? StockCheckError,
    IReadOnlyList<ReplenishmentRequestLineDto> Lines);
