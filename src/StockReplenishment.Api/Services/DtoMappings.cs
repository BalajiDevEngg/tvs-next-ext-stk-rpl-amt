using StockReplenishment.Api.Domain;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Services;

public static class DtoMappings
{
    public static ReplenishmentRequestDto ToDto(this ReplenishmentRequest request) => new(
        request.Id,
        request.Location.ToDto(),
        request.Priority,
        request.Status,
        request.RequestedBy,
        request.Notes,
        request.CreatedAtUtc,
        request.SubmittedAtUtc,
        request.ReviewedBy,
        request.ReviewedAtUtc,
        request.RejectionReason,
        request.FulfilledAtUtc,
        request.StockCheckStatus,
        request.StockCheckCompletedAtUtc,
        request.StockCheckError,
        request.Lines.OrderBy(line => line.Id).Select(ToDto).ToList());

    public static ReplenishmentRequestLineDto ToDto(this ReplenishmentRequestLine line) => new(
        line.Id,
        line.ArticleNumber,
        line.Description,
        line.RequestedQuantity,
        line.AvailableQuantity,
        line.FulfilledQuantity);

    public static StockLocationDto ToDto(this StockLocation location) => new(location.Id, location.Code, location.Name);
}
