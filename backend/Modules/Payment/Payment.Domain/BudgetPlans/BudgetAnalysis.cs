namespace Payment.Domain.BudgetPlans;

// Derives the analytics of one plan from the purchases of its tourist: what is spent, how fast, where
// the spending is heading by the end of the period, how much may still be spent per day, and on which
// days the plan reached 80 % and went over its budget. Only the purchases the plan counts are used.
public sealed class BudgetAnalysis
{
    public BudgetAnalysisResult Analyze(BudgetPlan plan, IEnumerable<BudgetPurchase> purchases, DateOnly today)
    {
        var counted = purchases.Where(purchase => plan.Counts(purchase.PurchasedAt)).ToList();
        var spent = counted.Sum(purchase => purchase.Price);
        var remaining = plan.Remaining(spent);
        var (elapsedDays, daysLeft) = SplitPeriod(plan.Period, today);

        var averagePerDay = elapsedDays == 0 ? 0 : spent / elapsedDays;
        // The pace so far, kept up for the days that are left; before the plan starts nothing is known about it.
        var projectedSpent = elapsedDays == 0 ? spent : spent + (int)((long)spent * daysLeft / elapsedDays);
        int? dailyLimit = daysLeft == 0 ? null : Math.Max(0, remaining) / daysLeft;

        var days = SpendingByDay(plan.Period, counted, elapsedDays);

        return new BudgetAnalysisResult(
            spent,
            remaining,
            plan.Usage(spent),
            counted.Count,
            counted.Count == 0 ? 0 : counted.Max(purchase => purchase.Price),
            elapsedDays,
            daysLeft,
            averagePerDay,
            projectedSpent,
            plan.Usage(projectedSpent),
            dailyLimit,
            days.FirstOrDefault(day => plan.Usage(day.SpentByEndOfDay) != BudgetUsage.WithinBudget)?.Day,
            days.FirstOrDefault(day => plan.Usage(day.SpentByEndOfDay) == BudgetUsage.Exceeded)?.Day,
            days);
    }

    // Days of the period up to and including today, and the days after today. A plan that has not
    // started has every day left; one that has ended has none.
    private static (int ElapsedDays, int DaysLeft) SplitPeriod(BudgetPeriod period, DateOnly today)
    {
        if (today < period.StartsOn)
        {
            return (0, period.DurationDays());
        }
        if (today > period.EndsOn)
        {
            return (period.DurationDays(), 0);
        }

        return (today.DayNumber - period.StartsOn.DayNumber + 1, period.EndsOn.DayNumber - today.DayNumber);
    }

    // One entry for each day of the period that has passed, today included.
    private static List<DailySpending> SpendingByDay(BudgetPeriod period, List<BudgetPurchase> counted, int elapsedDays)
    {
        var days = new List<DailySpending>();
        var spentByEndOfDay = 0;
        for (var offset = 0; offset < elapsedDays; offset++)
        {
            var day = period.StartsOn.AddDays(offset);
            var spent = counted.Where(purchase => DateOnly.FromDateTime(purchase.PurchasedAt) == day).Sum(purchase => purchase.Price);
            spentByEndOfDay += spent;
            days.Add(new DailySpending(day, spent, spentByEndOfDay));
        }

        return days;
    }
}
