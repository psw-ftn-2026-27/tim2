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

    private static PeakConquestRegistration CreateWithdrawnRegistration()
    {
        var registration = CreateRegistration();
        registration.Withdraw(PeakConquestStatus.Published, PeakConquestStatus.Published, 0);
        return registration;
    }

    [Fact]
    public void Registration_rejects_the_same_member_twice()
    {
        var creation = () => new PeakConquestRegistration(Guid.NewGuid(), Guid.NewGuid(), [Owner, Member, Owner], Now);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(PeakConquestStatus.Published, PeakConquestRegistrationState.Active)]
    [InlineData(PeakConquestStatus.Retired, PeakConquestRegistrationState.Active)]
    [InlineData(PeakConquestStatus.Archived, PeakConquestRegistrationState.Archived)]
    public void Registration_lasts_until_the_conquest_is_archived(PeakConquestStatus conquestStatus, PeakConquestRegistrationState expected)
    {
        var registration = CreateRegistration();

        var state = registration.StateFor(conquestStatus);

        state.Should().Be(expected);
    }

    [Theory]
    [InlineData(PeakConquestStatus.Published)]
    [InlineData(PeakConquestStatus.Retired)]
    [InlineData(PeakConquestStatus.Archived)]
    public void Withdrawn_registration_stays_withdrawn_whatever_happens_to_the_conquest(PeakConquestStatus conquestStatus)
    {
        var registration = CreateWithdrawnRegistration();

        var state = registration.StateFor(conquestStatus);

        state.Should().Be(PeakConquestRegistrationState.Withdrawn);
    }

    [Theory]
    [InlineData(PeakConquestStatus.Published)]
    [InlineData(PeakConquestStatus.Retired)]
    public void Withdrawing_from_a_conquest_in_the_state_the_owner_saw_keeps_the_participants_and_the_registration_time(PeakConquestStatus conquestStatus)
    {
        var registration = CreateRegistration();

        registration.Withdraw(conquestStatus, conquestStatus, 0);

        registration.Status.Should().Be(PeakConquestRegistrationStatus.Withdrawn);
        registration.ParticipantIds.Should().Equal(Owner, Member, FormerMember);
        registration.RegisteredAt.Should().Be(Now);
    }

    [Fact]
    public void Withdrawn_registration_cannot_be_withdrawn_again()
    {
        var registration = CreateWithdrawnRegistration();

        var withdrawal = () => registration.Withdraw(PeakConquestStatus.Published, PeakConquestStatus.Published, 0);

        withdrawal.Should().Throw<DomainException>();
        registration.Status.Should().Be(PeakConquestRegistrationStatus.Withdrawn);
    }

    [Fact]
    public void Registration_for_an_archived_conquest_cannot_be_withdrawn_even_if_the_owner_saw_it_archived()
    {
        var registration = CreateRegistration();

        var withdrawal = () => registration.Withdraw(PeakConquestStatus.Archived, PeakConquestStatus.Archived, 0);

        withdrawal.Should().Throw<DomainException>();
        registration.StateFor(PeakConquestStatus.Archived).Should().Be(PeakConquestRegistrationState.Archived);
    }

    [Fact]
    public void Withdrawing_is_rejected_when_the_conquest_was_retired_after_the_owner_saw_it_published()
    {
        var registration = CreateRegistration();

        var withdrawal = () => registration.Withdraw(PeakConquestStatus.Retired, PeakConquestStatus.Published, 0);

        withdrawal.Should().Throw<DomainException>();
        registration.Status.Should().Be(PeakConquestRegistrationStatus.Active);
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

    [Fact]
    public void Owner_who_was_not_chosen_may_see_the_registration()
    {
        var registration = new PeakConquestRegistration(Guid.NewGuid(), Guid.NewGuid(), [Member], Now);
        var roster = new ClubRoster(registration.ClubId, Owner, [Owner, Member]);

        var check = () => registration.EnsureVisibleTo(roster, Owner);

        check.Should().NotThrow();
    }

    [Fact]
    public void Participant_who_is_still_a_member_may_see_the_registration()
    {
        var registration = CreateRegistration();
        var roster = new ClubRoster(registration.ClubId, Owner, [Owner, Member]);

        var check = () => registration.EnsureVisibleTo(roster, Member);

        check.Should().NotThrow();
    }

    [Fact]
    public void Registration_is_not_found_for_a_member_who_was_not_chosen()
    {
        var registration = CreateRegistration();
        var memberWhoWasNotChosen = Guid.NewGuid();
        var roster = new ClubRoster(registration.ClubId, Owner, [Owner, Member, memberWhoWasNotChosen]);

        var check = () => registration.EnsureVisibleTo(roster, memberWhoWasNotChosen);

        check.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Registration_is_not_found_for_a_participant_who_left_the_club()
    {
        var registration = CreateRegistration();
        var roster = new ClubRoster(registration.ClubId, Owner, [Owner, Member]);

        var check = () => registration.EnsureVisibleTo(roster, FormerMember);

        check.Should().Throw<NotFoundException>();
    }
}
