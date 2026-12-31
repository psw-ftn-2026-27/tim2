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
    public async Task Published_tours_of_the_author_are_offered_with_their_identifier_name_author_price_and_publishing_time()
    {
        var expected = TourSeed.All
            .Where(tour => tour.AuthorId == WellKnownUsers.Explorer && tour.Status == TourStatus.Published)
            .Select(tour => new PublishedTourSummary(tour.Id, tour.Name, tour.AuthorId, tour.Price, tour.PublishedAt!.Value));
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.GetPublishedToursByAuthorAsync(WellKnownUsers.Explorer);

        // The database keeps microseconds, the seed holds a finer time.
        tours.Should().BeEquivalentTo(expected, options => options
            .Using<DateTime>(context => context.Subject.Should().BeCloseTo(context.Expectation, TimeSpan.FromMilliseconds(1)))
            .WhenTypeIs<DateTime>());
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
    public async Task Authors_tours_of_every_status_come_with_their_shortest_transport_time()
    {
        var author = WellKnownUsers.Explorer;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var durations = await explorationApi.GetTourDurationsByAuthorAsync(author);

        durations.Should().BeEquivalentTo(TourSeed.All
            .Where(tour => tour.AuthorId == author)
            .Select(tour => new TourDuration(tour.Id, tour.TransportTimes.Count == 0 ? null : tour.TransportTimes.Min(time => time.Minutes))));
    }

    [Fact]
    public async Task A_tour_lasts_as_long_as_its_shortest_transport_time()
    {
        var tour = TourSeed.PublishedLakeside;
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var durations = await explorationApi.GetTourDurationsByAuthorAsync(tour.AuthorId);

        durations.Single(duration => duration.TourId == tour.Id).Minutes.Should().Be(tour.TransportTimes.Min(time => time.Minutes));
    }

    [Fact]
    public async Task Published_tours_of_every_author_are_offered()
    {
        var published = TourSeed.All.Where(tour => tour.Status == TourStatus.Published).Select(tour => tour.Id);
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var tours = await explorationApi.GetPublishedToursAsync();

        tours.Select(tour => tour.TourId).Should().BeEquivalentTo(published);
    }

    [Fact]
    public async Task Of_the_given_tours_those_matching_the_tourists_preferences_are_named()
    {
        var preference = TourPreferenceSeed.SecondExplorersHardCarMountains;
        List<Guid> tourIds = [TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedMonasteries.Id, TourSeed.PublishedLakeside.Id];
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var matching = await explorationApi.GetToursMatchingPreferencesAsync(preference.TouristId, tourIds);

        matching.Should().Equal(TourSeed.PublishedExpensiveMountain.Id);
    }

    [Fact]
    public async Task Tourist_without_preferences_has_no_matching_tours()
    {
        var tourIds = TourSeed.All.Select(tour => tour.Id).ToList();
        using var scope = Factory.Services.CreateScope();
        var explorationApi = scope.ServiceProvider.GetRequiredService<IExplorationApi>();

        var matching = await explorationApi.GetToursMatchingPreferencesAsync(WellKnownUsers.FourthExplorer, tourIds);

        matching.Should().BeEmpty();
    }
}
