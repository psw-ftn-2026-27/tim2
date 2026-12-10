using Games.Domain.TreasureHuntBadges;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.TreasureHuntBadges;

internal static class TreasureHuntBadgeConfiguration
{
    public static void ConfigureTreasureHuntBadges(this ModelBuilder modelBuilder)
    {
        ConfigureTreasureHuntBadge(modelBuilder.Entity<TreasureHuntBadge>());
    }

    // The treasure hunt is referenced by ID only, without a foreign key, so deleting it keeps its badges.
    private static void ConfigureTreasureHuntBadge(EntityTypeBuilder<TreasureHuntBadge> builder)
    {
        builder.Property(badge => badge.TreasureHuntName).HasMaxLength(60);
        builder.Property(badge => badge.Name).HasMaxLength(80);

        builder.OwnsOne(badge => badge.Place);
        builder.Navigation(badge => badge.Place).IsRequired();

        // A second award for the same treasure hunt would give the same players again, so this index rejects it.
        // EF Core cannot index a column of the aggregate together with a column of an owned type, so the place has none.
        builder.HasIndex(badge => new { badge.TreasureHuntId, badge.PlayerId }).IsUnique();
    }
}
