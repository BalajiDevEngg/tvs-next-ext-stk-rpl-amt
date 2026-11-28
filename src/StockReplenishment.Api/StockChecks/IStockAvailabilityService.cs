namespace StockReplenishment.Api.StockChecks;

public interface IStockAvailabilityService
{
    Task<IReadOnlyDictionary<string, decimal>> GetAvailableQuantitiesAsync(
        IReadOnlyCollection<string> articleNumbers,
        CancellationToken cancellationToken);
}
