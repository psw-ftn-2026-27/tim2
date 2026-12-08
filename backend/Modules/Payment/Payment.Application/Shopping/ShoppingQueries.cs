using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Application.Shopping;

public sealed class ShoppingQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly IExplorationApi _explorationApi;

    public ShoppingQueries(
        IShoppingCartReadRepository cartReadRepository,
        IDiscountRepository discountRepository,
        IExplorationApi explorationApi)
    {
        _cartReadRepository = cartReadRepository;
        _discountRepository = discountRepository;
        _explorationApi = explorationApi;
    }

    public async Task<TourOfferDto> GetTourOfferAsync(Guid tourId)
    {
        var tour = await _explorationApi.GetPublishedTourAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Published tour {tourId} does not exist.");
        }

        // A product is in at most one active discount, because overlapping discounts are rejected.
        var discounts = await _discountRepository.GetActiveAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        var discount = discounts.FirstOrDefault(discount => discount.Products.Any(product => product.EntityId == tourId));

        return new TourOfferDto(tour.TourId, tour.Name, tour.Price, discount?.Percent, discount?.Apply(tour.Price));
    }

    public async Task<CartDto> GetCartAsync(Guid buyerId)
    {
        var cart = await _cartReadRepository.GetByBuyerIdAsync(buyerId);

        return cart ?? new CartDto([], 0);
    }
}
