namespace Payment.Domain.BudgetPlans;

// What BudgetAnalysis derives from a plan and its purchases. AveragePerDay, ProjectedSpent and
// DailyLimit are whole EC, rounded down. DailyLimit is null once no day of the period is left;
// NearLimitReachedOn and ExceededOn are null while the plan has not reached that point.
public sealed record BudgetAnalysisResult(
    int Spent,
    int Remaining,
    BudgetUsage Usage,
    int PurchaseCount,
    int LargestPurchase,
    int ElapsedDays,
    int DaysLeft,
    int AveragePerDay,
    int ProjectedSpent,
    BudgetUsage ProjectedUsage,
    int? DailyLimit,
    DateOnly? NearLimitReachedOn,
    DateOnly? ExceededOn,
    List<DailySpending> Days);
