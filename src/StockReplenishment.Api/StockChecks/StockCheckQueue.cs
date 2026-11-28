using System.Threading.Channels;

namespace StockReplenishment.Api.StockChecks;

public sealed class StockCheckQueue : IStockCheckQueue
{
    private readonly Channel<int> _channel = Channel.CreateUnbounded<int>(new UnboundedChannelOptions
    {
        SingleReader = true
    });

    public void Enqueue(int requestId)
    {
        if (!_channel.Writer.TryWrite(requestId))
        {
            throw new InvalidOperationException("The stock check queue is no longer accepting work.");
        }
    }

    public IAsyncEnumerable<int> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
