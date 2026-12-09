using Shared.Domain.Exceptions;

namespace Payment.Domain.SalesAnalytics;

// The calendar days (UTC) an administrator analyses sales for, both ends inclusive.
public sealed record SalesPeriod
{
    public const int MaxDays = 366;

    public DateOnly From { get; }
    public DateOnly To { get; }

    public SalesPeriod(DateOnly from, DateOnly to)
    {
        if (to < from)
        {
            throw new DomainException("A sales period must end on or after the day it starts.");
        }
        if (to.DayNumber - from.DayNumber + 1 > MaxDays)
        {
            throw new DomainException($"A sales period can span at most {MaxDays} days.");
        }

        From = from;
        To = to;
    }

    // The first moment of the period.
    public DateTime Start()
    {
        return From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
    }

    // The first moment after the period, so a moment is in it when Start() <= moment < End().
    public DateTime End()
    {
        return To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
    }

    public List<DateOnly> Days()
    {
        var days = new List<DateOnly>();
        for (var day = From; day <= To; day = day.AddDays(1))
        {
            days.Add(day);
        }
        return days;
    }
}
