using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Games.Domain.TimeWindows;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.SocialChallenges;

public class SocialChallengeTests
{
    private const string ValidName = "Jutarnje trčanje";
    private const int ValidRequiredParticipants = 5;
    private const int ValidRangeInMeters = 200;
    private const int ValidXp = 50;
    private const string ValidCompletionMessage = "Bravo!";
    private static readonly TimeOnly ValidStart = new(7, 0);
    private static readonly TimeSpan ValidDuration = TimeSpan.FromHours(1);
    private static readonly Location ValidLocation = new(45.2551, 19.8451);

    private static SocialChallenge CreateChallenge() =>
        new(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

    private static SocialChallenge CreateChallengeIn(SocialChallengeStatus status)
    {
        var challenge = CreateChallenge();
        if (status == SocialChallengeStatus.Draft)
        {
            return challenge;
        }
        challenge.Publish();
        if (status == SocialChallengeStatus.Published)
        {
            return challenge;
        }
        challenge.Retire();
        if (status == SocialChallengeStatus.Retired)
        {
            return challenge;
        }
        challenge.Archive();
        return challenge;
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    [InlineData("   \t\n  ")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901")]
    public void Challenge_rejects_a_name_outside_the_allowed_length(string name)
    {
        var creation = () => new SocialChallenge(name, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(101)]
    public void Challenge_rejects_a_number_of_participants_outside_the_allowed_range(int requiredParticipants)
    {
        var creation = () => new SocialChallenge(ValidName, ValidStart, ValidDuration, requiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(9)]
    [InlineData(1001)]
    public void Challenge_rejects_a_range_outside_the_allowed_meters(int rangeInMeters)
    {
        var creation = () => new SocialChallenge(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, rangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void Challenge_rejects_xp_outside_the_allowed_range(int xp)
    {
        var creation = () => new SocialChallenge(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, xp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \t\n ")]
    public void Challenge_rejects_an_empty_completion_message(string completionMessage)
    {
        var creation = () => new SocialChallenge(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, completionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_rejects_a_completion_message_longer_than_two_hundred_characters()
    {
        var completionMessage = new string('a', 201);

        var creation = () => new SocialChallenge(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, completionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_with_all_lower_bounds_starts_as_a_draft()
    {
        var challenge = new SocialChallenge("abc", ValidStart, ValidDuration, 2, false, 10, 1, "a", ValidLocation);

        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
    }

    [Fact]
    public void Challenge_that_offers_a_traitor_game_cannot_be_created_with_three_required_participants()
    {
        var creation = () => new SocialChallenge(ValidName, ValidStart, ValidDuration, 3, offersTraitor: true, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_that_offers_a_traitor_game_with_four_required_participants_starts_as_a_draft()
    {
        var challenge = new SocialChallenge(ValidName, ValidStart, ValidDuration, 4, offersTraitor: true, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
        challenge.OffersTraitor.Should().BeTrue();
    }

    [Fact]
    public void Draft_challenge_cannot_be_changed_to_offer_a_traitor_game_with_three_required_participants()
    {
        var challenge = CreateChallenge();

        var update = () => challenge.Update(ValidName, ValidStart, ValidDuration, 3, offersTraitor: true, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_with_all_upper_bounds_starts_as_a_draft()
    {
        var challenge = new SocialChallenge(new string('a', 60), ValidStart, ValidDuration, 100, false, 1000, 1000, new string('a', 200), ValidLocation);

        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
    }

    [Fact]
    public void Challenge_keeps_its_name_and_completion_message_without_surrounding_whitespace()
    {
        var challenge = new SocialChallenge("  \tJutarnje trčanje\n ", ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, " \nBravo!\t ", ValidLocation);

        challenge.Name.Should().Be("Jutarnje trčanje");
        challenge.CompletionMessage.Should().Be("Bravo!");
    }

    [Theory]
    [InlineData("ab", 5, 200, 50, "Bravo!")]
    [InlineData(ValidName, 1, 200, 50, "Bravo!")]
    [InlineData(ValidName, 5, 9, 50, "Bravo!")]
    [InlineData(ValidName, 5, 200, 0, "Bravo!")]
    [InlineData(ValidName, 5, 200, 50, "   ")]
    public void Changing_a_challenge_rejects_invalid_data_like_creating_one(
        string name, int requiredParticipants, int rangeInMeters, int xp, string completionMessage)
    {
        var challenge = CreateChallenge();

        var update = () => challenge.Update(name, ValidStart, ValidDuration, requiredParticipants, false, rangeInMeters, xp, completionMessage, ValidLocation);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_a_challenge_rejects_an_invalid_time_window()
    {
        var challenge = CreateChallenge();

        var update = () => challenge.Update(ValidName, ValidStart, TimeSpan.FromMinutes(14), ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_without_a_location_is_created_as_a_draft()
    {
        var challenge = new SocialChallenge(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, null);

        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
        challenge.Location.Should().BeNull();
    }

    [Fact]
    public void Draft_challenge_with_a_location_is_published()
    {
        var challenge = CreateChallengeIn(SocialChallengeStatus.Draft);

        challenge.Publish();

        challenge.Status.Should().Be(SocialChallengeStatus.Published);
    }

    [Fact]
    public void Challenge_without_a_location_cannot_be_published_and_stays_a_draft()
    {
        var challenge = new SocialChallenge(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, null);

        var publishing = () => challenge.Publish();

        publishing.Should().Throw<DomainException>();
        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Retired)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_a_draft_cannot_be_published_and_keeps_its_state(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var publishing = () => challenge.Publish();

        publishing.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Fact]
    public void Published_challenge_is_retired()
    {
        var challenge = CreateChallengeIn(SocialChallengeStatus.Published);

        challenge.Retire();

        challenge.Status.Should().Be(SocialChallengeStatus.Retired);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Draft)]
    [InlineData(SocialChallengeStatus.Retired)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_published_cannot_be_retired_and_keeps_its_state(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var retiring = () => challenge.Retire();

        retiring.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Fact]
    public void Retired_challenge_is_archived()
    {
        var challenge = CreateChallengeIn(SocialChallengeStatus.Retired);

        challenge.Archive();

        challenge.Status.Should().Be(SocialChallengeStatus.Archived);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Draft)]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_retired_cannot_be_archived_and_keeps_its_state(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var archiving = () => challenge.Archive();

        archiving.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Retired)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Retired_or_archived_challenge_is_repeated_as_the_same_challenge_in_draft_with_the_same_data(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);
        var originalId = challenge.Id;

        challenge.Repeat();

        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
        challenge.Id.Should().Be(originalId);
        challenge.Name.Should().Be(ValidName);
        challenge.Window.Should().Be(new TimeWindow(ValidStart, ValidDuration));
        challenge.RequiredParticipants.Should().Be(ValidRequiredParticipants);
        challenge.RangeInMeters.Should().Be(ValidRangeInMeters);
        challenge.Xp.Should().Be(ValidXp);
        challenge.CompletionMessage.Should().Be(ValidCompletionMessage);
        challenge.Location.Should().Be(ValidLocation);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Draft)]
    [InlineData(SocialChallengeStatus.Published)]
    public void Draft_or_published_challenge_cannot_be_repeated_and_keeps_its_state(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var repeating = () => challenge.Repeat();

        repeating.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Retired)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_a_draft_cannot_be_changed(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var update = () => challenge.Update(ValidName, ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        update.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Retired)]
    public void Published_or_retired_challenge_cannot_be_deleted(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var deletion = () => challenge.EnsureCanBeDeleted();

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Archived_challenge_can_be_deleted()
    {
        var challenge = CreateChallengeIn(SocialChallengeStatus.Archived);

        var deletion = () => challenge.EnsureCanBeDeleted();

        deletion.Should().NotThrow();
    }
}
