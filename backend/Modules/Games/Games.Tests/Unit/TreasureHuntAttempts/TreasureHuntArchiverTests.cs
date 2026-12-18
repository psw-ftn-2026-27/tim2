using FluentAssertions;
using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntAttempts;

public class TreasureHuntArchiverTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

    private readonly TreasureHuntArchiver _archiver = new();

    private static TreasureHunt CreateRetiredTreasureHunt()
    {
        var treasureHunt = new TreasureHunt(
            "Blago Starog grada",
            "Pratite tragove kroz Stari grad.",
            150,
            new HuntQuiz(
                "Trg slobode",
                "Odgovorite na pitanje.",
                new QuizQuestions([new Question("Čiji spomenik stoji na trgu?", [new AnswerOption("Miletića", true), new AnswerOption("Zmaja", false)])]),
                new QuizLocation(new Location(45.2551, 19.8451), 50)),
            [
                new HuntLocationChallenge("Prvi izazov", new HiddenPointLayout(new Location(45.2550, 19.8600), [new HiddenPoint("/uploads/prva.jpg", new Location(45.2559, 19.8600))])),
                new HuntLocationChallenge("Drugi izazov", new HiddenPointLayout(new Location(45.2650, 19.8600), [new HiddenPoint("/uploads/druga.jpg", new Location(45.2659, 19.8600))]))
            ]);
        treasureHunt.Publish();
        treasureHunt.Retire();
        return treasureHunt;
    }

    [Fact]
    public void Treasure_hunt_with_an_attempt_in_progress_cannot_be_archived()
    {
        var treasureHunt = CreateRetiredTreasureHunt();
        List<TreasureHuntAttempt> attempts =
        [
            new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), Now.AddDays(-2)),
            new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), Now.AddHours(-1))
        ];

        var archiving = () => _archiver.EnsureCanBeArchived(treasureHunt, attempts, Now);

        archiving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Treasure_hunt_whose_attempts_are_all_past_their_deadline_can_be_archived()
    {
        var treasureHunt = CreateRetiredTreasureHunt();
        List<TreasureHuntAttempt> attempts =
        [
            new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), Now.AddDays(-2)),
            new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), Now.AddHours(-24))
        ];

        var archiving = () => _archiver.EnsureCanBeArchived(treasureHunt, attempts, Now);

        archiving.Should().NotThrow();
    }
}
