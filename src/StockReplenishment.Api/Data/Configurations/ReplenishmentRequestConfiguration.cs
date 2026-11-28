using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockReplenishment.Api.Domain;

namespace StockReplenishment.Api.Data.Configurations;

public sealed class ReplenishmentRequestConfiguration : IEntityTypeConfiguration<ReplenishmentRequest>
{
    private const int StatusLength = 20;

    public void Configure(EntityTypeBuilder<ReplenishmentRequest> builder)
    {
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(StatusLength);
        builder.Property(request => request.Priority).HasConversion<string>().HasMaxLength(StatusLength);
        builder.Property(request => request.StockCheckStatus).HasConversion<string>().HasMaxLength(StatusLength);

        builder.Property(request => request.RequestedBy).HasMaxLength(100);
        builder.Property(request => request.Notes).HasMaxLength(500);
        builder.Property(request => request.ReviewedBy).HasMaxLength(100);
        builder.Property(request => request.RejectionReason).HasMaxLength(500);
        builder.Property(request => request.StockCheckError).HasMaxLength(500);
        builder.Property(request => request.Version).IsConcurrencyToken();

        builder.HasOne(request => request.Location)
            .WithMany()
            .HasForeignKey(request => request.LocationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(request => request.Lines)
            .WithOne()
            .HasForeignKey(line => line.ReplenishmentRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(request => new { request.Status, request.Priority });
        builder.HasIndex(request => request.StockCheckStatus);
        builder.HasIndex(request => request.CreatedAtUtc);
    }
}
