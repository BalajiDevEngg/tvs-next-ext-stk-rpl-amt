using Microsoft.Extensions.Options;

namespace StockReplenishment.Api.StockChecks;

public sealed class SimulatedStockAvailabilityService(
    IOptions<StockCheckOptions> options,
    TimeProvider timeProvider) : IStockAvailabilityService
{
    public async Task<IReadOnlyDictionary<string, decimal>> GetAvailableQuantitiesAsync(
        IReadOnlyCollection<string> articleNumbers,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var delay = TimeSpan.FromMilliseconds(Random.Shared.NextDouble()
            * (settings.MaximumDelay - settings.MinimumDelay).TotalMilliseconds
            + settings.MinimumDelay.TotalMilliseconds);

        await Task.Delay(delay, timeProvider, cancellationToken);

        if (Random.Shared.NextDouble() < settings.FailureRate)
        {
            throw new StockServiceUnavailableException("The stock service returned an error response.");
        }

        return articleNumbers
            .Distinct()
            .ToDictionary(articleNumber => articleNumber, _ => SimulateStockLevel());
    }

    private static decimal SimulateStockLevel() =>
        Random.Shared.Next(5) == 0 ? 0 : Random.Shared.Next(1, 150);
}
