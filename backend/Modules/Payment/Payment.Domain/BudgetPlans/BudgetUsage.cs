namespace Payment.Domain.BudgetPlans;

public enum BudgetUsage
{
    WithinBudget,
    // At least BudgetPlan.NearLimitPercent of the amount is spent, but not more than all of it.
    NearLimit,
    Exceeded
}
