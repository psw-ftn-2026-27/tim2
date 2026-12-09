using FluentAssertions;
using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHuntBadges;
using Games.Domain.TreasureHunts;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntBadges;

public class TreasureHuntBadgeAwarderTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
    // One thousandth of a degree of latitude is about 111 m, so each hidden point is about 100 m north of its start.
    private static readonly Location FirstStart = new(45.2550, 19.8600);
    private static readonly Location FirstPoint = new(45.2559, 19.8600);
    private static readonly Location SecondStart = new(45.2650, 19.8600);
    private static readonly Location SecondPoint = new(45.2659, 19.8600);

    private readonly TreasureHuntBadgeAwarder _awarder = new();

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
                new HuntLocationChallenge("Prvi izazov", new HiddenPointLayout(FirstStart, [new HiddenPoint("/uploads/prva.jpg", FirstPoint)])),
                new HuntLocationChallenge("Drugi izazov", new HiddenPointLayout(SecondStart, [new HiddenPoint("/uploads/druga.jpg", SecondPoint)]))
            ]);
        treasureHunt.Publish();
        treasureHunt.Retire();
        return treasureHunt;
    }

    // The last challenge is solved at the completion, so the attempt lasts from the start to the completion.
    private static TreasureHuntAttempt CreateCompletedAttempt(TreasureHunt treasureHunt, DateTime startedAt, DateTime completedAt)
    {
        var attempt = new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), startedAt);
        attempt.AnswerQuizQuestion(0, true, 1, startedAt.AddMinutes(1));
        attempt.ActivateLocationChallenge(treasureHunt.LocationChallenges, FirstStart, 20, startedAt.AddMinutes(2));
        attempt.DiscoverPoints(treasureHunt.LocationChallenges, FirstPoint, treasureHunt.Xp, startedAt.AddMinutes(3));
        attempt.ActivateLocationChallenge(treasureHunt.LocationChallenges, SecondStart, 20, startedAt.AddMinutes(4));
        attempt.DiscoverPoints(treasureHunt.LocationChallenges, SecondPoint, treasureHunt.Xp, completedAt);
        return attempt;
    }

    private static TreasureHuntAttempt CreateAbandonedAttempt(TreasureHunt treasureHunt)
    {
        var attempt = new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), Now.AddDays(-3));
        attempt.Abandon(Now.AddDays(-3).AddMinutes(10));
        return attempt;
    }

    [Fact]
    public void Player_with_the_shorter_duration_gets_the_better_place_even_when_completing_later()
    {
        var treasureHunt = CreateRetiredTreasureHunt();
        var slowerButEarlier = CreateCompletedAttempt(treasureHunt, Now.AddDays(-5), Now.AddDays(-5).AddMinutes(60));
        var fasterButLater = CreateCompletedAttempt(treasureHunt, Now.AddDays(-2), Now.AddDays(-2).AddMinutes(30));

        var badges = _awarder.Award(treasureHunt, [slowerButEarlier, fasterButLater], Now);

        badges.Select(badge => (badge.PlayerId, badge.Place.Value)).Should().Equal(
            (fasterButLater.PlayerId, 1),
            (slowerButEarlier.PlayerId, 2));
    }

    [Fact]
    public void With_the_same_duration_the_player_who_completed_earlier_gets_the_better_place()
    {
        var treasureHunt = CreateRetiredTreasureHunt();
        var later = CreateCompletedAttempt(treasureHunt, Now.AddDays(-2), Now.AddDays(-2).AddMinutes(45));
        var earlier = CreateCompletedAttempt(treasureHunt, Now.AddDays(-4), Now.AddDays(-4).AddMinutes(45));

        var badges = _awarder.Award(treasureHunt, [later, earlier], Now);

        badges.Select(badge => (badge.PlayerId, badge.Place.Value)).Should().Equal(
            (earlier.PlayerId, 1),
            (later.PlayerId, 2));
    }

    [Fact]
    public void Of_five_completed_attempts_exactly_the_three_fastest_players_get_badges_for_the_first_three_places()
    {
        var treasureHunt = CreateRetiredTreasureHunt();
        var fiftyMinutes = CreateCompletedAttempt(treasureHunt, Now.AddDays(-6), Now.AddDays(-6).AddMinutes(50));
        var twentyMinutes = CreateCompletedAttempt(treasureHunt, Now.AddDays(-5), Now.AddDays(-5).AddMinutes(20));
        var seventyMinutes = CreateCompletedAttempt(treasureHunt, Now.AddDays(-4), Now.AddDays(-4).AddMinutes(70));
        var fortyMinutes = CreateCompletedAttempt(treasureHunt, Now.AddDays(-3), Now.AddDays(-3).AddMinutes(40));
        var sixtyMinutes = CreateCompletedAttempt(treasureHunt, Now.AddDays(-2), Now.AddDays(-2).AddMinutes(60));

        var badges = _awarder.Award(treasureHunt, [fiftyMinutes, twentyMinutes, seventyMinutes, fortyMinutes, sixtyMinutes], Now);

        badges.Select(badge => (badge.PlayerId, badge.Place.Value)).Should().Equal(
            (twentyMinutes.PlayerId, 1),
            (fortyMinutes.PlayerId, 2),
            (fiftyMinutes.PlayerId, 3));
        badges.Should().AllSatisfy(badge =>
        {
            badge.TreasureHuntId.Should().Be(treasureHunt.Id);
            badge.TreasureHuntName.Should().Be(treasureHunt.Name);
            badge.AwardedAt.Should().Be(Now);
        });
    }

    [Fact]
    public void Only_the_two_players_who_completed_get_badges_for_the_first_two_places()
    {
        var treasureHunt = CreateRetiredTreasureHunt();
        var thirtyMinutes = CreateCompletedAttempt(treasureHunt, Now.AddDays(-4), Now.AddDays(-4).AddMinutes(30));
        var twentyMinutes = CreateCompletedAttempt(treasureHunt, Now.AddDays(-3), Now.AddDays(-3).AddMinutes(20));
        var inProgress = new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), Now.AddHours(-1));
        var abandoned = CreateAbandonedAttempt(treasureHunt);

        var badges = _awarder.Award(treasureHunt, [thirtyMinutes, inProgress, twentyMinutes, abandoned], Now);

        badges.Select(badge => (badge.PlayerId, badge.Place.Value)).Should().Equal(
            (twentyMinutes.PlayerId, 1),
            (thirtyMinutes.PlayerId, 2));
    }

    [Fact]
    public void Treasure_hunt_without_a_completed_attempt_gives_no_badge()
    {
        var treasureHunt = CreateRetiredTreasureHunt();
        var inProgress = new TreasureHuntAttempt(treasureHunt.Id, Guid.NewGuid(), Now.AddHours(-1));
        var abandoned = CreateAbandonedAttempt(treasureHunt);

        var badges = _awarder.Award(treasureHunt, [inProgress, abandoned], Now);

        badges.Should().BeEmpty();
    }
}
