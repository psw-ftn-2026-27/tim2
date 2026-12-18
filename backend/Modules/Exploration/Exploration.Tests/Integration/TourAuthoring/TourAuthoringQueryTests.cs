using System.Net.Http.Json;
using Exploration.Application.TourAuthoring;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourAuthoring;

public class TourAuthoringQueryTests : BaseIntegrationTest
{
    public TourAuthoringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_lists_only_their_own_tours()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        tours.Should().HaveCount(TourSeed.All.Count(tour => tour.AuthorId == WellKnownUsers.Explorer));
        tours.Should().OnlyContain(tour => tour.AuthorId == WellKnownUsers.Explorer);
        tours.Should().NotContain(tour => tour.Id == TourSeed.SecondExplorersTrail.Id);
    }

    [Fact]
    public async Task Tour_with_mixed_sessions_counts_all_its_sessions_and_rates_completion_only_among_completed_and_abandoned_ones()
    {
        var tour = TourSeed.ArchivedZrenjaninWithMixedSessions;
        var sessions = SessionsOf(tour);
        var completed = sessions.Count(session => session.Status == TourSessionStatus.Completed);
        var abandoned = sessions.Count(session => session.Status == TourSessionStatus.Abandoned);
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        var authoredTour = tours!.Single(authored => authored.Id == tour.Id);
        authoredTour.TotalSessions.Should().Be(sessions.Count);
        authoredTour.CompletionRate.Should().BeApproximately(completed * 100.0 / (completed + abandoned), 0.000001);
    }

    [Fact]
    public async Task Tour_with_only_active_sessions_counts_them_all_and_has_no_completion_rate()
    {
        var tour = TourSeed.ArchivedSuboticaWithOnlyActiveSessions;
        var sessions = SessionsOf(tour);
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        var authoredTour = tours!.Single(authored => authored.Id == tour.Id);
        authoredTour.TotalSessions.Should().Be(sessions.Count(session => session.Status == TourSessionStatus.Active));
        authoredTour.CompletionRate.Should().BeNull();
    }

    [Fact]
    public async Task Tour_with_only_abandoned_sessions_has_a_completion_rate_of_zero()
    {
        var tour = TourSeed.ArchivedVrsacWithSessionsAbandonedBeforeFirstKeyPoint;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        tours!.Single(authored => authored.Id == tour.Id).CompletionRate.Should().Be(0);
    }

    [Fact]
    public async Task Draft_tour_has_neither_a_session_count_nor_a_completion_rate()
    {
        var tour = TourSeed.DraftOldTownWithThreeKeyPoints;
        var client = Factory.CreateClientFor(tour.AuthorId, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        var authoredTour = tours!.Single(authored => authored.Id == tour.Id);
        authoredTour.TotalSessions.Should().BeNull();
        authoredTour.CompletionRate.Should().BeNull();
    }

    [Fact]
    public async Task Tour_with_reviews_has_the_average_of_its_ratings_while_a_published_tour_without_reviews_and_a_draft_have_none()
    {
        var reviewed = TourSeed.PublishedLakeside;
        var unreviewed = TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade;
        var draft = TourSeed.SecondExplorersDraftMarketWithTwoKeyPoints;
        var expectedAverage = TourReviewSeed.All.Where(review => review.TourId == reviewed.Id).Average(review => review.Rating);
        var client = Factory.CreateClientFor(reviewed.AuthorId, "explorer");

        var tours = await client.GetFromJsonAsync<List<AuthoredTourDto>>("/api/exploration/tours/mine", JsonOptions);

        tours!.Single(authored => authored.Id == reviewed.Id).AverageRating.Should().Be(expectedAverage);
        tours!.Single(authored => authored.Id == unreviewed.Id).AverageRating.Should().BeNull();
        tours!.Single(authored => authored.Id == draft.Id).AverageRating.Should().BeNull();
    }

    private static List<TourSession> SessionsOf(Tour tour)
    {
        return TourSessionSeed.All.Where(session => session.TourId == tour.Id).ToList();
    }
}
