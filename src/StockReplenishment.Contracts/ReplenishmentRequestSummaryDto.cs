namespace StockReplenishment.Contracts;

public sealed record ReplenishmentRequestSummaryDto(
    int Id,
    string LocationCode,
    string LocationName,
    RequestPriority Priority,
    RequestStatus Status,
    StockCheckStatus StockCheckStatus,
    int LineCount,
    string RequestedBy,
    DateTime CreatedAtUtc);
