namespace Payment.Application.BudgetPlanning;

public sealed record CreateBudgetPlanDto(string Name, int Amount, DateOnly StartsOn, DateOnly EndsOn);
