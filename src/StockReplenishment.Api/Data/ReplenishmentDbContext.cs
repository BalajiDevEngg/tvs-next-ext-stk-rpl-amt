using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Domain;

namespace StockReplenishment.Api.Data;

public sealed class ReplenishmentDbContext(DbContextOptions<ReplenishmentDbContext> options) : DbContext(options)
{
    public DbSet<ReplenishmentRequest> ReplenishmentRequests => Set<ReplenishmentRequest>();

    public DbSet<ReplenishmentRequestLine> ReplenishmentRequestLines => Set<ReplenishmentRequestLine>();

    public DbSet<StockLocation> StockLocations => Set<StockLocation>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RenewConcurrencyTokens();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RenewConcurrencyTokens();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReplenishmentDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<decimal>().HavePrecision(18, 3);
    }

    private void RenewConcurrencyTokens()
    {
        var requestIdsWithChangedLines = ChangeTracker.Entries<ReplenishmentRequestLine>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(entry => entry.Entity.ReplenishmentRequestId)
            .ToHashSet();

        foreach (var entry in ChangeTracker.Entries<ReplenishmentRequest>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified
                || requestIdsWithChangedLines.Contains(entry.Entity.Id))
            {
                entry.Property(request => request.Version).CurrentValue = Guid.NewGuid();
            }
        }
    }
}
