namespace Payment.Domain.BudgetPlans;

// The order matters: from WithinBudget up to Exceeded, BudgetPlan.UsageReachedBy compares the values
// to tell that a purchase moved a plan up. A new value goes where it belongs in that order.
public enum BudgetUsage
{
    WithinBudget,
    // At least BudgetPlan.NearLimitPercent of the amount is spent, but not more than all of it.
    NearLimit,
    Exceeded
}
