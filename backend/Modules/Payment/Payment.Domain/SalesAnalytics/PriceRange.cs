using Shared.Domain.Exceptions;

namespace Payment.Domain.SalesAnalytics;

// A price range in EC that an author groups sales by, both ends inclusive. Ranges may overlap: a
// sale counts in every range its price falls in, so the ranges need not add up to the earnings.
public sealed record PriceRange
{
    public int From { get; }
    public int To { get; }

    public PriceRange(int from, int to)
    {
        if (from < 0)
        {
            throw new DomainException("A price range cannot start below 0 EC.");
        }
        if (to < from)
        {
            throw new DomainException("A price range must end at or above its start.");
        }

        From = from;
        To = to;
    }

    public bool Contains(int price)
    {
        return price >= From && price <= To;
    }
}
