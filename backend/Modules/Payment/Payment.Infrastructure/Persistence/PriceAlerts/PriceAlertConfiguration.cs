using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.PriceAlerts;

namespace Payment.Infrastructure.Persistence.PriceAlerts;

internal static class PriceAlertConfiguration
{
    public static void ConfigurePriceAlerts(this ModelBuilder modelBuilder)
    {
        ConfigurePriceAlert(modelBuilder.Entity<PriceAlert>());
    }

    private static void ConfigurePriceAlert(EntityTypeBuilder<PriceAlert> builder)
    {
        builder.HasIndex(alert => alert.UserId);
        builder.Property(alert => alert.ProductName).HasMaxLength(200);
        // PostgreSQL's xmin changes with every update of the row. As a concurrency token it makes a user's
        // change of the target price fail if the periodic job triggered the alert in the meantime.
        builder.Property<uint>("xmin").IsRowVersion();
    }
}
