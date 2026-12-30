using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PeakConquestRegistrations;

public class PeakChallengeSolverTests
{
    private const int ChallengeXp = 30;
    private static readonly Location ChallengePosition = new(45, 19);
    private static readonly Location FarPosition = new(46, 19);

    // 11:00 in Belgrade (winter time, UTC+1), inside the window of every challenge from 10:00 to 14:00 local time.
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime WindowEnd = new(2026, 1, 15, 13, 0, 0, DateTimeKind.Utc);

    private readonly PeakChallengeSolver _solver = new();
    private readonly Guid _clubId = Guid.NewGuid();
    private readonly Guid _firstPlayer = Guid.NewGuid();
    private readonly Guid _secondPlayer = Guid.NewGuid();
    private readonly Guid _thirdPlayer = Guid.NewGuid();
    private readonly Guid _memberWhoWasNotChosen = Guid.NewGuid();

    // Three challenges at the same place, each needing the given number of participants.
    private static PeakConquest CreateConquest(int requiredParticipants)
    {
        var conquest = new PeakConquest("Vrhovi Fruške gore", "Zajednički uspon u tri etape.", PeakConquestDifficulty.Easy, Now.AddDays(-10));
        var content = new SocialChallengeContent(
            "Uspon", new TimeOnly(10, 0), TimeSpan.FromHours(4), requiredParticipants, 100, ChallengeXp, "Bravo!", ChallengePosition);
        conquest.AddChallenge(content, Now.AddDays(-10));
        conquest.AddChallenge(content with { }, Now.AddDays(-10));
        conquest.AddChallenge(content with { }, Now.AddDays(-10));
        conquest.Publish(conquest.LastChangedAt);
        return conquest;
    }

    private PeakConquestRegistration CreateRegistration(PeakConquest conquest) =>
        new(conquest.Id, _clubId, [_firstPlayer, _secondPlayer, _thirdPlayer], Now.AddDays(-1));

    private ClubRoster FullRoster() =>
        new(_clubId, _firstPlayer, [_firstPlayer, _secondPlayer, _thirdPlayer, _memberWhoWasNotChosen]);

    private ClubRoster RosterWithoutThirdPlayer() => new(_clubId, _firstPlayer, [_firstPlayer, _secondPlayer, _memberWhoWasNotChosen]);

    private void JoinCurrent(PeakConquest conquest, PeakConquestRegistration registration, Guid playerId, DateTime now)
    {
        _solver.Join(conquest, registration, registration.CurrentChallenge(conquest)!.Id, FullRoster(), playerId, ChallengePosition, now);
    }

    private IReadOnlyList<PeakChallengeParticipant> Check(
        PeakConquest conquest, PeakConquestRegistration registration, Guid challengeId, Guid playerId, DateTime now)
    {
        return _solver.Check(conquest, registration, challengeId, FullRoster(), [], playerId, ChallengePosition, now);
    }

    // The first and the second player solve the challenge the club has to solve now.
    private void SolveCurrent(PeakConquest conquest, PeakConquestRegistration registration)
    {
        var challengeId = registration.CurrentChallenge(conquest)!.Id;
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);
        Check(conquest, registration, challengeId, _secondPlayer, Now.AddSeconds(5));
    }

    [Fact]
    public void First_unsolved_challenge_is_the_current_one_and_a_player_joins_it()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        SolveCurrent(conquest, registration);
        var secondChallenge = conquest.Challenges[1];

        _solver.Join(conquest, registration, secondChallenge.Id, FullRoster(), _thirdPlayer, ChallengePosition, Now.AddMinutes(1));

        registration.CurrentChallenge(conquest).Should().Be(secondChallenge);
        registration.AttemptInProgress(Now.AddMinutes(1))!.ChallengeId.Should().Be(secondChallenge.Id);
        registration.JoinedPlayers(FullRoster(), Now.AddMinutes(1)).Should().Equal(_thirdPlayer);
    }

    [Fact]
    public void Player_cannot_join_a_challenge_before_the_previous_ones_are_solved()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);

        var joining = () => _solver.Join(
            conquest, registration, conquest.Challenges[1].Id, FullRoster(), _firstPlayer, ChallengePosition, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_outside_the_range_cannot_join()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);

        var joining = () => _solver.Join(conquest, registration, conquest.Challenges[0].Id, FullRoster(), _firstPlayer, FarPosition, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_cannot_join_once_the_time_window_has_ended()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);

        var joining = () => JoinCurrent(conquest, registration, _firstPlayer, WindowEnd);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Member_who_was_not_chosen_cannot_join()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);

        var joining = () => JoinCurrent(conquest, registration, _memberWhoWasNotChosen, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Chosen_participant_who_left_the_club_cannot_join()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);

        var joining = () => _solver.Join(
            conquest, registration, conquest.Challenges[0].Id, RosterWithoutThirdPlayer(), _thirdPlayer, ChallengePosition, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_who_has_already_joined_the_attempt_cannot_join_it_again()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);

        var joiningAgain = () => JoinCurrent(conquest, registration, _firstPlayer, Now.AddSeconds(5));

        joiningAgain.Should().Throw<DomainException>();
        registration.JoinedPlayers(FullRoster(), Now.AddSeconds(5)).Should().Equal(_firstPlayer);
    }

    // Nobody else has checked since, so the player is still written in the attempt when joining again.
    [Fact]
    public void Player_whose_check_is_late_can_join_again_at_once()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);

        JoinCurrent(conquest, registration, _firstPlayer, Now.AddSeconds(21));

        registration.Attempts.Should().ContainSingle()
            .Which.Participants.Should().ContainSingle()
            .Which.LastCheckedAt.Should().Be(Now.AddSeconds(21));
    }

    [Fact]
    public void Joining_after_the_time_window_ended_starts_a_new_attempt_in_place_of_the_failed_one()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);

        JoinCurrent(conquest, registration, _secondPlayer, Now.AddDays(1));

        var attempt = registration.Attempts.Should().ContainSingle().Subject;
        attempt.StartedAt.Should().Be(Now.AddDays(1));
        attempt.EndsAt.Should().Be(WindowEnd.AddDays(1));
        attempt.Participants.Select(participant => participant.PlayerId).Should().Equal(_secondPlayer);
    }

    [Fact]
    public void Check_with_one_participant_fewer_than_required_does_not_solve_the_challenge()
    {
        var conquest = CreateConquest(3);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);

        var recipients = Check(conquest, registration, conquest.Challenges[0].Id, _firstPlayer, Now.AddSeconds(5));

        recipients.Should().BeEmpty();
        registration.SolvedChallengeCount().Should().Be(0);
        registration.JoinedPlayers(FullRoster(), Now.AddSeconds(5)).Should().BeEquivalentTo([_firstPlayer, _secondPlayer]);
    }

    [Fact]
    public void Check_with_exactly_the_required_number_of_participants_solves_the_challenge_and_the_next_one_becomes_current()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);

        var recipients = Check(conquest, registration, conquest.Challenges[0].Id, _firstPlayer, Now.AddSeconds(5));

        recipients.Select(recipient => recipient.PlayerId).Should().BeEquivalentTo([_firstPlayer, _secondPlayer]);
        registration.SolvedAttempt(conquest.Challenges[0].Id)!.SolvedAt.Should().Be(Now.AddSeconds(5));
        registration.CurrentChallenge(conquest).Should().Be(conquest.Challenges[1]);
        registration.Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    [Fact]
    public void Check_of_another_player_removes_a_participant_who_left_the_club_before_the_participants_are_counted()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _thirdPlayer, Now);

        _solver.Check(
            conquest, registration, conquest.Challenges[0].Id, RosterWithoutThirdPlayer(), [], _firstPlayer, ChallengePosition, Now.AddSeconds(5));

        registration.SolvedChallengeCount().Should().Be(0);
        registration.Attempts.Single().Participants.Select(participant => participant.PlayerId).Should().Equal(_firstPlayer);
    }

    [Fact]
    public void Player_who_checks_outside_the_range_is_removed_from_the_attempt()
    {
        var conquest = CreateConquest(3);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);

        _solver.Check(
            conquest, registration, conquest.Challenges[0].Id, FullRoster(), [], _firstPlayer, FarPosition, Now.AddSeconds(5));

        registration.Attempts.Single().Participants.Select(participant => participant.PlayerId).Should().Equal(_secondPlayer);
    }

    // With the second player still in the attempt the challenge is solved, and without them it is not.
    [Theory]
    [InlineData(20, 1)]
    [InlineData(21, 0)]
    public void Another_participant_stays_in_the_attempt_until_more_than_twenty_seconds_pass_without_their_check(int seconds, int expectedSolved)
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);

        Check(conquest, registration, conquest.Challenges[0].Id, _firstPlayer, Now.AddSeconds(seconds));

        registration.SolvedChallengeCount().Should().Be(expectedSolved);
        registration.Attempts.Single().HasParticipant(_firstPlayer).Should().BeTrue();
        registration.Attempts.Single().HasParticipant(_secondPlayer).Should().Be(expectedSolved == 1);
    }

    [Fact]
    public void Player_who_already_got_the_xp_counts_and_is_told_but_only_the_others_earn_the_full_xp()
    {
        var conquest = CreateConquest(3);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);
        JoinCurrent(conquest, registration, _thirdPlayer, Now);

        var recipients = _solver.Check(
            conquest, registration, conquest.Challenges[0].Id, FullRoster(), [_secondPlayer], _firstPlayer, ChallengePosition, Now.AddSeconds(5));

        recipients.Select(recipient => (recipient.PlayerId, recipient.EarnedXp)).Should().BeEquivalentTo(new (Guid, int?)[]
        {
            (_firstPlayer, ChallengeXp),
            (_secondPlayer, null),
            (_thirdPlayer, ChallengeXp)
        });
    }

    [Fact]
    public void Solving_the_last_challenge_completes_the_registration_at_that_moment()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        SolveCurrent(conquest, registration);
        SolveCurrent(conquest, registration);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);

        Check(conquest, registration, conquest.Challenges[2].Id, _firstPlayer, Now.AddSeconds(7));

        registration.Status.Should().Be(PeakConquestRegistrationStatus.Completed);
        registration.CompletedAt.Should().Be(Now.AddSeconds(7));
        registration.CurrentChallenge(conquest).Should().BeNull();
    }

    [Fact]
    public void Check_of_a_teammate_after_the_last_challenge_was_solved_changes_nothing_and_tells_no_one()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        SolveCurrent(conquest, registration);
        SolveCurrent(conquest, registration);
        SolveCurrent(conquest, registration);
        var completedAt = registration.CompletedAt;

        var recipients = Check(conquest, registration, conquest.Challenges[2].Id, _firstPlayer, Now.AddSeconds(12));

        recipients.Should().BeEmpty();
        registration.Status.Should().Be(PeakConquestRegistrationStatus.Completed);
        registration.CompletedAt.Should().Be(completedAt);
    }

    [Fact]
    public void Check_of_a_player_whom_another_check_already_removed_changes_nothing()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now.AddSeconds(15));
        Check(conquest, registration, conquest.Challenges[0].Id, _secondPlayer, Now.AddSeconds(25));
        var changedAt = registration.LastChangedAt;

        var recipients = Check(conquest, registration, conquest.Challenges[0].Id, _firstPlayer, Now.AddSeconds(26));

        recipients.Should().BeEmpty();
        registration.LastChangedAt.Should().Be(changedAt);
        registration.Attempts.Single().Participants.Select(participant => participant.PlayerId).Should().Equal(_secondPlayer);
    }

    // Both joined a second before the end, so the 20 s rule removes neither of them.
    [Fact]
    public void Attempt_whose_time_window_ended_is_not_solved_even_with_enough_participants()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, WindowEnd.AddSeconds(-1));
        JoinCurrent(conquest, registration, _secondPlayer, WindowEnd.AddSeconds(-1));

        var recipients = Check(conquest, registration, conquest.Challenges[0].Id, _firstPlayer, WindowEnd);

        recipients.Should().BeEmpty();
        registration.SolvedChallengeCount().Should().Be(0);
    }

    [Fact]
    public void Player_cannot_join_in_a_withdrawn_registration()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        registration.Withdraw(conquest.Status, conquest.Status, 0);

        var joining = () => JoinCurrent(conquest, registration, _firstPlayer, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_cannot_join_after_the_conquest_was_archived()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        conquest.Retire();
        conquest.Archive();

        var joining = () => JoinCurrent(conquest, registration, _firstPlayer, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Withdrawing_interrupts_the_attempt_so_enough_participants_do_not_solve_the_challenge()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);
        registration.Withdraw(conquest.Status, conquest.Status, 0);

        var check = () => Check(conquest, registration, conquest.Challenges[0].Id, _firstPlayer, Now.AddSeconds(5));

        check.Should().Throw<DomainException>();
        registration.SolvedChallengeCount().Should().Be(0);
    }

    [Fact]
    public void Archiving_the_conquest_interrupts_the_attempt_so_enough_participants_do_not_solve_the_challenge()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now);
        conquest.Retire();
        conquest.Archive();

        var check = () => Check(conquest, registration, conquest.Challenges[0].Id, _firstPlayer, Now.AddSeconds(5));

        check.Should().Throw<DomainException>();
        registration.SolvedChallengeCount().Should().Be(0);
    }

    [Fact]
    public void Withdrawing_is_rejected_when_the_team_solved_a_challenge_after_the_owner_saw_the_progress()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        SolveCurrent(conquest, registration);

        var withdrawal = () => registration.Withdraw(conquest.Status, conquest.Status, 0);

        withdrawal.Should().Throw<DomainException>();
        registration.Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    [Fact]
    public void Completed_registration_cannot_be_withdrawn()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        SolveCurrent(conquest, registration);
        SolveCurrent(conquest, registration);
        SolveCurrent(conquest, registration);

        var withdrawal = () => registration.Withdraw(conquest.Status, conquest.Status, 3);

        withdrawal.Should().Throw<DomainException>();
        registration.Status.Should().Be(PeakConquestRegistrationStatus.Completed);
    }

    [Fact]
    public void Completed_registration_stays_completed_after_the_conquest_is_archived()
    {
        var conquest = CreateConquest(2);
        var registration = CreateRegistration(conquest);
        SolveCurrent(conquest, registration);
        SolveCurrent(conquest, registration);
        SolveCurrent(conquest, registration);

        var state = registration.StateFor(PeakConquestStatus.Archived);

        state.Should().Be(PeakConquestRegistrationState.Completed);
    }

    // No check has removed either of them yet: the third player left the club, and the first one stopped checking.
    [Fact]
    public void Joined_players_leave_out_a_former_member_and_one_without_a_check_for_more_than_twenty_seconds()
    {
        var conquest = CreateConquest(3);
        var registration = CreateRegistration(conquest);
        JoinCurrent(conquest, registration, _firstPlayer, Now);
        JoinCurrent(conquest, registration, _secondPlayer, Now.AddSeconds(10));
        JoinCurrent(conquest, registration, _thirdPlayer, Now.AddSeconds(10));

        var joined = registration.JoinedPlayers(RosterWithoutThirdPlayer(), Now.AddSeconds(21));

        joined.Should().Equal(_secondPlayer);
    }

    [Fact]
    public void Club_that_completed_the_conquest_cannot_register_for_it_again()
    {
        var conquest = CreateConquest(2);
        var completed = CreateRegistration(conquest);
        SolveCurrent(conquest, completed);
        SolveCurrent(conquest, completed);
        SolveCurrent(conquest, completed);
        var registrar = new PeakConquestRegistrar();

        var registering = () => registrar.Register(
            conquest, FullRoster(), new ClubBadges([]), completed, [_firstPlayer, _secondPlayer], Now.AddDays(1));

        registering.Should().Throw<DomainException>();
    }
}
