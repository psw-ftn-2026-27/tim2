using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourStatistics;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourStatistics;

public class TourStatisticsQueryTests : BaseIntegrationTest
{
    // Expected durations are computed from seeded durations cut to the microsecond, as the database stores them,
    // so only floating point noise is tolerated and a formula that is off by a microsecond fails.
    private const double SecondsTolerance = 0.000000001;

    public TourStatisticsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Statistics_of_a_tour_with_mixed_sessions_count_only_its_sessions_and_average_only_completed_ones()
    {
        var tour = TourSeed.ArchivedZrenjaninWithMixedSessions;
        var sessions = SessionsOf(tour);
        var completed = sessions.Where(session => session.Status == TourSessionStatus.Completed).ToList();
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"/api/exploration/tours/{tour.Id}/statistics", JsonOptions);

        statistics!.TourName.Should().Be(tour.Name);
        statistics.StartedCount.Should().Be(sessions.Count);
        statistics.CompletedCount.Should().Be(completed.Count);
        statistics.AbandonedCount.Should().Be(sessions.Count(session => session.Status == TourSessionStatus.Abandoned));
        statistics.ActiveCount.Should().Be(sessions.Count(session => session.Status == TourSessionStatus.Active));
        statistics.AverageCompletionSeconds.Should().BeApproximately(
            completed.Average(session => Stored(session.AccumulatedActiveDuration).TotalSeconds), SecondsTolerance);
    }

    [Fact]
    public async Task Statistics_of_a_tour_with_mixed_sessions_count_arrivals_at_each_key_point_only_from_sessions_with_a_known_outcome()
    {
        var tour = TourSeed.ArchivedZrenjaninWithMixedSessions;
        var finished = SessionsOf(tour).Where(session => session.Status != TourSessionStatus.Active).ToList();
        var keyPoints = tour.KeyPoints.OrderBy(keyPoint => keyPoint.Order).ToList();
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"/api/exploration/tours/{tour.Id}/statistics", JsonOptions);

        statistics!.KeyPoints.Select(keyPoint => keyPoint.Id).Should().Equal(keyPoints.Select(keyPoint => keyPoint.Id));
        foreach (var keyPoint in keyPoints)
        {
            var arrived = finished.Where(session => session.CompletedKeyPoints.Any(completion => completion.KeyPointId == keyPoint.Id)).ToList();
            var keyPointStatistics = statistics.KeyPoints.Single(statistic => statistic.Id == keyPoint.Id);
            keyPointStatistics.ArrivalCount.Should().Be(arrived.Count);
            keyPointStatistics.ArrivalPercentage.Should().BeApproximately(arrived.Count * 100.0 / finished.Count, 0.000001);
            keyPointStatistics.AverageSecondsFromPreviousKeyPoint.Should().BeApproximately(
                arrived.Average(session => SecondsFromPreviousCompletion(session, keyPoint)), SecondsTolerance);
        }
    }

    [Fact]
    public async Task Statistics_of_a_tour_with_mixed_sessions_mark_every_tied_key_point_where_most_tourists_left_and_count_those_who_left_before_the_first()
    {
        var tour = TourSeed.ArchivedZrenjaninWithMixedSessions;
        var expectedMarked = new[]
        {
            TourSessionSeed.SixthExplorersZrenjaninAbandonedAfterFirstKeyPoint.CompletedKeyPoints[^1].KeyPointId,
            TourSessionSeed.SeventhExplorersZrenjaninAbandonedAfterSecondKeyPoint.CompletedKeyPoints[^1].KeyPointId
        };
        var abandonedBeforeFirst = SessionsOf(tour)
            .Count(session => session.Status == TourSessionStatus.Abandoned && session.CompletedKeyPoints.Count == 0);
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"/api/exploration/tours/{tour.Id}/statistics", JsonOptions);

        statistics!.KeyPoints.Where(keyPoint => keyPoint.IsMostCommonAbandonmentPoint).Select(keyPoint => keyPoint.Id)
            .Should().BeEquivalentTo(expectedMarked);
        statistics.AbandonedBeforeFirstKeyPointCount.Should().Be(abandonedBeforeFirst);
    }

    [Fact]
    public async Task Statistics_of_a_tour_with_only_active_sessions_have_no_percentages_or_averages_and_mark_no_key_point()
    {
        var tour = TourSeed.ArchivedSuboticaWithOnlyActiveSessions;
        var sessions = SessionsOf(tour);
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"/api/exploration/tours/{tour.Id}/statistics", JsonOptions);

        statistics!.ActiveCount.Should().Be(sessions.Count);
        statistics.StartedCount.Should().Be(sessions.Count);
        statistics.AverageCompletionSeconds.Should().BeNull();
        statistics.KeyPoints.Should().HaveCount(tour.KeyPoints.Count);
        statistics.KeyPoints.Should().OnlyContain(keyPoint =>
            keyPoint.ArrivalCount == 0
            && keyPoint.ArrivalPercentage == null
            && keyPoint.AverageSecondsFromPreviousKeyPoint == null
            && !keyPoint.IsMostCommonAbandonmentPoint);
    }

    [Fact]
    public async Task Statistics_of_a_tour_whose_sessions_were_all_left_before_the_first_key_point_show_no_arrivals_and_count_them_all_as_left_before_the_first()
    {
        var tour = TourSeed.ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint;
        var sessions = SessionsOf(tour);
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"/api/exploration/tours/{tour.Id}/statistics", JsonOptions);

        statistics!.AbandonedCount.Should().Be(sessions.Count);
        statistics.AbandonedBeforeFirstKeyPointCount.Should().Be(sessions.Count);
        statistics.AverageCompletionSeconds.Should().BeNull();
        statistics.KeyPoints.Should().HaveCount(tour.KeyPoints.Count);
        statistics.KeyPoints.Should().OnlyContain(keyPoint =>
            keyPoint.ArrivalCount == 0
            && keyPoint.ArrivalPercentage == 0
            && keyPoint.AverageSecondsFromPreviousKeyPoint == null
            && !keyPoint.IsMostCommonAbandonmentPoint);
    }

    [Fact]
    public async Task Statistics_of_a_tour_with_reviews_average_only_its_ratings_overall_and_in_the_current_month()
    {
        var tour = TourSeed.PublishedLakeside;
        var expectedAverage = TourReviewSeed.All.Where(review => review.TourId == tour.Id).Average(review => review.Rating);
        var now = DateTime.UtcNow;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"/api/exploration/tours/{tour.Id}/statistics", JsonOptions);

        statistics!.AverageRating.Should().Be(expectedAverage);
        statistics.MonthlyRatings.Should().ContainSingle(month => month.Year == now.Year && month.Month == now.Month)
            .Which.AverageRating.Should().Be(expectedAverage);
    }

    [Fact]
    public async Task Statistics_of_a_published_tour_without_reviews_have_no_average_rating_and_no_value_for_the_current_month()
    {
        var tour = TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade;
        var now = DateTime.UtcNow;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"/api/exploration/tours/{tour.Id}/statistics", JsonOptions);

        statistics!.AverageRating.Should().BeNull();
        statistics.MonthlyRatings.Should().ContainSingle(month => month.Year == now.Year && month.Month == now.Month)
            .Which.AverageRating.Should().BeNull();
    }

    [Fact]
    public async Task Author_does_not_get_the_statistics_of_another_authors_tour()
    {
        var othersTour = TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/{othersTour.Id}/statistics");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_tour_statistics()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/exploration/tours/{TourSeed.ArchivedZrenjaninWithMixedSessions.Id}/statistics");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_tour_statistics()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/exploration/tours/{TourSeed.ArchivedZrenjaninWithMixedSessions.Id}/statistics");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static List<TourSession> SessionsOf(Tour tour)
    {
        return TourSessionSeed.All.Where(session => session.TourId == tour.Id).ToList();
    }

    // Tourists reach key points in the author's order, so the completion before this one belongs to the previous key point.
    // The time between them is the difference of the durations they kept; the first one is measured from the start,
    // where the duration is zero.
    private static double SecondsFromPreviousCompletion(TourSession session, KeyPoint keyPoint)
    {
        var index = session.CompletedKeyPoints.ToList().FindIndex(completion => completion.KeyPointId == keyPoint.Id);
        var previousDuration = index == 0 ? TimeSpan.Zero : session.CompletedKeyPoints[index - 1].ActiveDurationAtCompletion!.Value;
        return (session.CompletedKeyPoints[index].ActiveDurationAtCompletion!.Value - previousDuration).TotalSeconds;
    }

    // The database keeps a duration to the microsecond and drops the rest, so a seeded duration is compared as stored.
    private static TimeSpan Stored(TimeSpan duration)
    {
        return TimeSpan.FromTicks(duration.Ticks - duration.Ticks % TimeSpan.TicksPerMicrosecond);
    }
}
