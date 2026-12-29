using FluentAssertions;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PeakConquestRegistrations;

public class PeakConquestRegistrationTests
{
    private static readonly DateTime Now = new(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Member = Guid.NewGuid();
    private static readonly Guid FormerMember = Guid.NewGuid();

    private static PeakConquestRegistration CreateRegistration() => new(Guid.NewGuid(), Guid.NewGuid(), [Owner, Member, FormerMember], Now);

    [Fact]
    public void Registration_rejects_the_same_member_twice()
    {
        var creation = () => new PeakConquestRegistration(Guid.NewGuid(), Guid.NewGuid(), [Owner, Member, Owner], Now);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(PeakConquestStatus.Published, true)]
    [InlineData(PeakConquestStatus.Retired, true)]
    [InlineData(PeakConquestStatus.Archived, false)]
    public void Registration_lasts_until_the_conquest_is_archived(PeakConquestStatus conquestStatus, bool expected)
    {
        var registration = CreateRegistration();

        var isActive = registration.IsActive(conquestStatus);

        isActive.Should().Be(expected);
    }

    [Fact]
    public void Participant_who_left_the_club_is_not_counted_and_stays_in_the_registration()
    {
        var registration = CreateRegistration();
        var roster = new ClubRoster(registration.ClubId, Owner, [Owner, Member, Guid.NewGuid()]);

        var current = registration.CurrentParticipants(roster);

        current.Should().Equal(Owner, Member);
        registration.ParticipantIds.Should().Equal(Owner, Member, FormerMember);
    }
}
