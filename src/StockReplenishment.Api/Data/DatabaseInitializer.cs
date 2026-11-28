namespace StockReplenishment.Api.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReplenishmentDbContext>();
        var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();

        await db.Database.EnsureCreatedAsync(cancellationToken);
        await DataSeeder.SeedAsync(db, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }
}
