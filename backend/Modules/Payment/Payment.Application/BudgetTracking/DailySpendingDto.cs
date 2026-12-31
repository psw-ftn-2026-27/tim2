namespace Payment.Application.BudgetTracking;

public sealed record DailySpendingDto(DateOnly Day, int Spent, int SpentByEndOfDay);
