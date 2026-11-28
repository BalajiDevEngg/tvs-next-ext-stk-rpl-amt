using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Contracts;

public sealed class ReplenishmentRequestQuery
{
    public const int MaxPageSize = 100;

    [EnumDataType(typeof(RequestStatus))]
    public RequestStatus? Status { get; set; }

    [EnumDataType(typeof(RequestPriority))]
    public RequestPriority? Priority { get; set; }

    [Range(1, int.MaxValue)]
    public int? LocationId { get; set; }

    [Range(1, 100_000)]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = 20;
}
