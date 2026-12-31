using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Payment.Application.BudgetPlanning;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.BudgetPlanning;

public class BudgetPlanningCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/budget-plans";
    private static readonly DateOnly StartsOn = new(2027, 6, 1);
    private static readonly DateOnly EndsOn = new(2027, 8, 31);

    public BudgetPlanningCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Making_a_budget_plan_saves_it_for_the_tourist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(Url, new CreateBudgetPlanDto("Leto", 3000, StartsOn, EndsOn));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var planId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var plan = assertContext.BudgetPlans.Single(plan => plan.Id == planId);
        plan.TouristId.Should().Be(WellKnownUsers.Explorer);
        plan.Name.Should().Be("Leto");
        plan.Amount.Should().Be(3000);
        plan.Period.StartsOn.Should().Be(StartsOn);
        plan.Period.EndsOn.Should().Be(EndsOn);
    }

    [Fact]
    public async Task Making_a_plan_with_a_period_longer_than_a_year_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var planCount = CountPlans();

        var response = await client.PostAsJsonAsync(Url, new CreateBudgetPlanDto("Leto", 3000, StartsOn, StartsOn.AddDays(366)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        CountPlans().Should().Be(planCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_make_a_budget_plan()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, new CreateBudgetPlanDto("Leto", 3000, StartsOn, EndsOn));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_make_a_budget_plan()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(Url, new CreateBudgetPlanDto("Leto", 3000, StartsOn, EndsOn));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Changing_a_plan_saves_its_new_name_amount_and_period()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = BudgetPlanSeed.ThirdExplorerPastPlan;

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", new UpdateBudgetPlanDto("Proleće", 1500, StartsOn, EndsOn));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var plan = assertContext.BudgetPlans.Single(plan => plan.Id == seeded.Id);
        plan.Name.Should().Be("Proleće");
        plan.Amount.Should().Be(1500);
        plan.Period.StartsOn.Should().Be(StartsOn);
        plan.Period.EndsOn.Should().Be(EndsOn);
    }

    [Fact]
    public async Task Changing_a_plan_to_a_non_positive_amount_is_rejected_and_the_plan_stays_as_it_was()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = BudgetPlanSeed.ThirdExplorerPastPlan;

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", new UpdateBudgetPlanDto("Proleće", 0, StartsOn, EndsOn));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.BudgetPlans.Single(plan => plan.Id == seeded.Id).Amount.Should().Be(seeded.Amount);
    }

    [Fact]
    public async Task Changing_another_tourists_plan_is_rejected_and_the_plan_stays_as_it_was()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = BudgetPlanSeed.SecondExplorerPlan;

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", new UpdateBudgetPlanDto("Tuđi", 1, StartsOn, EndsOn));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.BudgetPlans.Single(plan => plan.Id == seeded.Id).Name.Should().Be(seeded.Name);
    }

    [Fact]
    public async Task Deleting_a_plan_removes_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = BudgetPlanSeed.ThirdExplorerPastPlan;

        var response = await client.DeleteAsync($"{Url}/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.BudgetPlans.Any(plan => plan.Id == seeded.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Deleting_another_tourists_plan_is_rejected_and_the_plan_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = BudgetPlanSeed.SecondExplorerPlan;

        var response = await client.DeleteAsync($"{Url}/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.BudgetPlans.Any(plan => plan.Id == seeded.Id).Should().BeTrue();
    }

    private int CountPlans()
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        return context.BudgetPlans.Count();
    }
}
