using FluentAssertions;
using Payment.Domain.BudgetPlans;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.BudgetPlans;

public class BudgetRecommendationTests
{
    private const int Amount = 1000;
    private static readonly DateOnly StartsOn = new(2027, 6, 1);
    private static readonly DateOnly EndsOn = new(2027, 6, 30);

    private readonly BudgetRecommendation _recommendation = new();

    [Fact]
    public void Only_tours_that_each_fit_in_what_is_left_are_recommended()
    {
        var fitting = Candidate(400, 1);
        var tooExpensive = Candidate(401, 9);

        var result = _recommendation.Recommend(CreatePlan(), 600, [fitting, tooExpensive], StartsOn);

        result.Tours.Should().Equal(fitting);
    }

    [Fact]
    public void Most_bought_tours_come_first_and_among_equally_bought_the_cheaper()
    {
        var onceBoughtExpensive = Candidate(300, 1);
        var onceBoughtCheap = Candidate(100, 1);
        var mostBought = Candidate(500, 4);

        var result = _recommendation.Recommend(CreatePlan(), 0, [onceBoughtExpensive, onceBoughtCheap, mostBought], StartsOn);

        result.Tours.Should().Equal(mostBought, onceBoughtCheap, onceBoughtExpensive);
    }

    [Fact]
    public void At_most_ten_tours_are_recommended()
    {
        var candidates = Enumerable.Range(0, BudgetRecommendation.MaxRecommendations + 1).Select(_ => Candidate(10, 1)).ToList();

        var result = _recommendation.Recommend(CreatePlan(), 0, candidates, StartsOn);

        result.Tours.Should().HaveCount(BudgetRecommendation.MaxRecommendations);
    }

    [Fact]
    public void Tours_matching_the_preferences_come_before_the_more_bought()
    {
        var mostBought = Candidate(100, 9);
        var preferred = Candidate(500, 0, matchesPreferences: true);

        var result = _recommendation.Recommend(CreatePlan(), 0, [mostBought, preferred], StartsOn);

        result.Tours.Should().Equal(preferred, mostBought);
    }

    [Fact]
    public void Tours_matching_the_preferences_are_ordered_by_purchases_and_among_equally_bought_by_price()
    {
        var onceBoughtExpensive = Candidate(300, 1, matchesPreferences: true);
        var onceBoughtCheap = Candidate(100, 1, matchesPreferences: true);
        var mostBought = Candidate(500, 3, matchesPreferences: true);

        var result = _recommendation.Recommend(CreatePlan(), 0, [onceBoughtExpensive, onceBoughtCheap, mostBought], StartsOn);

        result.Tours.Should().Equal(mostBought, onceBoughtCheap, onceBoughtExpensive);
    }

    // 900 EC are left: the two cheaper tours fit together, the most bought one only on its own.
    [Fact]
    public void Combination_holds_as_many_tours_as_fit_together_cheapest_first()
    {
        var mostBought = Candidate(800, 5);
        var cheap = Candidate(300, 1);
        var cheaper = Candidate(200, 1);

        var result = _recommendation.Recommend(CreatePlan(), 100, [mostBought, cheap, cheaper], StartsOn);

        result.Combination.Should().Equal(cheaper, cheap);
    }

    // 900 EC are left: the cheap tours would make three, but both preferred ones go in first.
    [Fact]
    public void Combination_takes_as_many_tours_matching_the_preferences_as_fit_before_the_others()
    {
        var preferred = Candidate(400, 0, matchesPreferences: true);
        var otherPreferred = Candidate(450, 0, matchesPreferences: true);
        var cheap = Candidate(100, 1);
        var cheaper = Candidate(50, 1);
        var cheapest = Candidate(10, 1);

        var result = _recommendation.Recommend(CreatePlan(), 100, [preferred, otherPreferred, cheap, cheaper, cheapest], StartsOn);

        result.Combination.Should().Equal(preferred, otherPreferred, cheapest);
    }

    [Fact]
    public void Combination_has_at_most_five_tours()
    {
        var candidates = Enumerable.Range(0, BudgetRecommendation.MaxCombinationSize + 1).Select(_ => Candidate(10, 1)).ToList();

        var result = _recommendation.Recommend(CreatePlan(), 0, candidates, StartsOn);

        result.Combination.Should().HaveCount(BudgetRecommendation.MaxCombinationSize);
    }

    [Fact]
    public void Plan_that_has_not_started_yet_already_gets_recommendations()
    {
        var candidate = Candidate(100, 1);

        var result = _recommendation.Recommend(CreatePlan(), 0, [candidate], StartsOn.AddDays(-20));

        result.Tours.Should().Equal(candidate);
    }

    [Fact]
    public void Plan_that_has_ended_gets_no_recommendations_and_no_combination()
    {
        var result = _recommendation.Recommend(CreatePlan(), 0, [Candidate(100, 1)], EndsOn.AddDays(1));

        result.Tours.Should().BeEmpty();
        result.Combination.Should().BeEmpty();
    }

    private static BudgetPlan CreatePlan()
    {
        return new BudgetPlan(WellKnownUsers.Explorer, "Leto", Amount, new BudgetPeriod(StartsOn, EndsOn));
    }

    private static BudgetCandidate Candidate(int price, int purchaseCount, bool matchesPreferences = false)
    {
        return new BudgetCandidate(Guid.NewGuid(), price, purchaseCount, matchesPreferences);
    }
}
