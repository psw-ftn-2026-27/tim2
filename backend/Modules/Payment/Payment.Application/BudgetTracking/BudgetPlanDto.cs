using Payment.Domain.BudgetPlans;

namespace Payment.Application.BudgetTracking;

// Remaining is below zero once the budget is exceeded.
public sealed record BudgetPlanDto(Guid Id, string Name, int Amount, DateOnly StartsOn, DateOnly EndsOn, int Spent, int Remaining, BudgetUsage Usage);
