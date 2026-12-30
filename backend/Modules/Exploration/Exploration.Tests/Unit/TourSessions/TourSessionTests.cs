using Exploration.Domain.Locations;
using Exploration.Domain.TourSessions;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourSessions;

public class TourSessionTests
{
    private static readonly Location FirstPosition = new(45.2671, 19.8335);
    private static readonly Location SecondPosition = new(45.2690, 19.8360);
    private static readonly Location ResumePosition = new(45.2550, 19.8450);

    [Fact]
    public void Session_that_is_not_active_cannot_be_abandoned()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), new Location(45.2671, 19.8335));
        session.Abandon(DateTime.UtcNow);

        var abandoning = () => session.Abandon(DateTime.UtcNow);

        abandoning.Should().Throw<DomainException>();
    }

    [Fact]
    public void Arrival_cannot_be_checked_on_a_session_that_is_not_active()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), new Location(45.2671, 19.8335));
        session.Abandon(DateTime.UtcNow);

        var checking = () => session.RecordActivity(new Location(45.2672, 19.8336), DateTime.UtcNow);

        checking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Second_recorded_position_of_an_active_session_adds_the_distance_from_the_previous_one_to_the_traveled_distance()
    {
        var firstPosition = new Location(45.2671, 19.8335);
        var secondPosition = new Location(45.2690, 19.8360);
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), firstPosition);
        session.RecordActivity(firstPosition, DateTime.UtcNow);

        session.RecordActivity(secondPosition, DateTime.UtcNow);

        session.TraveledMeters.Should().BeApproximately(firstPosition.DistanceInMetersTo(secondPosition), 0.000001);
        session.RecordedPositions.Select(position => position.Location).Should().Equal(firstPosition, secondPosition);
    }

    [Fact]
    public void Three_consecutive_recorded_positions_add_both_distances_to_the_traveled_distance()
    {
        var firstPosition = new Location(45.2671, 19.8335);
        var secondPosition = new Location(45.2690, 19.8360);
        var thirdPosition = new Location(45.2710, 19.8400);
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), firstPosition);
        session.RecordActivity(firstPosition, DateTime.UtcNow);
        session.RecordActivity(secondPosition, DateTime.UtcNow);

        session.RecordActivity(thirdPosition, DateTime.UtcNow);

        session.TraveledMeters.Should().BeApproximately(
            firstPosition.DistanceInMetersTo(secondPosition) + secondPosition.DistanceInMetersTo(thirdPosition), 0.000001);
    }

    [Fact]
    public void Resumed_session_is_active_again_and_keeps_its_reached_key_points_recorded_positions_and_traveled_distance()
    {
        var keyPointId = Guid.NewGuid();
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);
        session.RecordActivity(FirstPosition, DateTime.UtcNow);
        session.RecordActivity(SecondPosition, DateTime.UtcNow);
        session.CompleteKeyPoint(keyPointId, false, DateTime.UtcNow);
        session.Abandon(DateTime.UtcNow);
        var traveledBefore = session.TraveledMeters;

        session.Resume(ResumePosition, DateTime.UtcNow);

        session.Status.Should().Be(TourSessionStatus.Active);
        session.CompletedKeyPoints.Select(completion => completion.KeyPointId).Should().Equal(keyPointId);
        session.RecordedPositions.Select(position => position.Location).Should().Equal(FirstPosition, SecondPosition, ResumePosition);
        session.TraveledMeters.Should().Be(traveledBefore);
    }

    [Fact]
    public void Session_abandoned_exactly_7_days_ago_can_be_resumed()
    {
        var session = CreateAbandonedSession();
        var now = session.AbandonedAt!.Value.AddDays(7);

        session.Resume(ResumePosition, now);

        session.Status.Should().Be(TourSessionStatus.Active);
    }

    [Fact]
    public void Session_abandoned_more_than_7_days_ago_cannot_be_resumed()
    {
        var session = CreateAbandonedSession();
        var now = session.AbandonedAt!.Value.AddDays(7).AddTicks(1);

        var resuming = () => session.Resume(ResumePosition, now);

        resuming.Should().Throw<DomainException>();
        session.Status.Should().Be(TourSessionStatus.Abandoned);
    }

    [Fact]
    public void Completed_session_cannot_be_resumed()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);
        session.CompleteKeyPoint(Guid.NewGuid(), true, DateTime.UtcNow);

        var resuming = () => session.Resume(ResumePosition, DateTime.UtcNow);

        resuming.Should().Throw<DomainException>();
    }

    [Fact]
    public void Resume_position_does_not_add_to_the_traveled_distance_and_the_next_recorded_position_is_measured_from_it()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);
        session.RecordActivity(FirstPosition, DateTime.UtcNow);
        session.Abandon(DateTime.UtcNow);
        session.Resume(ResumePosition, DateTime.UtcNow);

        session.RecordActivity(SecondPosition, DateTime.UtcNow);

        session.TraveledMeters.Should().BeApproximately(ResumePosition.DistanceInMetersTo(SecondPosition), 0.000001);
    }

    [Fact]
    public void First_check_after_starting_adds_the_whole_gap_since_the_start_when_it_is_shorter_than_5_minutes()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);

        session.RecordActivity(FirstPosition, session.StartedAt.AddMinutes(3));

        session.AccumulatedActiveDuration.Should().Be(TimeSpan.FromMinutes(3));
    }

    [Fact]
    public void Gap_of_8_days_between_two_checks_adds_only_5_minutes_to_the_duration()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);
        var firstCheck = session.StartedAt.AddMinutes(1);
        session.RecordActivity(FirstPosition, firstCheck);

        session.RecordActivity(SecondPosition, firstCheck.AddDays(8));

        session.AccumulatedActiveDuration.Should().Be(TimeSpan.FromMinutes(1) + TourSession.LongestCountedGap);
    }

    [Fact]
    public void Reached_key_point_keeps_the_duration_of_the_session_so_far_without_the_pause_before_resuming()
    {
        var keyPointId = Guid.NewGuid();
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);
        session.RecordActivity(FirstPosition, session.StartedAt.AddMinutes(2));
        session.Abandon(session.StartedAt.AddMinutes(4));
        var resumedAt = session.AbandonedAt!.Value.AddDays(1);
        session.Resume(ResumePosition, resumedAt);
        session.RecordActivity(SecondPosition, resumedAt.AddMinutes(3));

        session.CompleteKeyPoint(keyPointId, false, resumedAt.AddMinutes(3));

        session.CompletedKeyPoints.Should().ContainSingle()
            .Which.ActiveDurationAtCompletion.Should().Be(TimeSpan.FromMinutes(2 + 2 + 3));
    }

    [Fact]
    public void Duration_of_an_abandoned_and_resumed_session_adds_each_gap_between_checks_up_to_5_minutes_without_the_pause_before_resuming()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);
        session.RecordActivity(FirstPosition, session.StartedAt.AddMinutes(2));
        session.Abandon(session.StartedAt.AddMinutes(10));
        var resumedAt = session.AbandonedAt!.Value.AddDays(2);
        session.Resume(ResumePosition, resumedAt);

        session.RecordActivity(SecondPosition, resumedAt.AddMinutes(3));

        session.AccumulatedActiveDuration.Should().Be(TimeSpan.FromMinutes(2) + TourSession.LongestCountedGap + TimeSpan.FromMinutes(3));
    }

    private static TourSession CreateAbandonedSession()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), FirstPosition);
        session.Abandon(DateTime.UtcNow);
        return session;
    }
}
