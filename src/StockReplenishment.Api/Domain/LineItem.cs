namespace StockReplenishment.Api.Domain;

public sealed record LineItem
{
    public LineItem(string articleNumber, string description, decimal quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(articleNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        ArticleNumber = articleNumber.Trim().ToUpperInvariant();
        Description = description.Trim();
        Quantity = quantity;
    }

    public string ArticleNumber { get; }

    public string Description { get; }

    public decimal Quantity { get; }
}
