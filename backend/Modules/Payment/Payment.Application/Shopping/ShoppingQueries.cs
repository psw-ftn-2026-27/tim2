using Exploration.Contracts;
using Payment.Application.GiftCards;
using Payment.Application.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Application.Shopping;

public sealed class ShoppingQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IGiftCardReadRepository _giftCardReadRepository;
    private readonly IGiftCardRepository _giftCardRepository;
    private readonly IExplorationApi _explorationApi;

    public ShoppingQueries(
        IShoppingCartReadRepository cartReadRepository,
        IGiftCardReadRepository giftCardReadRepository,
        IGiftCardRepository giftCardRepository,
        IExplorationApi explorationApi)
    {
        _cartReadRepository = cartReadRepository;
        _giftCardReadRepository = giftCardReadRepository;
        _giftCardRepository = giftCardRepository;
        _explorationApi = explorationApi;
    }

    public async Task<TourOfferDto> GetTourOfferAsync(Guid tourId)
    {
        var tour = await _explorationApi.GetPublishedTourAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Published tour {tourId} does not exist.");
        }

        return new TourOfferDto(tour.TourId, tour.Name, tour.Price);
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

    public async Task<CartWithGiftCardDto> GetCartWithGiftCardAsync(Guid buyerId, Guid giftCardId)
    {
        var giftCard = await _giftCardRepository.GetByIdAndRecipientAsync(giftCardId, buyerId);
        if (giftCard is null)
        {
            throw new NotFoundException($"Gift card {giftCardId} of buyer {buyerId} does not exist.");
        }

        giftCard.EnsureUsableBy(buyerId, DateTime.UtcNow);
        var cart = await GetCartAsync(buyerId);
        var discount = giftCard.DiscountOn(cart.TotalPrice);

        return new CartWithGiftCardDto(cart.TotalPrice, discount, cart.TotalPrice - discount, giftCard.ForfeitedOn(cart.TotalPrice));
    }
}
