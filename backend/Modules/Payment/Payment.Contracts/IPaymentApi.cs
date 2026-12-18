namespace Payment.Contracts;

public interface IPaymentApi
{
    Task<bool> HasPurchasedAsync(Guid buyerId, Guid tourId);

    // The products among the given ones that are on discount today, each with its percent and the
    // price after the discount. Payment computes that price, so its rounding rule stays in one place.
    Task<List<ProductDiscount>> GetActiveDiscountsAsync(IReadOnlyList<ProductPrice> products);
}
