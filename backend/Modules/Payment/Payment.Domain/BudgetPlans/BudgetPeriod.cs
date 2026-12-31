using Shared.Domain.Exceptions;

namespace Payment.Domain.BudgetPlans;

// The calendar days (UTC) in which a tourist means to spend the budget, both ends inclusive.
public sealed record BudgetPeriod
{
    public const int MaxDurationDays = 366;

    public DateOnly StartsOn { get; private init; }
    public DateOnly EndsOn { get; private init; }

    private BudgetPeriod() { }

    public BudgetPeriod(DateOnly startsOn, DateOnly endsOn)
    {
        if (endsOn < startsOn)
        {
            throw new DomainException("A budget period must end on or after the day it starts.");
        }

        StartsOn = startsOn;
        EndsOn = endsOn;
        if (DurationDays() > MaxDurationDays)
        {
            throw new DomainException($"A budget period can last at most {MaxDurationDays} days.");
        }
    }

    // Days from the first to the last one, both included.
    public int DurationDays()
    {
        return EndsOn.DayNumber - StartsOn.DayNumber + 1;
    }

    public bool Includes(DateOnly day)
    {
        return StartsOn <= day && day <= EndsOn;
    }
}
