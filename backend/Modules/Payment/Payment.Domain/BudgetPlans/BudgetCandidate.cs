namespace Payment.Domain.BudgetPlans;

// A tour that could be recommended for a budget: the price it costs today, how many explorers own it
// and whether it matches the tourist's tour preferences.
public sealed record BudgetCandidate(Guid TourId, int Price, int PurchaseCount, bool MatchesPreferences);
