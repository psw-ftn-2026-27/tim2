using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.BudgetRecommending;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.BudgetRecommending;

// The third explorer owns Skadarlija, Kalemegdan and the Fortress, has the Synagogue and the Gallery in
// the cart and prefers tours about lakes, which only Lakeside (free) is. Of the other tours, Bridges was
// bought three times, Avala (2000 EC) and the Mountain (3000 EC, 2250 EC on today's discount) once each,
// and the free Park walk never. 2680 EC are left in the roomy plan.
public class BudgetRecommendingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/budget-plans";

    public BudgetRecommendingQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tour_matching_the_tourists_preferences_comes_first_then_the_most_bought()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        recommendations!.Tours.Take(4).Select(tour => tour.TourId).Should().Equal(
            TourSeed.PublishedLakeside.Id,
            TourSeed.PublishedBridgesWithTwoKeyPoints.Id,
            TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id,
            TourSeed.PublishedExpensiveMountain.Id);
        recommendations.Tours[0].MatchesPreferences.Should().BeTrue();
    }

    [Fact]
    public async Task Tours_nobody_owns_are_recommended_after_the_bought_ones_cheaper_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        var neverBought = recommendations!.Tours.Skip(4).ToList();
        neverBought.Select(tour => tour.TourId).Should().Contain(TourSeed.PublishedFreeParkWalk.Id);
        neverBought.Should().OnlyContain(tour => tour.PurchaseCount == 0 && !tour.MatchesPreferences);
        neverBought.Select(tour => tour.Price).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Tours_the_tourist_owns_or_has_in_the_cart_are_not_recommended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        recommendations!.Tours.Select(tour => tour.TourId).Should().NotIntersectWith([
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id,
            TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id,
            TourSeed.PublishedModeratelyPricedFortress.Id,
            TourSeed.PublishedSynagogueWithSecretOnVisibleKeyPoint.Id,
            TourSeed.PublishedCheapGallery.Id]);
    }

    // At its full 3000 EC the Mountain would not fit in the 2680 EC left; at 2250 EC it does.
    [Fact]
    public async Task Tour_on_a_discount_is_recommended_at_its_discounted_price_when_only_that_fits()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var mountain = TourSeed.PublishedExpensiveMountain;

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        recommendations!.Tours.Should().ContainSingle(tour => tour.TourId == mountain.Id)
            .Which.Price.Should().Be(DiscountSeed.SecondExplorerActiveMountain.Apply(mountain.Price));
    }

    [Fact]
    public async Task Bought_tour_that_is_no_longer_published_is_not_recommended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        recommendations!.Tours.Select(tour => tour.TourId).Should().NotContain(TourSeed.ArchivedCastle.Id);
    }

    // The second explorer made Lakeside, which another explorer bought.
    [Fact]
    public async Task Tours_the_tourist_made_are_not_recommended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var ownTours = TourSeed.All.Where(tour => tour.AuthorId == WellKnownUsers.SecondExplorer).Select(tour => tour.Id);

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.SecondExplorerPlan.Id), JsonOptions);

        recommendations!.Tours.Should().NotBeEmpty();
        recommendations.Tours.Select(tour => tour.TourId).Should().NotIntersectWith(ownTours);
    }

    // 180 EC are left in the nearly spent plan.
    [Fact]
    public async Task Tour_that_does_not_fit_in_what_is_left_is_not_recommended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerNearlySpentPlan.Id), JsonOptions);

        recommendations!.Tours.Select(tour => tour.TourId).Should().NotContain(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id);
        recommendations.Tours.Should().NotBeEmpty().And.OnlyContain(tour => tour.Price <= 180);
    }

    [Fact]
    public async Task Combination_starts_with_the_preferred_tour_and_fits_in_what_is_left_together()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var remaining = BudgetPlanSeed.ThirdExplorerRoomyPlan.Amount - BudgetPlanSeed.ThirdExplorerSpentToday;

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        recommendations!.Combination[0].TourId.Should().Be(TourSeed.PublishedLakeside.Id);
        recommendations.Combination.Select(tour => tour.TourId).Should().BeSubsetOf(recommendations.Tours.Select(tour => tour.TourId));
        recommendations.CombinationTotal.Should().Be(recommendations.Combination.Sum(tour => tour.Price)).And.BeLessThanOrEqualTo(remaining);
    }

    // Nothing is spent in a plan that has not started, so all of its 1000 EC are left: Avala (2000 EC) does not fit.
    [Fact]
    public async Task Plan_that_starts_later_already_recommends_tours_that_fit_in_its_whole_amount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerUpcomingPlan.Id), JsonOptions);

        recommendations!.Tours.Select(tour => tour.TourId).Should().Contain(TourSeed.PublishedFreeParkWalk.Id)
            .And.NotContain(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id);
    }

    [Fact]
    public async Task Plan_whose_period_is_over_recommends_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerPastPlan.Id), JsonOptions);

        recommendations!.Tours.Should().BeEmpty();
        recommendations.Combination.Should().BeEmpty();
    }

    [Fact]
    public async Task Recommendations_of_another_tourists_plan_cannot_be_viewed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync(RecommendationsUrl(BudgetPlanSeed.SecondExplorerPlan.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static string RecommendationsUrl(Guid planId)
    {
        return $"{Url}/{planId}/recommendations";
    }
}
