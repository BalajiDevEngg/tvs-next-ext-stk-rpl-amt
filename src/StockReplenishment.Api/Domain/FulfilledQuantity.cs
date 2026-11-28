namespace StockReplenishment.Api.Domain;

public sealed record FulfilledQuantity
{
    public FulfilledQuantity(string articleNumber, decimal quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(articleNumber);

        ArticleNumber = articleNumber.Trim().ToUpperInvariant();
        Quantity = quantity;
    }

    public string ArticleNumber { get; }

    public decimal Quantity { get; }
}
