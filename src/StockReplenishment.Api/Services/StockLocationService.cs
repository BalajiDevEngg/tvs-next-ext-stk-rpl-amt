using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Data;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Services;

public sealed class StockLocationService(ReplenishmentDbContext db) : IStockLocationService
{
    public async Task<IReadOnlyList<StockLocationDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.StockLocations
            .AsNoTracking()
            .OrderBy(location => location.Code)
            .Select(location => new StockLocationDto(location.Id, location.Code, location.Name))
            .ToListAsync(cancellationToken);
}
