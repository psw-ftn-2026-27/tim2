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

    [Fact]
    public void Challenge_with_invalid_content_cannot_be_created()
    {
        var creation = () => new SocialChallenge("ab", ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

        creation.Should().Throw<DomainException>();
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
    public void Draft_challenge_cannot_be_changed_to_invalid_content()
    {
        var challenge = CreateChallenge();

        var update = () => challenge.Update("ab", ValidStart, ValidDuration, ValidRequiredParticipants, false, ValidRangeInMeters, ValidXp, ValidCompletionMessage, ValidLocation);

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
