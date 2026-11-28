namespace StockReplenishment.Api.Domain;

public sealed class ReplenishmentRequestLine
{
    private ReplenishmentRequestLine()
    {
    }

    internal ReplenishmentRequestLine(LineItem item)
    {
        ArticleNumber = item.ArticleNumber;
        Description = item.Description;
        RequestedQuantity = item.Quantity;
    }

    public int Id { get; private set; }

    public int ReplenishmentRequestId { get; private set; }

    public string ArticleNumber { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public decimal RequestedQuantity { get; private set; }

    public decimal? AvailableQuantity { get; private set; }

    public decimal? FulfilledQuantity { get; private set; }

    public bool IsFullyAvailable => AvailableQuantity >= RequestedQuantity;

    internal void SetAvailableQuantity(decimal? quantity) =>
        AvailableQuantity = quantity is null ? null : Math.Max(quantity.Value, 0);

    internal void SetFulfilledQuantity(decimal quantity) => FulfilledQuantity = quantity;
}
