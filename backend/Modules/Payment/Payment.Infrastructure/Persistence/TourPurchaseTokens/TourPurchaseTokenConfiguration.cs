using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Coupons;
using Payment.Domain.TourPurchaseTokens;

namespace Payment.Infrastructure.Persistence.TourPurchaseTokens;

internal static class TourPurchaseTokenConfiguration
{
    public static void ConfigureTourPurchaseTokens(this ModelBuilder modelBuilder)
    {
        ConfigureTourPurchaseToken(modelBuilder.Entity<TourPurchaseToken>());
    }

    private static void ConfigureTourPurchaseToken(EntityTypeBuilder<TourPurchaseToken> builder)
    {
        // A buyer owns a tour once; a refunded purchase no longer counts, so the tour can be bought again.
        builder.HasIndex(token => new { token.BuyerId, token.TourId })
            .IsUnique()
            .HasFilter("\"RefundedAt\" IS NULL");
        builder.Property(token => token.Name).HasMaxLength(200);
        builder.Property(token => token.CouponCode).HasMaxLength(Coupon.CodeLength);
        // PostgreSQL's xmin changes with every update of the row. As a concurrency token it makes the
        // second of two refunds of the same purchase fail when it saves, instead of paying twice.
        builder.Property<uint>("xmin").IsRowVersion();
    }
}
