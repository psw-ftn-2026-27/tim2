namespace Payment.Domain.BudgetPlans;

// What a plan had spent by the end of a day of its period, that day's purchases included.
public sealed record DailySpending(DateOnly Day, int Spent, int SpentByEndOfDay);
