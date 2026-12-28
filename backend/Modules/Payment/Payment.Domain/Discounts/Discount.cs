using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Discounts;

public sealed class Discount : AggregateRoot
{
    public const int MinPercent = 1;
    public const int MaxPercent = 99;

    private readonly List<DiscountedProduct> _products = [];

    public Guid OwnerId { get; private set; }
    public int Percent { get; private set; }
    public DiscountPeriod Period { get; private set; }
    // The day the owner ended the discount early. From that day on it no longer applies, so
    // the day before is its last day; AppliedPeriod() is the single place that derives it.
    public DateOnly? EndedOn { get; private set; }
    // Set once the buyers with one of the products in their cart were told that the discount is on.
    public DateTime? StartNoticeSentAt { get; private set; }
    public IReadOnlyList<DiscountedProduct> Products => _products;

    private Discount()
    {
        Period = null!;
    }

    public Discount(Guid ownerId, IReadOnlyList<DiscountedProduct> products, int percent, DiscountPeriod period) : base(Guid.NewGuid())
    {
        OwnerId = ownerId;
        Period = period;
        Define(products, percent);
    }

    // The days the discount applies: the planned period, cut short when it was ended early.
    public DiscountPeriod AppliedPeriod()
    {
        return EndedOn is null ? Period : Period.EndedEarlyOn(EndedOn.Value);
    }

    // The price after the discount. The discount amount is cut to whole EC, so the price rounds up
    // and a discounted tour never becomes free. The static form exists for the read side, which
    // knows a discount only by its percent; both apply the same rule.
    public static int Apply(int percent, int price)
    {
        return price - price * percent / 100;
    }

    public int Apply(int price)
    {
        return Apply(Percent, price);
    }

    // Whether the discount cut the price on the given day, which may be in the past.
    public bool AppliesOn(DateOnly day)
    {
        var applied = AppliedPeriod();

        return applied.StartsOn <= day && day <= applied.EndsOn;
    }

    public DiscountStatus Status(DateOnly today)
    {
        if (today > AppliedPeriod().EndsOn)
        {
            return DiscountStatus.Ended;
        }
        return today < Period.StartsOn ? DiscountStatus.Scheduled : DiscountStatus.Active;
    }

    // Once the discount is over, its sales are compared with those of the same number of days
    // right before it started; null while it is scheduled or still running. Days are the unit, so
    // the day a discount was ended early counts for neither side: it was on for part of that day
    // only. Counting up to the moment it ended would need that moment stored as well.
    public SalesComparison? SalesComparison(DateOnly today)
    {
        if (Status(today) != DiscountStatus.Ended)
        {
            return null;
        }

        var during = AppliedPeriod();
        return new SalesComparison(during, during.DaysBefore());
    }

    public bool Includes(Guid productEntityId)
    {
        return _products.Any(product => product.ProductEntityId == productEntityId);
    }

    public bool OverlapsWith(Discount other)
    {
        var sharesProduct = _products.Any(product => other.Includes(product.ProductEntityId));

        return sharesProduct && AppliedPeriod().Intersects(other.AppliedPeriod());
    }

    public void Update(IReadOnlyList<DiscountedProduct> products, int percent, DiscountPeriod period, DateOnly today)
    {
        if (Status(today) != DiscountStatus.Scheduled)
        {
            throw new DomainException("A discount can only be changed before it starts.");
        }

        Period = period;
        Define(products, percent);
    }

    public void EnsureDeletable(DateOnly today)
    {
        if (Status(today) != DiscountStatus.Scheduled)
        {
            throw new DomainException("A discount can only be deleted before it starts.");
        }
    }

    public void MarkStartNoticeSent(DateTime now)
    {
        if (StartNoticeSentAt is not null)
        {
            throw new DomainException("The buyers were already told about this discount.");
        }
        if (Status(DateOnly.FromDateTime(now)) != DiscountStatus.Active)
        {
            throw new DomainException("Buyers are told only about an active discount.");
        }

        StartNoticeSentAt = now;
    }

    public void EndEarly(DateOnly today)
    {
        if (Status(today) != DiscountStatus.Active)
        {
            throw new DomainException("Only an active discount can be ended early.");
        }

        EndedOn = today;
    }

    private void Define(IReadOnlyList<DiscountedProduct> products, int percent)
    {
        if (products.Count == 0)
        {
            throw new DomainException("A discount requires at least one product.");
        }
        if (products.Select(product => product.ProductEntityId).Distinct().Count() != products.Count)
        {
            throw new DomainException("A product can be listed in a discount only once.");
        }
        if (products.Any(product => product.OwnerId != OwnerId))
        {
            throw new DomainException("A discount can only include products its owner owns.");
        }
        if (percent < MinPercent || percent > MaxPercent)
        {
            throw new DomainException($"A discount must be between {MinPercent} and {MaxPercent} percent.");
        }

        _products.Clear();
        _products.AddRange(products);
        Percent = percent;
    }
}
