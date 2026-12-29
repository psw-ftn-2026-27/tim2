using Exploration.Domain.Locations;
using Exploration.Domain.TourSessions;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourSessions;

public class TourSessionTests
{
    [Fact]
    public void Session_that_is_not_active_cannot_be_abandoned()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), new Location(45.2671, 19.8335));
        session.Abandon();

        var abandoning = () => session.Abandon();

        abandoning.Should().Throw<DomainException>();
    }

    [Fact]
    public void Arrival_cannot_be_checked_on_a_session_that_is_not_active()
    {
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), new Location(45.2671, 19.8335));
        session.Abandon();

        var checking = () => session.RecordActivity(new Location(45.2672, 19.8336));

        checking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Second_recorded_position_of_an_active_session_adds_the_distance_from_the_previous_one_to_the_traveled_distance()
    {
        var firstPosition = new Location(45.2671, 19.8335);
        var secondPosition = new Location(45.2690, 19.8360);
        var session = new TourSession(WellKnownUsers.Explorer, Guid.NewGuid(), firstPosition);
        session.RecordActivity(firstPosition);

        session.RecordActivity(secondPosition);

        session.TraveledMeters.Should().BeApproximately(firstPosition.DistanceInMetersTo(secondPosition), 0.000001);
        session.RecordedPositions.Select(position => position.Location).Should().Equal(firstPosition, secondPosition);
    }
}
