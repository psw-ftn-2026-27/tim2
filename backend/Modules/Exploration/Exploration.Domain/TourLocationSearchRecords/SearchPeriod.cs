using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourLocationSearchRecords;

// Whole UTC days, from the first day to the last day, both included (P3).
// A period may not end before it starts, and it lasts at most one year, so the weekly trend stays short.
public sealed record SearchPeriod
{
    public DateOnly From { get; private init; }
    public DateOnly To { get; private init; }

    public SearchPeriod(DateOnly from, DateOnly to)
    {
        if (to < from)
        {
            throw new DomainException("A search period cannot end before it starts.");
        }
        if (to >= from.AddYears(1))
        {
            throw new DomainException("A search period can last at most one year.");
        }

        From = from;
        To = to;
    }
}
