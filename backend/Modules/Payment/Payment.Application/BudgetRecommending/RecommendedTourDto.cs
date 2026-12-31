namespace Payment.Application.BudgetRecommending;

// Price is what the tour costs today; PurchaseCount is how many explorers own it.
public sealed record RecommendedTourDto(Guid TourId, string Name, int Price, int PurchaseCount, bool MatchesPreferences);
