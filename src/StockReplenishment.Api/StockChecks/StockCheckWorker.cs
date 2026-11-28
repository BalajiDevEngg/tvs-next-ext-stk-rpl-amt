using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StockReplenishment.Api.Data;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.StockChecks;

public sealed class StockCheckWorker(
    IStockCheckQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<StockCheckOptions> options,
    ILogger<StockCheckWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await EnqueuePendingChecksAsync(stoppingToken);

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = options.Value.MaxConcurrency,
            CancellationToken = stoppingToken
        };

        try
        {
            await Parallel.ForEachAsync(queue.DequeueAllAsync(stoppingToken), parallelOptions, ProcessAsync);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Stock check worker is stopping.");
        }
    }

    private async Task EnqueuePendingChecksAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReplenishmentDbContext>();

        var pendingRequestIds = await db.ReplenishmentRequests
            .Where(request => request.StockCheckStatus == StockCheckStatus.Pending)
            .Select(request => request.Id)
            .ToListAsync(cancellationToken);

        foreach (var requestId in pendingRequestIds)
        {
            queue.Enqueue(requestId);
        }
    }

    private async ValueTask ProcessAsync(int requestId, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processor = scope.ServiceProvider.GetRequiredService<StockCheckProcessor>();
            await processor.ProcessAsync(requestId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Unexpected error while processing the stock check for request {RequestId}.", requestId);
        }
    }
}
