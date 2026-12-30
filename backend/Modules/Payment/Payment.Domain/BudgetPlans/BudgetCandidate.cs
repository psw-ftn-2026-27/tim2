namespace Payment.Domain.BudgetPlans;

// A tour that could be recommended for a budget: the price it costs today and how many explorers own it.
public sealed record BudgetCandidate(Guid TourId, int Price, int PurchaseCount);
