using Payment.Domain.TourPurchaseTokens;

namespace Payment.Infrastructure.Persistence.TourPurchaseTokens;

// A refunded purchase is kept, but the buyer no longer owns the tour, so every check of
// whether a tour is purchased reads only the purchases that are not refunded.
internal static class UnrefundedTourPurchaseTokens
{
    public static IQueryable<TourPurchaseToken> Unrefunded(this IQueryable<TourPurchaseToken> tokens)
    {
        return tokens.Where(token => token.RefundedAt == null);
    }
}
