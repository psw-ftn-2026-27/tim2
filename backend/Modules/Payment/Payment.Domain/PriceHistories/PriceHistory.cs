using Payment.Domain.Discounts;

namespace Payment.Domain.PriceHistories;

// The price of a product day by day over the last 90 days. The regular price of a published tour
// never changes (a tour's price can be changed only while it is a draft), so the only thing that moves
// the price is a discount, and the past follows from the discounts already stored. Nothing is recorded.
// Known limitation: a tour that was archived and then reactivated shows a price for the days it was
// archived too, because Exploration keeps only the first publishing and not when it was archived.
public sealed class PriceHistory
{
    public const int DayCount = 90;

    public IReadOnlyList<DailyPrice> Days { get; }
    public IReadOnlyList<DiscountedDays> DiscountedPeriods { get; }

    // The discounts are those of this product. A tour published less than 90 days ago had no price before.
    public PriceHistory(int regularPrice, DateOnly publishedOn, IReadOnlyList<Discount> discounts, DateOnly today)
    {
        var windowStart = today.AddDays(1 - DayCount);
        var firstDay = publishedOn > windowStart ? publishedOn : windowStart;

        Days = Enumerable.Range(0, today.DayNumber - firstDay.DayNumber + 1)
            .Select(offset => PriceOn(firstDay.AddDays(offset), regularPrice, discounts))
            .ToList();
        DiscountedPeriods = discounts
            .Where(discount => Days.Any(day => discount.AppliesOn(day.Day)))
            .Select(discount => DaysOf(discount))
            .OrderBy(period => period.From)
            .ToList();
    }

    private static DailyPrice PriceOn(DateOnly day, int regularPrice, IReadOnlyList<Discount> discounts)
    {
        var discount = discounts.FirstOrDefault(discount => discount.AppliesOn(day));

        return new DailyPrice(day, discount is null ? regularPrice : discount.Apply(regularPrice));
    }

    // Only the days inside the history, so the planned end of a running discount is not given away.
    private DiscountedDays DaysOf(Discount discount)
    {
        var days = Days.Where(day => discount.AppliesOn(day.Day)).ToList();

        return new DiscountedDays(days[0].Day, days[^1].Day, discount.Percent);
    }
}
