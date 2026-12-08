using Games.Domain.TreasureHuntAttempts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.TreasureHuntAttempts;

internal static class TreasureHuntAttemptConfiguration
{
    public static void ConfigureTreasureHuntAttempts(this ModelBuilder modelBuilder)
    {
        ConfigureTreasureHuntAttempt(modelBuilder.Entity<TreasureHuntAttempt>());
    }

    private static void ConfigureTreasureHuntAttempt(EntityTypeBuilder<TreasureHuntAttempt> builder)
    {
        builder.Property(attempt => attempt.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(attempt => attempt.AbandonReason).HasConversion<string>().HasMaxLength(20);

        // A player has at most one attempt in progress and at most one completed attempt per treasure hunt, even when
        // two starts arrive at the same time. The status is stored as a string, so each filter compares it with text.
        // The two indexes cover the same columns, so each one is named.
        builder.HasIndex(attempt => new { attempt.TreasureHuntId, attempt.PlayerId }, "IX_TreasureHuntAttempts_InProgress")
            .IsUnique()
            .HasFilter("\"Status\" = 'InProgress'");
        builder.HasIndex(attempt => new { attempt.TreasureHuntId, attempt.PlayerId }, "IX_TreasureHuntAttempts_Completed")
            .IsUnique()
            .HasFilter("\"Status\" = 'Completed'");

        builder.OwnsMany(attempt => attempt.SolvedChallenges, solvedChallenges => solvedChallenges.ToJson());

        builder.OwnsOne(attempt => attempt.QuizProgress, quizProgress =>
        {
            quizProgress.ToJson();
            quizProgress.OwnsOne(progress => progress.Result);
        });
        builder.Navigation(attempt => attempt.QuizProgress).IsRequired();

        builder.OwnsOne(attempt => attempt.LocationChallengeProgress, progress => progress.ToJson());
        builder.Navigation(attempt => attempt.LocationChallengeProgress).IsRequired();
    }
}
