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
    }
}
