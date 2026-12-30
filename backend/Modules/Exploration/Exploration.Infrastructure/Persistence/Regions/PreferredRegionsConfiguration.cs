using Exploration.Domain.Regions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.Regions;

internal static class PreferredRegionsConfiguration
{
    public static void ConfigurePreferredRegions(this ModelBuilder modelBuilder)
    {
        ConfigurePreferredRegions(modelBuilder.Entity<PreferredRegions>());
        ConfigurePreferredRegion(modelBuilder.Entity<PreferredRegion>());
    }

    private static void ConfigurePreferredRegions(EntityTypeBuilder<PreferredRegions> builder)
    {
        builder.HasIndex(regions => regions.TouristId).IsUnique();

        builder.HasMany(regions => regions.Regions)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(regions => regions.Regions).AutoInclude();

        // PostgreSQL's xmin changes with every update of the row. As a concurrency token it makes the second of two
        // simultaneous changes fail when it saves, so together they cannot break the limit, the unique names or the
        // ban on overlapping.
        builder.Property<uint>("xmin").IsRowVersion();
    }

    private static void ConfigurePreferredRegion(EntityTypeBuilder<PreferredRegion> builder)
    {
        builder.ToTable("Regions");
        builder.Property(region => region.Id).ValueGeneratedNever();

        builder.OwnsOne(region => region.Area, area =>
        {
            area.OwnsOne(a => a.Center);
            area.Navigation(a => a.Center).IsRequired();
        });
        builder.Navigation(region => region.Area).IsRequired();
    }
}
