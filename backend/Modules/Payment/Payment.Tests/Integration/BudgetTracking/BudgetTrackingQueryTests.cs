using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.BudgetTracking;
using Payment.Domain.BudgetPlans;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.BudgetTracking;

public class BudgetTrackingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/budget-plans";

    public BudgetTrackingQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_sees_only_their_own_plans_the_latest_starting_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var plans = await client.GetFromJsonAsync<List<BudgetPlanDto>>(Url, JsonOptions);

        plans!.Select(plan => plan.Id).Should().Equal(
            BudgetPlanSeed.ThirdExplorerUpcomingPlan.Id,
            BudgetPlanSeed.ThirdExplorerNearlySpentPlan.Id,
            BudgetPlanSeed.ThirdExplorerHalfSpentPlan.Id,
            BudgetPlanSeed.ThirdExplorerRoomyPlan.Id,
            BudgetPlanSeed.ThirdExplorerPastPlan.Id);
    }

    [Fact]
    public async Task Every_purchase_of_the_period_that_is_not_refunded_is_spent_at_its_price_after_the_coupon()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = BudgetPlanSeed.ThirdExplorerRoomyPlan;

        var plans = await client.GetFromJsonAsync<List<BudgetPlanDto>>(Url, JsonOptions);

        var plan = plans!.Single(plan => plan.Id == seeded.Id);
        plan.Spent.Should().Be(BudgetPlanSeed.ThirdExplorerSpentToday);
        plan.Remaining.Should().Be(seeded.Amount - BudgetPlanSeed.ThirdExplorerSpentToday);
        plan.Usage.Should().Be(BudgetUsage.WithinBudget);
    }

    [Fact]
    public async Task Plan_with_more_than_eighty_percent_spent_is_near_its_limit()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var plans = await client.GetFromJsonAsync<List<BudgetPlanDto>>(Url, JsonOptions);

        plans!.Single(plan => plan.Id == BudgetPlanSeed.ThirdExplorerNearlySpentPlan.Id).Usage.Should().Be(BudgetUsage.NearLimit);
    }

    [Fact]
    public async Task Plan_lists_the_purchases_that_count_towards_it_and_not_the_refunded_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var details = await client.GetFromJsonAsync<BudgetPlanDetailsDto>($"{Url}/{BudgetPlanSeed.ThirdExplorerRoomyPlan.Id}", JsonOptions);

        details!.Purchases.Select(purchase => purchase.TourId).Should().BeEquivalentTo([
            TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id,
            TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id,
            TourSeed.PublishedModeratelyPricedFortress.Id]);
    }

    // The roomy plan started ten days ago, so today is its eleventh day and ten days are left.
    [Fact]
    public async Task Plan_shows_the_analysis_of_its_purchases_up_to_today()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = BudgetPlanSeed.ThirdExplorerRoomyPlan;

        var details = await client.GetFromJsonAsync<BudgetPlanDetailsDto>($"{Url}/{seeded.Id}", JsonOptions);

        var analysis = details!.Analysis;
        analysis.PurchaseCount.Should().Be(3);
        analysis.LargestPurchase.Should().Be(TourSeed.PublishedModeratelyPricedFortress.Price - 180);
        analysis.ElapsedDays.Should().Be(11);
        analysis.DaysLeft.Should().Be(10);
        analysis.DailyLimit.Should().Be((seeded.Amount - BudgetPlanSeed.ThirdExplorerSpentToday) / 10);
        analysis.Days.Should().HaveCount(11);
        analysis.Days[^1].SpentByEndOfDay.Should().Be(BudgetPlanSeed.ThirdExplorerSpentToday);
    }

    [Fact]
    public async Task Plan_whose_period_holds_none_of_the_purchases_has_spent_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var details = await client.GetFromJsonAsync<BudgetPlanDetailsDto>($"{Url}/{BudgetPlanSeed.ThirdExplorerPastPlan.Id}", JsonOptions);

        details!.Purchases.Should().BeEmpty();
        details.Plan.Spent.Should().Be(0);
    }

    [Fact]
    public async Task Another_tourists_plan_cannot_be_viewed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync($"{Url}/{BudgetPlanSeed.SecondExplorerPlan.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // 180 EC are left in the nearly spent plan, far more in the roomy one; the past plan does not hold today.
    [Fact]
    public async Task Purchase_warns_about_the_plans_of_today_it_would_take_over_their_budget()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var plans = await client.GetFromJsonAsync<List<BudgetPlanDto>>($"{Url}/exceeded?amount=181", JsonOptions);

        plans!.Select(plan => plan.Id).Should().Equal(BudgetPlanSeed.ThirdExplorerNearlySpentPlan.Id);
    }

    [Fact]
    public async Task Purchase_that_fits_in_every_plan_warns_about_none()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var plans = await client.GetFromJsonAsync<List<BudgetPlanDto>>($"{Url}/exceeded?amount=180", JsonOptions);

        plans.Should().BeEmpty();
    }
}
