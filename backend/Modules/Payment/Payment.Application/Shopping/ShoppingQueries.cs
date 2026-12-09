using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.GiftCards;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;

namespace Payment.Application.Shopping;

public sealed class ShoppingQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IGiftCardReadRepository _giftCardReadRepository;
    private readonly IExplorationApi _explorationApi;

    public ShoppingQueries(
        IShoppingCartReadRepository cartReadRepository,
        IDiscountReadRepository discountReadRepository,
        IGiftCardReadRepository giftCardReadRepository,
        IExplorationApi explorationApi)
    {
        _cartReadRepository = cartReadRepository;
        _discountReadRepository = discountReadRepository;
        _giftCardReadRepository = giftCardReadRepository;
        _explorationApi = explorationApi;
    }

    public async Task<TourOfferDto> GetTourOfferAsync(Guid tourId)
    {
        var tour = await _explorationApi.GetPublishedTourAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Published tour {tourId} does not exist.");
        }

        var discount = await _discountReadRepository.GetActiveForProductAsync(tourId, DiscountCalendar.Today());
        if (discount is null)
        {
            return new TourOfferDto(tour.TourId, tour.Name, tour.Price, null, null);
        }

        return new TourOfferDto(tour.TourId, tour.Name, tour.Price, discount.DiscountPercent, Discount.Apply(discount.DiscountPercent, tour.Price));
    }

    public async Task<CartDto> GetCartAsync(Guid buyerId)
    {
        var cart = await _cartReadRepository.GetByBuyerIdAsync(buyerId);

        return cart ?? new CartDto([], 0);
    }

    public Task<List<UsableGiftCardDto>> GetUsableGiftCardsAsync(Guid buyerId)
    {
        return _giftCardReadRepository.GetUsableByRecipientAsync(buyerId, DateTime.UtcNow);
    }
}
