using StockReplenishment.Api.Domain;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Tests;

internal static class TestData
{
    public static readonly DateTime Now = new(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);

    public static StockLocation Location(string code = "ASM-A-01") => new(code, $"Station {code}");

    public static IReadOnlyCollection<LineItem> Lines() =>
    [
        new LineItem("BOLT-M8", "Hex bolt M8", 10),
        new LineItem("NUT-M8", "Hex nut M8", 20)
    ];

    public static RequestDraftDto Draft(int locationId) => new()
    {
        LocationId = locationId,
        Priority = RequestPriority.Urgent,
        RequestedBy = "K. Murugan",
        Lines =
        [
            new RequestLineDraftDto { ArticleNumber = "BOLT-M8", Description = "Hex bolt M8", Quantity = 10 },
            new RequestLineDraftDto { ArticleNumber = "NUT-M8", Description = "Hex nut M8", Quantity = 20 }
        ]
    };

    public static ReplenishmentRequest DraftRequest(StockLocation? location = null) =>
        ReplenishmentRequest.CreateDraft(location ?? Location(), RequestPriority.Normal, "K. Murugan", null, Lines(), Now);

    public static ReplenishmentRequest SubmittedRequest(StockLocation? location = null)
    {
        var request = DraftRequest(location);
        request.Submit(Now);
        return request;
    }

    public static ReplenishmentRequest CheckedRequest(StockLocation? location = null)
    {
        var request = SubmittedRequest(location);
        request.CompleteStockCheck(new Dictionary<string, decimal> { ["BOLT-M8"] = 50, ["NUT-M8"] = 50 }, Now);
        return request;
    }

    public static ReplenishmentRequest ApprovedRequest(StockLocation? location = null)
    {
        var request = CheckedRequest(location);
        request.Approve("S. Lakshmi", Now);
        return request;
    }

    public static TimeProvider FixedTimeProvider()
    {
        var timeProvider = Substitute.For<TimeProvider>();
        timeProvider.GetUtcNow().Returns(new DateTimeOffset(Now));
        return timeProvider;
    }
}
