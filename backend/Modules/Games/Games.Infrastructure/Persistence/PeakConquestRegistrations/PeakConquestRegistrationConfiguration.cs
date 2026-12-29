using Games.Domain.PeakConquestRegistrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.PeakConquestRegistrations;

internal static class PeakConquestRegistrationConfiguration
{
    public static void ConfigurePeakConquestRegistrations(this ModelBuilder modelBuilder)
    {
        ConfigurePeakConquestRegistration(modelBuilder.Entity<PeakConquestRegistration>());
    }

    private static void ConfigurePeakConquestRegistration(EntityTypeBuilder<PeakConquestRegistration> builder)
    {
        builder.Property(registration => registration.Status).HasConversion<string>().HasMaxLength(20);

        // A club has at most one active registration for a conquest. Two requests at the same moment both find none;
        // the database then refuses the second one. The index looks only at Status and not at the state of the
        // conquest, which is enough, because nobody can register for an archived conquest any more.
        // The status is stored as a string, so the filter compares it with the text 'Active'.
        builder.HasIndex(registration => new { registration.ConquestId, registration.ClubId })
            .IsUnique()
            .HasFilter("\"Status\" = 'Active'");
    }
}
