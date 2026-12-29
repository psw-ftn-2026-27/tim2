using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PeakConquestRegistrations;

public class PeakConquestRegistrarTests
{
    private const int MostRequiredParticipants = 4;
    private static readonly DateTime Now = new(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
    private static readonly ClubBadges NoBadges = new(0, 0);

    private readonly PeakConquestRegistrar _registrar = new();
    private readonly List<Guid> _memberIds = Enumerable.Range(0, MostRequiredParticipants + 1).Select(_ => Guid.NewGuid()).ToList();

    // The members include the owner, who is the first one.
    private ClubRoster CreateRoster() => new(Guid.NewGuid(), _memberIds[0], _memberIds);

    private List<Guid> EnoughParticipants() => _memberIds.Take(MostRequiredParticipants).ToList();

    private static SocialChallengeContent ContentRequiring(int participants) =>
        new("Uspon", new TimeOnly(10, 0), TimeSpan.FromHours(2), participants, 150, 30, "Bravo!", new Location(45.1510, 19.7110));

    // The challenge that needs the most people is neither the first nor the last one.
    private static PeakConquest CreateDraft(PeakConquestDifficulty difficulty)
    {
        var conquest = new PeakConquest("Vrhovi Fruške gore", "Zajednički uspon u tri etape.", difficulty, Now);
        conquest.AddChallenge(ContentRequiring(2), Now);
        conquest.AddChallenge(ContentRequiring(MostRequiredParticipants), Now);
        conquest.AddChallenge(ContentRequiring(3), Now);
        return conquest;
    }

    private static PeakConquest CreatePublished(PeakConquestDifficulty difficulty)
    {
        var conquest = CreateDraft(difficulty);
        conquest.Publish(Now);
        return conquest;
    }

    private static PeakConquest CreateRetired()
    {
        var conquest = CreatePublished(PeakConquestDifficulty.Easy);
        conquest.Retire();
        return conquest;
    }

    private static PeakConquest CreateArchived()
    {
        var conquest = CreateRetired();
        conquest.Archive();
        return conquest;
    }

    [Fact]
    public void Club_with_exactly_the_required_number_of_members_gets_an_active_registration()
    {
        var conquest = CreatePublished(PeakConquestDifficulty.Easy);
        var roster = CreateRoster();
        var participants = EnoughParticipants();

        var registration = _registrar.Register(conquest, roster, NoBadges, null, participants, Now);

        registration.ConquestId.Should().Be(conquest.Id);
        registration.ClubId.Should().Be(roster.ClubId);
        registration.ParticipantIds.Should().Equal(participants);
        registration.RegisteredAt.Should().Be(Now);
        registration.Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    [Fact]
    public void Club_with_one_participant_fewer_than_the_most_demanding_challenge_needs_is_rejected()
    {
        var conquest = CreatePublished(PeakConquestDifficulty.Easy);
        var participants = _memberIds.Take(MostRequiredParticipants - 1).ToList();

        var registering = () => _registrar.Register(conquest, CreateRoster(), NoBadges, null, participants, Now);

        registering.Should().Throw<DomainException>();
    }

    public static TheoryData<PeakConquest> UnpublishedConquests => new()
    {
        CreateDraft(PeakConquestDifficulty.Easy),
        CreateRetired(),
        CreateArchived()
    };

    [Theory]
    [MemberData(nameof(UnpublishedConquests))]
    public void Club_cannot_register_for_a_conquest_that_is_not_published(PeakConquest conquest)
    {
        var registering = () => _registrar.Register(conquest, CreateRoster(), NoBadges, null, EnoughParticipants(), Now);

        registering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Club_cannot_register_a_participant_who_is_not_its_member_even_with_enough_members()
    {
        var conquest = CreatePublished(PeakConquestDifficulty.Easy);
        List<Guid> participants = [.. EnoughParticipants(), Guid.NewGuid()];

        var registering = () => _registrar.Register(conquest, CreateRoster(), NoBadges, null, participants, Now);

        registering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Club_with_an_active_registration_for_the_conquest_cannot_register_again()
    {
        var conquest = CreatePublished(PeakConquestDifficulty.Easy);
        var roster = CreateRoster();
        var active = new PeakConquestRegistration(conquest.Id, roster.ClubId, EnoughParticipants(), Now.AddDays(-1));

        var registering = () => _registrar.Register(conquest, roster, NoBadges, active, EnoughParticipants(), Now);

        registering.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(PeakConquestDifficulty.Medium)]
    [InlineData(PeakConquestDifficulty.Hard)]
    public void Club_without_badges_cannot_register_for_a_harder_conquest(PeakConquestDifficulty difficulty)
    {
        var conquest = CreatePublished(difficulty);

        var registering = () => _registrar.Register(conquest, CreateRoster(), NoBadges, null, EnoughParticipants(), Now);

        registering.Should().Throw<DomainException>();
    }
}
