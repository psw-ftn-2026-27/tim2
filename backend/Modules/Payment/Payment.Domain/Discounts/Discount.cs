using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Discounts;

public sealed class Discount : AggregateRoot
{
    public const int MinPercent = 1;
    public const int MaxPercent = 99;
    public const int MaxDurationDays = 14;

    private readonly List<DiscountedProduct> _products = [];

    public Guid OwnerId { get; private set; }
    public int Percent { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public DateOnly EndsOn { get; private set; }
    public DateOnly? EndedOn { get; private set; }
    public IReadOnlyList<DiscountedProduct> Products => _products;

    private Discount() { }

    public Discount(Guid ownerId, IReadOnlyList<DiscountedProduct> products, int percent, DateOnly startsOn, DateOnly endsOn, DateOnly today) : base(Guid.NewGuid())
    {
        OwnerId = ownerId;
        Define(products, percent, startsOn, endsOn, today);
    }

    public DiscountStatus Status(DateOnly today)
    {
        if (EndedOn is not null || today > EndsOn)
        {
            return DiscountStatus.Ended;
        }
        return today < StartsOn ? DiscountStatus.Scheduled : DiscountStatus.Active;
    }

    // The last day the discount applies: the planned end, or the day it was ended early.
    public DateOnly PeriodEnd()
    {
        return EndedOn ?? EndsOn;
    }

    // How many days the discount applies, from its start to its planned or early end, both included.
    public int DurationDays()
    {
        return PeriodEnd().DayNumber - StartsOn.DayNumber + 1;
    }

    public int Apply(int price)
    {
        return price - price * Percent / 100;
    }

    public bool OverlapsWith(Discount other)
    {
        var sharesProduct = _products.Any(product => other._products.Any(otherProduct => otherProduct.EntityId == product.EntityId));
        var periodsIntersect = StartsOn <= other.PeriodEnd() && other.StartsOn <= PeriodEnd();

        return sharesProduct && periodsIntersect;
    }

    public void Update(IReadOnlyList<DiscountedProduct> products, int percent, DateOnly startsOn, DateOnly endsOn, DateOnly today)
    {
        EnsureNotStarted(today);
        Define(products, percent, startsOn, endsOn, today);
    }

    public void EnsureNotStarted(DateOnly today)
    {
        if (Status(today) != DiscountStatus.Scheduled)
        {
            throw new DomainException("A discount can only be changed or deleted before it starts.");
        }
    }

    public void EndEarly(DateOnly today)
    {
        if (Status(today) != DiscountStatus.Active)
        {
            throw new DomainException("Only an active discount can be ended early.");
        }

        EndedOn = today;
    }

    private void Define(IReadOnlyList<DiscountedProduct> products, int percent, DateOnly startsOn, DateOnly endsOn, DateOnly today)
    {
        if (products.Count == 0)
        {
            throw new DomainException("A discount requires at least one product.");
        }
        if (products.Select(product => product.EntityId).Distinct().Count() != products.Count)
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
        if (startsOn < today)
        {
            throw new DomainException("A discount cannot start in the past.");
        }
        if (endsOn < startsOn)
        {
            throw new DomainException("A discount must end on or after the day it starts.");
        }
        if (endsOn.DayNumber - startsOn.DayNumber + 1 > MaxDurationDays)
        {
            throw new DomainException($"A discount can last at most {MaxDurationDays} days.");
        }

        _products.Clear();
        _products.AddRange(products);
        Percent = percent;
        StartsOn = startsOn;
        EndsOn = endsOn;
    }
}
