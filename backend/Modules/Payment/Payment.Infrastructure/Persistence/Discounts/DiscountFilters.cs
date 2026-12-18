using Payment.Domain.Discounts;

namespace Payment.Infrastructure.Persistence.Discounts;

internal static class DiscountFilters
{
    // The same condition as Discount.Status(today) == Active, written so the database filters the rows:
    // started, not yet over, and not ended early on or before today. Both discount repositories use it.
    public static IQueryable<Discount> ActiveOn(this IQueryable<Discount> discounts, DateOnly today)
    {
        return discounts.Where(discount => discount.Period.StartsOn <= today && today <= discount.Period.EndsOn
            && (discount.EndedOn == null || today < discount.EndedOn));
    }
}
