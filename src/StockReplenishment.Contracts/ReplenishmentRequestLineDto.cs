namespace StockReplenishment.Contracts;

public sealed record ReplenishmentRequestLineDto(
    int Id,
    string ArticleNumber,
    string Description,
    decimal RequestedQuantity,
    decimal? AvailableQuantity,
    decimal? FulfilledQuantity);
