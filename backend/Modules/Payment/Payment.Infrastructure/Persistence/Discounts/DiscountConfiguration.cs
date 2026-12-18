using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Discounts;

namespace Payment.Infrastructure.Persistence.Discounts;

internal static class DiscountConfiguration
{
    public static void ConfigureDiscounts(this ModelBuilder modelBuilder)
    {
        ConfigureDiscount(modelBuilder.Entity<Discount>());
    }

    private static void ConfigureDiscount(EntityTypeBuilder<Discount> builder)
    {
        builder.HasIndex(discount => discount.OwnerId);

        builder.OwnsOne(discount => discount.Period, period =>
        {
            period.Property(p => p.StartsOn).HasColumnName("StartsOn");
            period.Property(p => p.EndsOn).HasColumnName("EndsOn");
        });
        builder.Navigation(discount => discount.Period).IsRequired();

        builder.OwnsMany(discount => discount.Products, products =>
        {
            products.ToJson();
        });
    }
}
