using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Services;

public interface IStockLocationService
{
    Task<IReadOnlyList<StockLocationDto>> GetAllAsync(CancellationToken cancellationToken);
}
