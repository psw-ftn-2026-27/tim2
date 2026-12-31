namespace Payment.Application.BudgetPlanning;

public sealed record UpdateBudgetPlanDto(string Name, int Amount, DateOnly StartsOn, DateOnly EndsOn);
