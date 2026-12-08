using Shared.Domain.Exceptions;

namespace Payment.Domain.Discounts;

// The calendar days a discount is planned for, both ends inclusive.
public sealed record DiscountPeriod
{
    public const int MaxDurationDays = 14;

    public DateOnly StartsOn { get; private init; }
    public DateOnly EndsOn { get; private init; }

    private DiscountPeriod() { }

    public DiscountPeriod(DateOnly startsOn, DateOnly endsOn, DateOnly today)
    {
        if (startsOn < today)
        {
            throw new DomainException("A discount cannot start in the past.");
        }
        if (endsOn < startsOn)
        {
            throw new DomainException("A discount must end on or after the day it starts.");
        }

        StartsOn = startsOn;
        EndsOn = endsOn;
        if (DurationDays() > MaxDurationDays)
        {
            throw new DomainException($"A discount can last at most {MaxDurationDays} days.");
        }
    }

    // Days from the first to the last one, both included.
    public int DurationDays()
    {
        return EndsOn.DayNumber - StartsOn.DayNumber + 1;
    }

    public bool Contains(DateOnly day)
    {
        return StartsOn <= day && day <= EndsOn;
    }

    // The same number of days right before this period, ending the day before it starts.
    public DiscountPeriod DaysBefore()
    {
        return this with { StartsOn = StartsOn.AddDays(-DurationDays()), EndsOn = StartsOn.AddDays(-1) };
    }

    public bool Intersects(DiscountPeriod other)
    {
        return StartsOn <= other.EndsOn && other.StartsOn <= EndsOn;
    }

    // The period as it actually applied when the discount was ended early on the given day:
    // the discount stops applying that day, so the day before is its last one.
    public DiscountPeriod EndedEarlyOn(DateOnly endedOn)
    {
        return this with { EndsOn = endedOn.AddDays(-1) };
    }
}
