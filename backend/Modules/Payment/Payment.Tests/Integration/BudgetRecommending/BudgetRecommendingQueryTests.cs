using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.BudgetRecommending;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.BudgetRecommending;

// The third explorer owns Skadarlija, Kalemegdan and the Fortress and has the Synagogue in the cart.
// Of the other tours, Bridges was bought three times, Avala (2000 EC) and Lakeside (free) once each;
// the Mountain and the Gallery were bought only by explorers who refunded them.
public class BudgetRecommendingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/budget-plans";

    public BudgetRecommendingQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Most_bought_tours_the_tourist_neither_owns_nor_has_in_the_cart_are_recommended_first_then_the_cheaper()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        recommendations!.Tours.Select(tour => tour.TourId).Should().Equal(
            TourSeed.PublishedBridgesWithTwoKeyPoints.Id,
            TourSeed.PublishedLakeside.Id,
            TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id);
    }

    [Fact]
    public async Task Tour_that_does_not_fit_in_what_is_left_is_not_recommended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerNearlySpentPlan.Id), JsonOptions);

        recommendations!.Tours.Select(tour => tour.TourId).Should().Equal(
            TourSeed.PublishedBridgesWithTwoKeyPoints.Id,
            TourSeed.PublishedLakeside.Id);
    }

    [Fact]
    public async Task Combination_holds_recommended_tours_that_fit_in_what_is_left_together()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerRoomyPlan.Id), JsonOptions);

        recommendations!.Combination.Select(tour => tour.TourId).Should().Equal(recommendations.Tours.Select(tour => tour.TourId));
        recommendations.CombinationTotal.Should().Be(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Price);
    }

    // Nothing is spent in a plan that has not started, so all of its 1000 EC are left: Avala (2000 EC) does not fit.
    [Fact]
    public async Task Plan_that_starts_later_already_recommends_tours_that_fit_in_its_whole_amount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var recommendations = await client.GetFromJsonAsync<BudgetRecommendationsDto>(RecommendationsUrl(BudgetPlanSeed.ThirdExplorerUpcomingPlan.Id), JsonOptions);

        recommendations!.Tours.Select(tour => tour.TourId).Should().Equal(
            TourSeed.PublishedBridgesWithTwoKeyPoints.Id,
            TourSeed.PublishedLakeside.Id);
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
