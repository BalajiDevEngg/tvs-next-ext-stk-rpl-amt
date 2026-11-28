using System.Text.Json.Serialization;

namespace StockReplenishment.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<StockCheckStatus>))]
public enum StockCheckStatus
{
    NotStarted,
    Pending,
    Available,
    PartiallyAvailable,
    Unavailable,
    Failed
}
