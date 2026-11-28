using System.Globalization;
using StockReplenishment.Contracts;

namespace StockReplenishment.Web.Components.Shared;

public static class DisplayFormat
{
    private const string Empty = "-";

    public static string Date(DateTime? utc) =>
        utc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? Empty;

    public static string Quantity(decimal? quantity) =>
        quantity?.ToString("0.###", CultureInfo.InvariantCulture) ?? Empty;

    public static string StockCheck(StockCheckStatus status) => status switch
    {
        StockCheckStatus.NotStarted => "Not started",
        StockCheckStatus.Pending => "Checking",
        StockCheckStatus.Available => "Available",
        StockCheckStatus.PartiallyAvailable => "Partially available",
        StockCheckStatus.Unavailable => "Unavailable",
        StockCheckStatus.Failed => "Check failed",
        _ => status.ToString()
    };
}
