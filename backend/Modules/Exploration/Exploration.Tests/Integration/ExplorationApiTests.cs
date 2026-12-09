using Exploration.Contracts;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration;

public sealed class ExplorationApiTests : BaseIntegrationTest
{
    public ExplorationApiTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Published_tours_of_the_author_are_offered_with_their_identifier_name_author_and_price()
    {
        var expected = TourSeed.All
            .Where(tour => tour.AuthorId == WellKnownUsers.Explorer && tour.Status == TourStatus.Published)
            .Select(tour => new PublishedTourSummary(tour.Id, tour.Name, tour.AuthorId, tour.Price));
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.GetPublishedToursByAuthorAsync(WellKnownUsers.Explorer);

        tours.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Draft_and_archived_tours_of_the_author_are_not_offered()
    {
        var unpublished = TourSeed.All
            .Where(tour => tour.AuthorId == WellKnownUsers.Explorer && tour.Status != TourStatus.Published)
            .Select(tour => tour.Id);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.GetPublishedToursByAuthorAsync(WellKnownUsers.Explorer);

        tours.Select(tour => tour.TourId).Should().NotIntersectWith(unpublished);
    }

    [Fact]
    public async Task Tours_of_another_author_are_not_offered()
    {
        var othersTours = TourSeed.All
            .Where(tour => tour.AuthorId != WellKnownUsers.Explorer)
            .Select(tour => tour.Id);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.GetPublishedToursByAuthorAsync(WellKnownUsers.Explorer);

        tours.Select(tour => tour.TourId).Should().NotIntersectWith(othersTours);
    }

    [Fact]
    public async Task Author_without_published_tours_is_offered_no_tours()
    {
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.GetPublishedToursByAuthorAsync(WellKnownUsers.Administrator);

        tours.Should().BeEmpty();
    }

    [Fact]
    public async Task A_tour_the_tourist_is_on_is_started()
    {
        var session = TourSessionSeed.ExplorersActiveFortressUnderground;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var started = await explorationApi.GetStartedTourIdsAsync(session.TouristId, [session.TourId]);

        started.Should().Equal(session.TourId);
    }

    [Fact]
    public async Task A_tour_the_tourist_has_completed_is_started()
    {
        var session = TourSessionSeed.BuyersCompletedKalemegdan;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var started = await explorationApi.GetStartedTourIdsAsync(session.TouristId, [session.TourId]);

        started.Should().Equal(session.TourId);
    }

    [Fact]
    public async Task A_tour_only_another_tourist_has_a_session_of_is_not_started()
    {
        var othersSession = TourSessionSeed.BuyersCompletedKalemegdan;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var started = await explorationApi.GetStartedTourIdsAsync(WellKnownUsers.Explorer, [othersSession.TourId]);

        started.Should().BeEmpty();
    }

    [Fact]
    public async Task A_tour_lasts_as_long_as_its_shortest_transport_time()
    {
        var tour = TourSeed.PublishedLakeside;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var durations = await explorationApi.GetTourDurationsAsync([tour.Id]);

        durations.Should().Equal(new TourDuration(tour.Id, tour.TransportTimes.Min(time => time.Minutes)));
    }

    [Fact]
    public async Task An_archived_tour_still_has_a_duration_and_an_unknown_tour_has_none()
    {
        var archived = TourSeed.ArchivedCastle;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var durations = await explorationApi.GetTourDurationsAsync([archived.Id, Guid.NewGuid()]);

        durations.Should().Equal(new TourDuration(archived.Id, archived.TransportTimes.Single().Minutes));
    }
}
