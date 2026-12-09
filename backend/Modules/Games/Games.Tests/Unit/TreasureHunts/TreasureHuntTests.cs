using FluentAssertions;
using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHunts;

public class TreasureHuntTests
{
    private const string ValidName = "Blago Starog grada";
    private const string ValidDescription = "Pratite tragove kroz Stari grad.";
    private const int ValidXp = 150;
    private static readonly Location QuizLocation = new(45.2551, 19.8451);

    private static HuntQuiz CreateQuiz(string name)
    {
        return new HuntQuiz(
            name,
            "Odgovorite na pitanja.",
            new QuizQuestions([new Question("Čiji spomenik stoji na trgu?", [new AnswerOption("Miletića", true), new AnswerOption("Zmaja", false)])]),
            new QuizLocation(QuizLocation, 50));
    }

    private static List<HuntLocationChallenge> CreateLocationChallenges(int count)
    {
        var challenges = new List<HuntLocationChallenge>();
        for (var number = 1; number <= count; number++)
        {
            var start = new Location(45.2551 + number * 0.01, 19.8451);
            var hiddenPoint = new HiddenPoint($"/uploads/tacka-{number}.jpg", new Location(start.Latitude + 0.0009, start.Longitude));
            challenges.Add(new HuntLocationChallenge($"Izazov {number}", new HiddenPointLayout(start, [hiddenPoint])));
        }
        return challenges;
    }

    private static TreasureHunt CreateTreasureHunt()
    {
        return new TreasureHunt(ValidName, ValidDescription, ValidXp, CreateQuiz("Trg slobode"), CreateLocationChallenges(2));
    }

    private static TreasureHunt CreateTreasureHuntIn(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHunt();
        if (status == TreasureHuntStatus.Draft)
        {
            return treasureHunt;
        }
        treasureHunt.Publish();
        if (status == TreasureHuntStatus.Published)
        {
            return treasureHunt;
        }
        treasureHunt.Retire();
        if (status == TreasureHuntStatus.Retired)
        {
            return treasureHunt;
        }
        treasureHunt.Archive();
        return treasureHunt;
    }

    [Fact]
    public void Treasure_hunt_starts_as_a_draft_with_its_location_challenges_in_the_given_order_and_starts_at_its_quiz_location()
    {
        var quiz = CreateQuiz("Trg slobode");
        var locationChallenges = CreateLocationChallenges(3);

        var treasureHunt = new TreasureHunt(ValidName, ValidDescription, ValidXp, quiz, locationChallenges);

        treasureHunt.Status.Should().Be(TreasureHuntStatus.Draft);
        treasureHunt.Quiz.Should().Be(quiz);
        treasureHunt.LocationChallenges.Should().Equal(locationChallenges);
        treasureHunt.StartLocation.Should().Be(QuizLocation);
    }

    [Fact]
    public void Treasure_hunt_with_one_location_challenge_cannot_be_created()
    {
        var creation = () => new TreasureHunt(ValidName, ValidDescription, ValidXp, CreateQuiz("Trg slobode"), CreateLocationChallenges(1));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Treasure_hunt_with_two_location_challenges_is_created()
    {
        var treasureHunt = new TreasureHunt(ValidName, ValidDescription, ValidXp, CreateQuiz("Trg slobode"), CreateLocationChallenges(2));

        treasureHunt.LocationChallenges.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901")]
    public void Treasure_hunt_with_a_name_outside_the_allowed_length_cannot_be_created(string name)
    {
        var creation = () => new TreasureHunt(name, ValidDescription, ValidXp, CreateQuiz("Trg slobode"), CreateLocationChallenges(2));

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \t\n ")]
    public void Treasure_hunt_with_an_empty_description_cannot_be_created(string description)
    {
        var creation = () => new TreasureHunt(ValidName, description, ValidXp, CreateQuiz("Trg slobode"), CreateLocationChallenges(2));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Treasure_hunt_with_a_description_longer_than_one_thousand_characters_cannot_be_created()
    {
        var creation = () => new TreasureHunt(ValidName, new string('a', 1001), ValidXp, CreateQuiz("Trg slobode"), CreateLocationChallenges(2));

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void Treasure_hunt_with_xp_outside_the_allowed_range_cannot_be_created(int xp)
    {
        var creation = () => new TreasureHunt(ValidName, ValidDescription, xp, CreateQuiz("Trg slobode"), CreateLocationChallenges(2));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Treasure_hunt_with_all_upper_bounds_is_created()
    {
        var treasureHunt = new TreasureHunt(new string('a', 60), new string('a', 1000), 1000, CreateQuiz("Trg slobode"), CreateLocationChallenges(2));

        treasureHunt.Status.Should().Be(TreasureHuntStatus.Draft);
    }

    [Fact]
    public void Draft_treasure_hunt_is_changed_and_its_data_and_all_challenges_are_replaced()
    {
        var treasureHunt = CreateTreasureHunt();
        var newQuiz = CreateQuiz("Gradska kuća");
        var newLocationChallenges = CreateLocationChallenges(3);

        treasureHunt.Update("Tragovima Dunava", "Nov opis potrage.", 300, newQuiz, newLocationChallenges);

        treasureHunt.Name.Should().Be("Tragovima Dunava");
        treasureHunt.Description.Should().Be("Nov opis potrage.");
        treasureHunt.Xp.Should().Be(300);
        treasureHunt.Quiz.Should().Be(newQuiz);
        treasureHunt.LocationChallenges.Should().Equal(newLocationChallenges);
    }

    [Fact]
    public void Draft_treasure_hunt_cannot_be_changed_to_one_location_challenge_and_stays_the_same()
    {
        var treasureHunt = CreateTreasureHunt();
        var locationChallenges = treasureHunt.LocationChallenges.ToList();

        var update = () => treasureHunt.Update(ValidName, ValidDescription, ValidXp, CreateQuiz("Trg slobode"), CreateLocationChallenges(1));

        update.Should().Throw<DomainException>();
        treasureHunt.LocationChallenges.Should().Equal(locationChallenges);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Retired)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Treasure_hunt_that_is_not_a_draft_cannot_be_changed_and_stays_the_same(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);
        var quiz = treasureHunt.Quiz;
        var locationChallenges = treasureHunt.LocationChallenges.ToList();

        var update = () => treasureHunt.Update("Tragovima Dunava", "Nov opis potrage.", 300, CreateQuiz("Gradska kuća"), CreateLocationChallenges(3));

        update.Should().Throw<DomainException>();
        treasureHunt.Name.Should().Be(ValidName);
        treasureHunt.Description.Should().Be(ValidDescription);
        treasureHunt.Xp.Should().Be(ValidXp);
        treasureHunt.Quiz.Should().Be(quiz);
        treasureHunt.LocationChallenges.Should().Equal(locationChallenges);
        treasureHunt.Status.Should().Be(status);
    }

    [Fact]
    public void Draft_treasure_hunt_is_published()
    {
        var treasureHunt = CreateTreasureHuntIn(TreasureHuntStatus.Draft);

        treasureHunt.Publish();

        treasureHunt.Status.Should().Be(TreasureHuntStatus.Published);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Retired)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Treasure_hunt_that_is_not_a_draft_cannot_be_published_and_keeps_its_state(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);

        var publishing = () => treasureHunt.Publish();

        publishing.Should().Throw<DomainException>();
        treasureHunt.Status.Should().Be(status);
    }

    [Fact]
    public void Published_treasure_hunt_is_retired()
    {
        var treasureHunt = CreateTreasureHuntIn(TreasureHuntStatus.Published);

        treasureHunt.Retire();

        treasureHunt.Status.Should().Be(TreasureHuntStatus.Retired);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Draft)]
    [InlineData(TreasureHuntStatus.Retired)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Treasure_hunt_that_is_not_published_cannot_be_retired_and_keeps_its_state(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);

        var retiring = () => treasureHunt.Retire();

        retiring.Should().Throw<DomainException>();
        treasureHunt.Status.Should().Be(status);
    }

    [Fact]
    public void Retired_treasure_hunt_is_archived()
    {
        var treasureHunt = CreateTreasureHuntIn(TreasureHuntStatus.Retired);

        treasureHunt.Archive();

        treasureHunt.Status.Should().Be(TreasureHuntStatus.Archived);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Draft)]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Treasure_hunt_that_is_not_retired_cannot_be_archived_and_keeps_its_state(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);

        var archiving = () => treasureHunt.Archive();

        archiving.Should().Throw<DomainException>();
        treasureHunt.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Draft)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Draft_or_archived_treasure_hunt_can_be_deleted(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);

        var deletion = () => treasureHunt.EnsureCanBeDeleted();

        deletion.Should().NotThrow();
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Retired)]
    public void Published_or_retired_treasure_hunt_cannot_be_deleted(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);

        var deletion = () => treasureHunt.EnsureCanBeDeleted();

        deletion.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Draft)]
    [InlineData(TreasureHuntStatus.Retired)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Treasure_hunt_that_is_not_published_cannot_be_started(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);

        var start = () => treasureHunt.EnsureCanBeStartedFrom(QuizLocation);

        start.Should().Throw<DomainException>();
    }

    // The quiz range is 50 m, and 0.0005 degrees of latitude is about 56 m.
    [Fact]
    public void Treasure_hunt_cannot_be_started_from_outside_the_quiz_range()
    {
        var treasureHunt = CreateTreasureHuntIn(TreasureHuntStatus.Published);

        var start = () => treasureHunt.EnsureCanBeStartedFrom(new Location(QuizLocation.Latitude + 0.0005, QuizLocation.Longitude));

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_treasure_hunt_can_be_started_from_inside_the_quiz_range()
    {
        var treasureHunt = CreateTreasureHuntIn(TreasureHuntStatus.Published);

        var start = () => treasureHunt.EnsureCanBeStartedFrom(new Location(QuizLocation.Latitude + 0.0004, QuizLocation.Longitude));

        start.Should().NotThrow();
    }

    [Fact]
    public void Draft_treasure_hunt_has_no_leaderboard_available()
    {
        var treasureHunt = CreateTreasureHuntIn(TreasureHuntStatus.Draft);

        var isAvailable = treasureHunt.IsLeaderboardAvailable();

        isAvailable.Should().BeFalse();
    }

    [Theory]
    [InlineData(TreasureHuntStatus.Published)]
    [InlineData(TreasureHuntStatus.Retired)]
    [InlineData(TreasureHuntStatus.Archived)]
    public void Treasure_hunt_that_is_not_a_draft_has_its_leaderboard_available(TreasureHuntStatus status)
    {
        var treasureHunt = CreateTreasureHuntIn(status);

        var isAvailable = treasureHunt.IsLeaderboardAvailable();

        isAvailable.Should().BeTrue();
    }
}
