using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockReplenishment.Api.Domain;

namespace StockReplenishment.Api.Data.Configurations;

public sealed class ReplenishmentRequestLineConfiguration : IEntityTypeConfiguration<ReplenishmentRequestLine>
{
    public void Configure(EntityTypeBuilder<ReplenishmentRequestLine> builder)
    {
        builder.Property(line => line.ArticleNumber).HasMaxLength(40);
        builder.Property(line => line.Description).HasMaxLength(200);

        builder.HasIndex(line => new { line.ReplenishmentRequestId, line.ArticleNumber }).IsUnique();
    }
}
