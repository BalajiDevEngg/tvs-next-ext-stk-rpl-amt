using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StockReplenishment.Api.Data;
using StockReplenishment.Api.Domain;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.StockChecks;

public sealed class StockCheckProcessor(
    ReplenishmentDbContext db,
    IStockAvailabilityService stockAvailabilityService,
    TimeProvider timeProvider,
    IOptions<StockCheckOptions> options,
    ILogger<StockCheckProcessor> logger)
{
    private const int MaxSaveAttempts = 3;

    public async Task ProcessAsync(int requestId, CancellationToken cancellationToken)
    {
        var articleNumbers = await db.ReplenishmentRequests
            .Where(request => request.Id == requestId && request.StockCheckStatus == StockCheckStatus.Pending)
            .SelectMany(request => request.Lines.Select(line => line.ArticleNumber))
            .ToListAsync(cancellationToken);

        if (articleNumbers.Count == 0)
        {
            return;
        }

        var outcome = await CheckAvailabilityAsync(requestId, articleNumbers, cancellationToken);
        await SaveOutcomeAsync(requestId, outcome, cancellationToken);
    }

    private async Task<StockCheckOutcome> CheckAvailabilityAsync(
        int requestId,
        IReadOnlyCollection<string> articleNumbers,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.Timeout);

        try
        {
            var quantities = await stockAvailabilityService.GetAvailableQuantitiesAsync(articleNumbers, timeout.Token);
            return StockCheckOutcome.Success(quantities);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Stock check for request {RequestId} timed out.", requestId);
            return StockCheckOutcome.Failure("The stock service did not respond in time.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Stock check for request {RequestId} failed.", requestId);
            return StockCheckOutcome.Failure("The stock service is currently unavailable.");
        }
    }

    private async Task SaveOutcomeAsync(int requestId, StockCheckOutcome outcome, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var request = await db.ReplenishmentRequests
                .Include(r => r.Lines)
                .SingleOrDefaultAsync(r => r.Id == requestId, cancellationToken);

            if (request is not { StockCheckStatus: StockCheckStatus.Pending })
            {
                return;
            }

            outcome.ApplyTo(request, timeProvider.GetUtcNow().UtcDateTime);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxSaveAttempts)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    private sealed record StockCheckOutcome(IReadOnlyDictionary<string, decimal>? AvailableQuantities, string? Error)
    {
        public static StockCheckOutcome Success(IReadOnlyDictionary<string, decimal> quantities) => new(quantities, null);

        public static StockCheckOutcome Failure(string error) => new(null, error);

        public void ApplyTo(ReplenishmentRequest request, DateTime nowUtc)
        {
            if (AvailableQuantities is not null)
            {
                request.CompleteStockCheck(AvailableQuantities, nowUtc);
            }
            else
            {
                request.FailStockCheck(Error ?? "The stock check failed.", nowUtc);
            }
        }
    }
}
