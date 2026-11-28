using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Domain;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Data;

public static class DataSeeder
{
    private const int RequestCount = 35;

    private static readonly (string Code, string Name)[] Locations =
    [
        ("ASM-A-01", "Assembly Line A - Station 1"),
        ("ASM-A-02", "Assembly Line A - Station 2"),
        ("ASM-B-01", "Assembly Line B - Station 1"),
        ("WLD-01", "Welding Cell 1"),
        ("PNT-01", "Paint Shop - Booth 1"),
        ("PKG-01", "Packaging Line 1")
    ];

    private static readonly (string ArticleNumber, string Description)[] Articles =
    [
        ("BOLT-M8-30", "Hex bolt M8 x 30 mm, zinc plated"),
        ("NUT-M8", "Hex nut M8, zinc plated"),
        ("WASH-M8", "Flat washer M8"),
        ("CT-200", "Cable tie 200 mm, black"),
        ("GLV-NIT-L", "Nitrile gloves size L, box of 100"),
        ("TAPE-MSK-25", "Masking tape 25 mm"),
        ("WIRE-ER70-10", "MIG welding wire ER70S-6 1.0 mm, 15 kg spool"),
        ("OIL-HYD-46", "Hydraulic oil ISO VG 46, 20 L"),
        ("PNT-RAL5010", "Paint RAL 5010 gentian blue, 5 L"),
        ("BOX-400", "Corrugated box 400 x 300 x 200 mm"),
        ("LBL-100X50", "Thermal label 100 x 50 mm, roll"),
        ("FLT-AIR-01", "Compressed air filter element")
    ];

    private static readonly string[] Requesters = ["K. Murugan", "A. Kavitha", "R. Senthil Kumar", "P. Arumugam", "M. Meenakshi"];

    private static readonly string[] Reviewers = ["S. Lakshmi", "V. Saravanan", "G. Balaji"];

    private static readonly string[] RejectionReasons =
    [
        "Station still has stock for two shifts.",
        "Duplicate of an open request for the same station.",
        "Quantity exceeds the agreed station maximum."
    ];

    private enum SeedStage
    {
        Draft,
        AwaitingStockCheck,
        StockChecked,
        StockCheckFailed,
        Approved,
        Rejected,
        Fulfilled
    }

    public static async Task SeedAsync(ReplenishmentDbContext db, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (await db.StockLocations.AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(20261130);
        var locations = Locations.Select(location => new StockLocation(location.Code, location.Name)).ToList();
        var stages = Enum.GetValues<SeedStage>();

        var requests = Enumerable.Range(0, RequestCount)
            .Select(index => CreateRequest(
                stages[index % stages.Length],
                locations[random.Next(locations.Count)],
                nowUtc.AddHours(-(RequestCount - index) * 4),
                random))
            .ToList();

        db.StockLocations.AddRange(locations);
        db.ReplenishmentRequests.AddRange(requests);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ReplenishmentRequest CreateRequest(SeedStage stage, StockLocation location, DateTime createdAtUtc, Random random)
    {
        var priority = (RequestPriority)random.Next(3);
        var lines = Articles
            .OrderBy(_ => random.Next())
            .Take(random.Next(1, 5))
            .Select(article => new LineItem(article.ArticleNumber, article.Description, random.Next(1, 21) * 5))
            .ToList();

        var request = ReplenishmentRequest.CreateDraft(
            location,
            priority,
            Pick(Requesters, random),
            priority == RequestPriority.Urgent ? "Station runs out before the end of the shift." : null,
            lines,
            createdAtUtc);

        if (stage == SeedStage.Draft)
        {
            return request;
        }

        request.Submit(createdAtUtc.AddMinutes(5));

        switch (stage)
        {
            case SeedStage.AwaitingStockCheck:
                return request;
            case SeedStage.StockCheckFailed:
                request.FailStockCheck("The stock service is currently unavailable.", createdAtUtc.AddMinutes(6));
                return request;
        }

        var availability = stage == SeedStage.Fulfilled
            ? lines.ToDictionary(line => line.ArticleNumber, line => line.Quantity)
            : SimulateAvailability(lines, random);

        request.CompleteStockCheck(availability, createdAtUtc.AddMinutes(6));

        switch (stage)
        {
            case SeedStage.Approved:
                request.Approve(Pick(Reviewers, random), createdAtUtc.AddHours(1));
                break;
            case SeedStage.Rejected:
                request.Reject(Pick(Reviewers, random), Pick(RejectionReasons, random), createdAtUtc.AddHours(1));
                break;
            case SeedStage.Fulfilled:
                request.Approve(Pick(Reviewers, random), createdAtUtc.AddHours(1));
                request.Fulfill(lines.Select(line => new FulfilledQuantity(line.ArticleNumber, line.Quantity)).ToList(), createdAtUtc.AddHours(3));
                break;
        }

        return request;
    }

    private static Dictionary<string, decimal> SimulateAvailability(IEnumerable<LineItem> lines, Random random) =>
        lines.ToDictionary(
            line => line.ArticleNumber,
            line => random.Next(4) switch
            {
                0 => 0m,
                1 => Math.Floor(line.Quantity / 2),
                _ => line.Quantity + random.Next(0, 100)
            });

    private static string Pick(string[] values, Random random) => values[random.Next(values.Length)];
}
