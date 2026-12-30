namespace Payment.Domain.BudgetPlans;

// Chooses, from the tours the tourist could buy, the ones recommended for a plan and a combination of
// them. A recommended tour fits on its own in what is left. Those matching the tourist's preferences come
// first, then the most bought, and among equally bought ones the cheaper. A discount plays no part: it
// only lowers the price that has to fit.
public sealed class BudgetRecommendation
{
    public const int MaxRecommendations = 10;
    public const int MaxCombinationSize = 5;

    // A plan that has ended gets nothing; one that has not started yet does, since the tourist plans ahead.
    public BudgetRecommendationResult Recommend(BudgetPlan plan, int spent, IEnumerable<BudgetCandidate> candidates, DateOnly today)
    {
        if (plan.HasEndedBefore(today))
        {
            return new BudgetRecommendationResult([], []);
        }

        var remaining = plan.Remaining(spent);
        var recommended = candidates
            .Where(candidate => candidate.Price <= remaining)
            .OrderByDescending(candidate => candidate.MatchesPreferences)
            .ThenByDescending(candidate => candidate.PurchaseCount)
            .ThenBy(candidate => candidate.Price)
            .Take(MaxRecommendations)
            .ToList();

        return new BudgetRecommendationResult(recommended, ChooseCombination(recommended, remaining));
    }

    // As many recommended tours matching the preferences as fit together, then as many of the others.
    // Taking the cheapest first gets the most tours of a group into the budget, and leaves the most for the next.
    private static List<BudgetCandidate> ChooseCombination(List<BudgetCandidate> recommended, int remaining)
    {
        var combination = new List<BudgetCandidate>();
        var inOrder = recommended
            .OrderByDescending(candidate => candidate.MatchesPreferences)
            .ThenBy(candidate => candidate.Price);
        foreach (var candidate in inOrder)
        {
            if (combination.Count == MaxCombinationSize)
            {
                break;
            }
            if (candidate.Price <= remaining)
            {
                combination.Add(candidate);
                remaining -= candidate.Price;
            }
        }

        return combination;
    }
}
