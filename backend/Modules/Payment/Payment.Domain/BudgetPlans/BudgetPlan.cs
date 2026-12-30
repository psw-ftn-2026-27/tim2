using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.BudgetPlans;

// How much a tourist means to spend on tours in a period. Going over the amount is allowed: the plan
// only warns, it never stops a purchase.
public sealed class BudgetPlan : AggregateRoot
{
    public const int MaxNameLength = 100;
    public const int NearLimitPercent = 80;
    public const int MaxAmount = 1_000_000;

    public Guid TouristId { get; private set; }
    public string Name { get; private set; }
    public int Amount { get; private set; }
    public BudgetPeriod Period { get; private set; }

    private BudgetPlan()
    {
        Name = null!;
        Period = null!;
    }

    public BudgetPlan(Guid touristId, string name, int amount, BudgetPeriod period) : base(Guid.NewGuid())
    {
        TouristId = touristId;
        Name = null!;
        Period = null!;
        Change(name, amount, period);
    }

    public void Change(string name, int amount, BudgetPeriod period)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A budget plan requires a name.");
        }
        if (name.Trim().Length > MaxNameLength)
        {
            throw new DomainException($"A budget plan name can have at most {MaxNameLength} characters.");
        }
        if (amount <= 0)
        {
            throw new DomainException("A budget amount must be positive.");
        }
        if (amount > MaxAmount)
        {
            throw new DomainException($"A budget amount can be at most {MaxAmount} EC.");
        }

        Name = name.Trim();
        Amount = amount;
        Period = period;
    }

    // Every purchase made on a day of the period counts, in every plan whose period holds that day.
    public bool Counts(DateTime purchasedAt)
    {
        return Period.Includes(DateOnly.FromDateTime(purchasedAt));
    }

    public int Spent(IEnumerable<BudgetPurchase> purchases)
    {
        return purchases
            .Where(purchase => Counts(purchase.PurchasedAt))
            .Sum(purchase => purchase.Price);
    }

    // Below zero once the budget is exceeded.
    public int Remaining(int spent)
    {
        return Amount - spent;
    }

    // The status a new purchase moved the plan up to: near the limit or over the budget. Null when the
    // purchase falls outside the period or leaves the status as it was, so each threshold is reported
    // once, by the purchase that crosses it. One that crosses both reports only Exceeded.
    public BudgetUsage? UsageReachedBy(IEnumerable<BudgetPurchase> earlierPurchases, IEnumerable<BudgetPurchase> newPurchases)
    {
        var spentBefore = Spent(earlierPurchases);
        var spentAfter = spentBefore + Spent(newPurchases);
        var usage = Usage(spentAfter);

        return usage > Usage(spentBefore) ? usage : null;
    }

    public BudgetUsage Usage(int spent)
    {
        if (spent > Amount)
        {
            return BudgetUsage.Exceeded;
        }
        // In whole numbers, so that 80 % of an amount like 101 is not rounded, and in long, so that a
        // large spent amount does not overflow.
        return (long)spent * 100 >= (long)Amount * NearLimitPercent ? BudgetUsage.NearLimit : BudgetUsage.WithinBudget;
    }

    // A plan whose last day is behind the given day can no longer be spent from. A plan that has not
    // started yet can: the tourist plans ahead what to buy in it.
    public bool HasEndedBefore(DateOnly day)
    {
        return Period.EndsOn < day;
    }

    // Whether spending the amount on a given day would take this plan over its budget. A plan already
    // over it is not taken over again: its status already says so.
    public bool WouldBeExceededBy(int amount, int spent, DateOnly day)
    {
        return Period.Includes(day) && spent <= Amount && spent + amount > Amount;
    }
}
