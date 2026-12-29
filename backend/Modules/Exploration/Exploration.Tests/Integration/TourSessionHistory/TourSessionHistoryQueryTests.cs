using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourSessionHistory;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSessionHistory;

public class TourSessionHistoryQueryTests : BaseIntegrationTest
{
    // Expected durations are computed from seeded times cut to the microsecond, as the database stores them.
    private const double SecondsTolerance = 0.000000001;

    public TourSessionHistoryQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_sees_only_their_own_sessions_from_the_latest_with_duration_and_completed_percentage()
    {
        var touristId = WellKnownUsers.SixthExplorer;
        var ownSessions = TourSessionSeed.All.Where(session => session.TouristId == touristId).ToList();
        var client = Factory.CreateClientFor(touristId, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<TourSessionSummaryDto>>("/api/exploration/tour-sessions/mine?pageSize=100", JsonOptions);

        var sessions = page!.Items;
        page.TotalCount.Should().Be(ownSessions.Count);
        sessions.Select(session => session.Id).Should().BeEquivalentTo(ownSessions.Select(session => session.Id));
        sessions.Should().BeInDescendingOrder(session => session.StartedAt);
        foreach (var seeded in ownSessions)
        {
            var tour = TourSeed.All.Single(tour => tour.Id == seeded.TourId);
            var session = sessions.Single(session => session.Id == seeded.Id);
            session.TourName.Should().Be(tour.Name);
            session.Status.Should().Be(seeded.Status);
            session.DurationSeconds.Should().BeApproximately(ExpectedDurationSeconds(seeded), SecondsTolerance);
            session.CompletedPercentage.Should().BeApproximately(seeded.CompletedKeyPoints.Count * 100.0 / tour.KeyPoints.Count, 0.000001);
        }
    }

    [Fact]
    public async Task Details_of_the_latest_recently_abandoned_session_of_a_tour_offer_resuming_it()
    {
        var latest = TourSessionSeed.BuyersLatestRecentlyAbandonedSkadarlijaWithFirstKeyPointReachedAndTwoRecordedPositions;
        var client = Factory.CreateClientFor(latest.TouristId, "explorer");

        var details = await client.GetFromJsonAsync<TourSessionDetailsDto>($"/api/exploration/tour-sessions/{latest.Id}", JsonOptions);

        details!.TourId.Should().Be(latest.TourId);
        details.CanResume.Should().BeTrue();
    }

    [Fact]
    public async Task Details_of_an_abandoned_session_that_is_not_the_latest_of_its_tour_do_not_offer_resuming_it()
    {
        var older = TourSessionSeed.BuyersOlderAbandonedSkadarlija;
        var client = Factory.CreateClientFor(older.TouristId, "explorer");

        var details = await client.GetFromJsonAsync<TourSessionDetailsDto>($"/api/exploration/tour-sessions/{older.Id}", JsonOptions);

        details!.CanResume.Should().BeFalse();
    }

    [Fact]
    public async Task Details_of_an_abandoned_session_show_reached_key_points_with_their_arrival_time_and_the_rest_as_missed()
    {
        var abandoned = TourSessionSeed.SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint;
        var tour = TourSeed.ArchivedZrenjaninWithMixedSessions;
        var client = Factory.CreateClientFor(abandoned.TouristId, "explorer");

        var details = await client.GetFromJsonAsync<TourSessionDetailsDto>($"/api/exploration/tour-sessions/{abandoned.Id}", JsonOptions);

        AssertKeyPointStates(details!, abandoned, tour.KeyPoints, TourSessionKeyPointState.Missed);
    }

    [Fact]
    public async Task Details_of_an_active_session_show_reached_key_points_with_their_arrival_time_and_the_rest_as_not_reached()
    {
        var active = TourSessionSeed.FourthExplorersActiveZrenjaninWithFirstKeyPointReached;
        var tour = TourSeed.ArchivedZrenjaninWithMixedSessions;
        var client = Factory.CreateClientFor(active.TouristId, "explorer");

        var details = await client.GetFromJsonAsync<TourSessionDetailsDto>($"/api/exploration/tour-sessions/{active.Id}", JsonOptions);

        AssertKeyPointStates(details!, active, tour.KeyPoints, TourSessionKeyPointState.NotReached);
    }

    [Fact]
    public async Task Details_of_another_tourists_session_are_not_found()
    {
        var othersSession = TourSessionSeed.SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint;
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tour-sessions/{othersSession.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_their_sessions()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/exploration/tour-sessions/mine");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_their_sessions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/exploration/tour-sessions/mine");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_session_details()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/exploration/tour-sessions/{TourSessionSeed.SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_session_details()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/exploration/tour-sessions/{TourSessionSeed.SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Key points come in the author's order; a reached one carries its arrival time, any other one the given state.
    private static void AssertKeyPointStates(
        TourSessionDetailsDto details, TourSession seeded, IEnumerable<KeyPoint> tourKeyPoints, TourSessionKeyPointState stateOfTheRest)
    {
        var keyPoints = tourKeyPoints.OrderBy(keyPoint => keyPoint.Order).ToList();
        details.KeyPoints.Select(keyPoint => keyPoint.Id).Should().Equal(keyPoints.Select(keyPoint => keyPoint.Id));
        foreach (var keyPoint in details.KeyPoints)
        {
            var completion = seeded.CompletedKeyPoints.SingleOrDefault(completion => completion.KeyPointId == keyPoint.Id);
            if (completion is null)
            {
                keyPoint.State.Should().Be(stateOfTheRest);
                keyPoint.ReachedAt.Should().BeNull();
            }
            else
            {
                keyPoint.State.Should().Be(TourSessionKeyPointState.Reached);
                keyPoint.ReachedAt.Should().BeCloseTo(completion.CompletedAt, TimeSpan.FromMilliseconds(1));
            }
        }
    }

    // Only the active periods count: the finished ones add up, and an active session adds the current one
    // until its last activity.
    private static double ExpectedDurationSeconds(TourSession session)
    {
        var accumulated = Stored(session.AccumulatedActiveDuration);
        if (session.Status != TourSessionStatus.Active)
        {
            return accumulated.TotalSeconds;
        }

        var lastActivity = session.LastActivityAt ?? session.ActiveSince;
        return (accumulated + (Stored(lastActivity) - Stored(session.ActiveSince))).TotalSeconds;
    }

    // The database keeps a time to the microsecond and drops the rest, so a seeded time is compared as stored.
    private static DateTime Stored(DateTime time)
    {
        return new DateTime(time.Ticks - time.Ticks % TimeSpan.TicksPerMicrosecond, time.Kind);
    }

    private static TimeSpan Stored(TimeSpan duration)
    {
        return TimeSpan.FromTicks(duration.Ticks - duration.Ticks % TimeSpan.TicksPerMicrosecond);
    }
}
