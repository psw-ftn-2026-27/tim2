using FluentAssertions;
using Payment.Domain.BudgetPlans;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.BudgetPlans;

public class BudgetPlanTests
{
    private const int Amount = 1000;
    private static readonly DateOnly StartsOn = new(2027, 6, 1);
    private static readonly DateOnly EndsOn = new(2027, 8, 31);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Plan_without_a_name_is_rejected(string name)
    {
        var create = () => new BudgetPlan(WellKnownUsers.Explorer, name, Amount, Period());

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Plan_with_a_name_longer_than_allowed_is_rejected()
    {
        var create = () => new BudgetPlan(WellKnownUsers.Explorer, new string('a', BudgetPlan.MaxNameLength + 1), Amount, Period());

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(BudgetPlan.MaxAmount + 1)]
    public void Plan_without_a_positive_amount_up_to_the_maximum_is_rejected(int amount)
    {
        var create = () => new BudgetPlan(WellKnownUsers.Explorer, "Leto", amount, Period());

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Changing_a_plan_to_an_invalid_amount_keeps_the_previous_values()
    {
        var plan = CreatePlan();

        var change = () => plan.Change("Zima", 0, Period());

        change.Should().Throw<DomainException>();
        plan.Name.Should().Be("Leto");
        plan.Amount.Should().Be(Amount);
    }

    [Fact]
    public void Only_purchases_made_on_days_of_the_period_are_spent()
    {
        var plan = CreatePlan();
        List<BudgetPurchase> purchases =
        [
            new(StartsOn.AddDays(-1).ToDateTime(new TimeOnly(23, 59), DateTimeKind.Utc), 100),
            new(StartsOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), 200),
            new(EndsOn.ToDateTime(new TimeOnly(23, 59), DateTimeKind.Utc), 300),
            new(EndsOn.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), 400),
        ];

        var spent = plan.Spent(purchases);

        spent.Should().Be(500);
    }

    [Theory]
    [InlineData(0, BudgetUsage.WithinBudget)]
    [InlineData(799, BudgetUsage.WithinBudget)]
    [InlineData(800, BudgetUsage.NearLimit)]
    [InlineData(1000, BudgetUsage.NearLimit)]
    [InlineData(1001, BudgetUsage.Exceeded)]
    public void Plan_is_near_its_limit_from_eighty_percent_and_exceeded_only_above_the_whole_amount(int spent, BudgetUsage expected)
    {
        var plan = CreatePlan();

        var usage = plan.Usage(spent);

        usage.Should().Be(expected);
    }

    // 80 % of 101 EC is 80.8 EC: 80 EC is still within the budget, 81 EC is near the limit.
    [Theory]
    [InlineData(80, BudgetUsage.WithinBudget)]
    [InlineData(81, BudgetUsage.NearLimit)]
    public void Eighty_percent_of_an_amount_that_is_not_round_is_not_rounded(int spent, BudgetUsage expected)
    {
        var plan = new BudgetPlan(WellKnownUsers.Explorer, "Leto", 101, Period());

        var usage = plan.Usage(spent);

        usage.Should().Be(expected);
    }

    [Fact]
    public void Plan_of_the_largest_amount_spending_nothing_is_within_its_budget()
    {
        var plan = new BudgetPlan(WellKnownUsers.Explorer, "Leto", BudgetPlan.MaxAmount, Period());

        var usage = plan.Usage(0);

        usage.Should().Be(BudgetUsage.WithinBudget);
    }

    [Fact]
    public void Remaining_amount_falls_below_zero_once_the_budget_is_exceeded()
    {
        var plan = CreatePlan();

        var remaining = plan.Remaining(Amount + 50);

        remaining.Should().Be(-50);
    }

    [Theory]
    [InlineData(100, false)]
    [InlineData(101, true)]
    public void Purchase_exceeds_the_plan_only_when_it_takes_the_spent_amount_above_the_budget(int amount, bool expected)
    {
        var plan = CreatePlan();

        var exceeded = plan.WouldBeExceededBy(amount, 900, StartsOn);

        exceeded.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Purchase_does_not_exceed_a_plan_already_over_its_budget(int amount)
    {
        var plan = CreatePlan();

        var exceeded = plan.WouldBeExceededBy(amount, Amount + 50, StartsOn);

        exceeded.Should().BeFalse();
    }

    [Fact]
    public void Purchase_on_a_day_outside_the_period_never_exceeds_the_plan()
    {
        var plan = CreatePlan();

        var exceeded = plan.WouldBeExceededBy(5000, 0, EndsOn.AddDays(1));

        exceeded.Should().BeFalse();
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void Plan_has_ended_only_once_its_last_day_is_over(int daysAfterEnd, bool expected)
    {
        var plan = CreatePlan();

        var hasEnded = plan.HasEndedBefore(EndsOn.AddDays(daysAfterEnd));

        hasEnded.Should().Be(expected);
    }

    [Fact]
    public void Plan_that_has_not_started_yet_has_not_ended()
    {
        var plan = CreatePlan();

        var hasEnded = plan.HasEndedBefore(StartsOn.AddDays(-30));

        hasEnded.Should().BeFalse();
    }

    [Theory]
    [InlineData(700, 100, BudgetUsage.NearLimit)]
    [InlineData(700, 301, BudgetUsage.Exceeded)]
    [InlineData(900, 101, BudgetUsage.Exceeded)]
    public void Purchase_that_takes_the_plan_to_a_threshold_reaches_it(int spentBefore, int price, BudgetUsage reached)
    {
        var usage = CreatePlan().UsageReachedBy([Purchase(StartsOn, spentBefore)], [Purchase(StartsOn.AddDays(1), price)]);

        usage.Should().Be(reached);
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(800, 100)]
    [InlineData(900, 100)]
    [InlineData(1100, 50)]
    public void Purchase_that_leaves_the_status_as_it_was_reaches_nothing(int spentBefore, int price)
    {
        var usage = CreatePlan().UsageReachedBy([Purchase(StartsOn, spentBefore)], [Purchase(StartsOn.AddDays(1), price)]);

        usage.Should().BeNull();
    }

    [Fact]
    public void Purchase_outside_the_period_reaches_nothing()
    {
        var usage = CreatePlan().UsageReachedBy([Purchase(StartsOn, 700)], [Purchase(EndsOn.AddDays(1), 500)]);

        usage.Should().BeNull();
    }

    private static BudgetPurchase Purchase(DateOnly day, int price)
    {
        return new BudgetPurchase(day.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc), price);
    }

    private static BudgetPeriod Period()
    {
        return new BudgetPeriod(StartsOn, EndsOn);
    }

    private static BudgetPlan CreatePlan()
    {
        return new BudgetPlan(WellKnownUsers.Explorer, "Leto", Amount, Period());
    }
}
