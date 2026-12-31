namespace Payment.Application.BudgetRecommending;

// Tours lists the recommended tours that each fit in what is left of the budget, the most bought first;
// Combination is up to five of them that fit in it together.
public sealed record BudgetRecommendationsDto(List<RecommendedTourDto> Tours, List<RecommendedTourDto> Combination, int CombinationTotal);
