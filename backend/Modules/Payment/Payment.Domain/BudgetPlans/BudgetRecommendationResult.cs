namespace Payment.Domain.BudgetPlans;

public sealed record BudgetRecommendationResult(List<BudgetCandidate> Tours, List<BudgetCandidate> Combination);
