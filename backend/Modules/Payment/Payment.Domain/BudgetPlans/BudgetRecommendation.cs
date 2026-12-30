namespace Payment.Domain.BudgetPlans;

// Chooses, from the tours the tourist could buy, the ones recommended for a plan and a combination of
// them. A recommended tour fits on its own in what is left; the most bought come first and, among
// equally bought ones, the cheaper. The combination takes the recommended tours in that order and
// skips one that no longer fits, so it prefers the most bought over the most tours.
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
            .OrderByDescending(candidate => candidate.PurchaseCount)
            .ThenBy(candidate => candidate.Price)
            .Take(MaxRecommendations)
            .ToList();

        return new BudgetRecommendationResult(recommended, ChooseCombination(recommended, remaining));
    }

    private static List<BudgetCandidate> ChooseCombination(List<BudgetCandidate> recommended, int remaining)
    {
        var combination = new List<BudgetCandidate>();
        foreach (var candidate in recommended)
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
