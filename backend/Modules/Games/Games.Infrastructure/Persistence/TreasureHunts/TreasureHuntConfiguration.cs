using Games.Domain.TreasureHunts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.TreasureHunts;

internal static class TreasureHuntConfiguration
{
    public static void ConfigureTreasureHunts(this ModelBuilder modelBuilder)
    {
        ConfigureTreasureHunt(modelBuilder.Entity<TreasureHunt>());
    }

    private static void ConfigureTreasureHunt(EntityTypeBuilder<TreasureHunt> builder)
    {
        builder.Property(treasureHunt => treasureHunt.Name).HasMaxLength(60);
        builder.Property(treasureHunt => treasureHunt.Description).HasMaxLength(1000);
        builder.Property(treasureHunt => treasureHunt.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(treasureHunt => treasureHunt.StartLocation);

        builder.OwnsOne(treasureHunt => treasureHunt.Quiz, ConfigureHuntQuiz);
        builder.Navigation(treasureHunt => treasureHunt.Quiz).IsRequired();

        builder.OwnsMany(treasureHunt => treasureHunt.LocationChallenges, ConfigureHuntLocationChallenge);
    }

    private static void ConfigureHuntQuiz(OwnedNavigationBuilder<TreasureHunt, HuntQuiz> quiz)
    {
        quiz.ToJson("Quiz");

        quiz.OwnsOne(huntQuiz => huntQuiz.Questions, questions =>
        {
            questions.OwnsMany(quizQuestions => quizQuestions.Items, items => items.OwnsMany(question => question.Options));
        });
        quiz.Navigation(huntQuiz => huntQuiz.Questions).IsRequired();

        quiz.OwnsOne(huntQuiz => huntQuiz.Location, location =>
        {
            location.OwnsOne(quizLocation => quizLocation.Location);
            location.Navigation(quizLocation => quizLocation.Location).IsRequired();
        });
        quiz.Navigation(huntQuiz => huntQuiz.Location).IsRequired();
    }

    // The ordinal number of a location challenge is its position in the JSON array, so it has no column of its own.
    private static void ConfigureHuntLocationChallenge(OwnedNavigationBuilder<TreasureHunt, HuntLocationChallenge> challenge)
    {
        challenge.ToJson("LocationChallenges");

        challenge.OwnsOne(huntChallenge => huntChallenge.Layout, layout =>
        {
            layout.OwnsOne(hiddenPointLayout => hiddenPointLayout.StartLocation);
            layout.Navigation(hiddenPointLayout => hiddenPointLayout.StartLocation).IsRequired();
            layout.OwnsMany(hiddenPointLayout => hiddenPointLayout.HiddenPoints, hiddenPoints => hiddenPoints.OwnsOne(point => point.Location));
        });
        challenge.Navigation(huntChallenge => huntChallenge.Layout).IsRequired();
    }
}
