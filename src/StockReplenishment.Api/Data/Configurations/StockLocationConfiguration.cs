using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockReplenishment.Api.Domain;

namespace StockReplenishment.Api.Data.Configurations;

public sealed class StockLocationConfiguration : IEntityTypeConfiguration<StockLocation>
{
    public void Configure(EntityTypeBuilder<StockLocation> builder)
    {
        builder.Property(location => location.Code).HasMaxLength(20);
        builder.Property(location => location.Name).HasMaxLength(100);

        builder.HasIndex(location => location.Code).IsUnique();
    }
}
