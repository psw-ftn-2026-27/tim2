using FluentAssertions;
using Payment.Domain.BudgetPlans;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.BudgetPlans;

// A plan of 1000 EC for the 30 days of June.
public class BudgetAnalysisTests
{
    private const int Amount = 1000;
    private static readonly DateOnly StartsOn = new(2027, 6, 1);
    private static readonly DateOnly EndsOn = new(2027, 6, 30);

    private readonly BudgetAnalysis _analysis = new();

    [Fact]
    public void Analysis_counts_only_the_purchases_of_the_period_and_finds_the_largest()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn.AddDays(-1), 900), Purchase(StartsOn, 100), Purchase(StartsOn.AddDays(2), 300)];

        var result = _analysis.Analyze(CreatePlan(), purchases, StartsOn.AddDays(9));

        result.Spent.Should().Be(400);
        result.Remaining.Should().Be(600);
        result.PurchaseCount.Should().Be(2);
        result.LargestPurchase.Should().Be(300);
    }

    // 300 EC in the first 10 days is 30 EC a day; kept up for the other 20 days it makes 900 EC.
    [Fact]
    public void Spending_is_projected_to_the_end_of_the_period_at_the_pace_so_far()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn, 300)];

        var result = _analysis.Analyze(CreatePlan(), purchases, StartsOn.AddDays(9));

        result.ElapsedDays.Should().Be(10);
        result.DaysLeft.Should().Be(20);
        result.AveragePerDay.Should().Be(30);
        result.ProjectedSpent.Should().Be(900);
        result.ProjectedUsage.Should().Be(BudgetUsage.NearLimit);
    }

    // 700 EC are left for the 20 days after today, 35 EC a day.
    [Fact]
    public void Daily_limit_spreads_what_is_left_over_the_days_after_today()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn, 300)];

        var result = _analysis.Analyze(CreatePlan(), purchases, StartsOn.AddDays(9));

        result.DailyLimit.Should().Be(35);
    }

    [Fact]
    public void Exceeded_plan_has_no_room_left_for_any_day()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn, 1200)];

        var result = _analysis.Analyze(CreatePlan(), purchases, StartsOn.AddDays(9));

        result.DailyLimit.Should().Be(0);
    }

    [Fact]
    public void Plan_that_has_ended_has_no_daily_limit_and_is_projected_at_what_it_spent()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn, 300)];

        var result = _analysis.Analyze(CreatePlan(), purchases, EndsOn.AddDays(5));

        result.DaysLeft.Should().Be(0);
        result.DailyLimit.Should().BeNull();
        result.ProjectedSpent.Should().Be(300);
    }

    [Fact]
    public void Plan_that_has_not_started_has_its_whole_amount_for_every_day_of_the_period()
    {
        var result = _analysis.Analyze(CreatePlan(), [], StartsOn.AddDays(-3));

        result.ElapsedDays.Should().Be(0);
        result.DaysLeft.Should().Be(30);
        result.DailyLimit.Should().Be(Amount / 30);
        result.Days.Should().BeEmpty();
    }

    [Fact]
    public void Analysis_finds_the_days_the_plan_reached_eighty_percent_and_went_over_its_budget()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn, 500), Purchase(StartsOn.AddDays(3), 300), Purchase(StartsOn.AddDays(6), 201)];

        var result = _analysis.Analyze(CreatePlan(), purchases, StartsOn.AddDays(9));

        result.NearLimitReachedOn.Should().Be(StartsOn.AddDays(3));
        result.ExceededOn.Should().Be(StartsOn.AddDays(6));
    }

    [Fact]
    public void Plan_within_its_budget_has_reached_neither_point()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn, 799)];

        var result = _analysis.Analyze(CreatePlan(), purchases, StartsOn.AddDays(9));

        result.NearLimitReachedOn.Should().BeNull();
        result.ExceededOn.Should().BeNull();
    }

    [Fact]
    public void Each_day_up_to_today_shows_its_purchases_and_what_was_spent_by_its_end()
    {
        List<BudgetPurchase> purchases = [Purchase(StartsOn, 100), Purchase(StartsOn.AddDays(2), 50), Purchase(StartsOn.AddDays(2), 25)];

        var result = _analysis.Analyze(CreatePlan(), purchases, StartsOn.AddDays(2));

        result.Days.Should().Equal(
            new DailySpending(StartsOn, 100, 100),
            new DailySpending(StartsOn.AddDays(1), 0, 100),
            new DailySpending(StartsOn.AddDays(2), 75, 175));
    }

    private static BudgetPlan CreatePlan()
    {
        return new BudgetPlan(WellKnownUsers.Explorer, "Jun", Amount, new BudgetPeriod(StartsOn, EndsOn));
    }

    private static BudgetPurchase Purchase(DateOnly day, int price)
    {
        return new BudgetPurchase(day.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc), price);
    }
}
