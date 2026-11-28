using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Data;

namespace StockReplenishment.Api.Tests;

internal sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public TestDatabase()
    {
        _connection.Open();

        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public ReplenishmentDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ReplenishmentDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
