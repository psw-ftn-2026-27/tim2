using Payment.Application.Discounts;
using Payment.Application.TourPurchaseTokens;
using Payment.Contracts;
using Payment.Domain.Discounts;

namespace Payment.Application;

public sealed class PaymentApi : IPaymentApi
{
    private readonly ITourPurchaseTokenReadRepository _tourPurchaseTokenReadRepository;
    private readonly IDiscountReadRepository _discountReadRepository;

    public PaymentApi(ITourPurchaseTokenReadRepository tourPurchaseTokenReadRepository, IDiscountReadRepository discountReadRepository)
    {
        _tourPurchaseTokenReadRepository = tourPurchaseTokenReadRepository;
        _discountReadRepository = discountReadRepository;
    }

    public Task<bool> HasPurchasedAsync(Guid buyerId, Guid tourId)
    {
        return _tourPurchaseTokenReadRepository.ExistsAsync(buyerId, tourId);
    }

    public async Task<List<ProductDiscount>> GetActiveDiscountsAsync(IReadOnlyList<ProductPrice> products)
    {
        var discounts = await _discountReadRepository.GetActiveAsync(DiscountCalendar.Today());

        var result = new List<ProductDiscount>();
        foreach (var product in products)
        {
            var discount = discounts.FirstOrDefault(discount => discount.ProductEntityId == product.ProductId);
            if (discount is not null)
            {
                result.Add(new ProductDiscount(product.ProductId, discount.DiscountPercent, Discount.Apply(discount.DiscountPercent, product.Price)));
            }
        }
        return result;
    }
}
