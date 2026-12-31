using Payment.Domain.BudgetPlans;

namespace Payment.Application.BudgetTracking;

// AveragePerDay, ProjectedSpent and DailyLimit are whole EC, rounded down. DailyLimit is null once
// no day of the period is left; NearLimitReachedOn and ExceededOn are null until the plan gets there.
// Days holds one entry for each day of the period up to today.
public sealed record BudgetAnalysisDto(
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
    List<DailySpendingDto> Days);
