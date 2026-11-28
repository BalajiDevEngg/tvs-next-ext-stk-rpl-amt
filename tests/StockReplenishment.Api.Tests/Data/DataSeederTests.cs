using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Data;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Tests.Data;

[TestFixture]
public sealed class DataSeederTests
{
    [Test]
    public async Task SeedAsync_EmptyDatabase_SeedsEveryStatusOnce()
    {
        using var database = new TestDatabase();
        await using var db = database.CreateContext();

        await DataSeeder.SeedAsync(db, TestData.Now);
        await DataSeeder.SeedAsync(db, TestData.Now);

        var statuses = await db.ReplenishmentRequests.Select(r => r.Status).Distinct().ToListAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await db.StockLocations.CountAsync(), Is.EqualTo(6));
            Assert.That(await db.ReplenishmentRequests.CountAsync(), Is.EqualTo(35));
            Assert.That(statuses, Is.EquivalentTo(Enum.GetValues<RequestStatus>()));
        }
    }
}
