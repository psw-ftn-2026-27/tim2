using Shared.Domain.Exceptions;

namespace Payment.Domain.Discounts;

// The rule that a product is never in two discounts at once spans several discounts of one
// owner, so it lives here rather than in a single aggregate.
public sealed class DiscountScheduling
{
    public void EnsureNoOverlap(Discount discount, IReadOnlyList<Discount> ownersDiscounts)
    {
        var overlapping = ownersDiscounts.Any(other => other.Id != discount.Id && other.OverlapsWith(discount));
        if (overlapping)
        {
            throw new DomainException("A product in this discount is already discounted in an overlapping period.");
        }
    }
}
