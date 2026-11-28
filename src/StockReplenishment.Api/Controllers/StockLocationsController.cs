using Microsoft.AspNetCore.Mvc;
using StockReplenishment.Api.Services;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Controllers;

[ApiController]
[Route("api/stock-locations")]
[Produces("application/json")]
public sealed class StockLocationsController(IStockLocationService stockLocationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StockLocationDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<StockLocationDto>> GetAll(CancellationToken cancellationToken) =>
        stockLocationService.GetAllAsync(cancellationToken);
}
