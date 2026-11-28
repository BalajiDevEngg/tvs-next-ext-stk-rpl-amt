namespace StockReplenishment.Api.StockChecks;

public interface IStockCheckQueue
{
    void Enqueue(int requestId);

    IAsyncEnumerable<int> DequeueAllAsync(CancellationToken cancellationToken);
}
