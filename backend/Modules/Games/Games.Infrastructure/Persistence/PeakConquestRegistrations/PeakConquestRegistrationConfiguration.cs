using Games.Domain.PeakConquestRegistrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.PeakConquestRegistrations;

internal static class PeakConquestRegistrationConfiguration
{
    public static void ConfigurePeakConquestRegistrations(this ModelBuilder modelBuilder)
    {
        ConfigurePeakConquestRegistration(modelBuilder.Entity<PeakConquestRegistration>());
        ConfigurePeakChallengeAttempt(modelBuilder.Entity<PeakChallengeAttempt>());
        ConfigurePeakChallengeParticipant(modelBuilder.Entity<PeakChallengeParticipant>());
    }

    private static void ConfigurePeakConquestRegistration(EntityTypeBuilder<PeakConquestRegistration> builder)
    {
        builder.Property(registration => registration.Status).HasConversion<string>().HasMaxLength(20);

        // A club has at most one active or completed registration for a conquest. Two requests at the same moment both
        // find none; the database then refuses the second one. The index looks only at Status and not at the state of
        // the conquest, which is enough, because nobody can register for an archived conquest any more.
        // The status is stored as a string, so the filter compares it with the texts 'Active' and 'Completed'.
        builder.HasIndex(registration => new { registration.ConquestId, registration.ClubId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('Active', 'Completed')");

        builder.HasMany(registration => registration.Attempts)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(registration => registration.Attempts).AutoInclude();

        // PostgreSQL's xmin changes with every update of the row. As a concurrency token it makes the second of two
        // simultaneous changes fail when it saves, so of a withdrawal and a solution only the first one stands. The
        // attempts are in their own tables, so every change of who takes part must also set LastChangedAt.
        builder.Property<uint>("xmin").IsRowVersion();
    }

    private static void ConfigurePeakChallengeAttempt(EntityTypeBuilder<PeakChallengeAttempt> builder)
    {
        builder.ToTable("PeakChallengeAttempts");
        builder.Property(attempt => attempt.Id).ValueGeneratedNever();

        builder.HasMany(attempt => attempt.Participants)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(attempt => attempt.Participants).AutoInclude();
    }

    private static void ConfigurePeakChallengeParticipant(EntityTypeBuilder<PeakChallengeParticipant> builder)
    {
        builder.ToTable("PeakChallengeParticipants");
        builder.Property(participant => participant.Id).ValueGeneratedNever();
    }
}
