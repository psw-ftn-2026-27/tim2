using Exploration.Contracts;
using Payment.Application.Products;
using Payment.Application.ShoppingCarts;
using Payment.Application.TourPurchaseTokens;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Application.Shopping;

public sealed class ShoppingService
{
    private readonly IProductRepository _productRepository;
    private readonly IShoppingCartRepository _cartRepository;
    private readonly ITourPurchaseTokenRepository _tokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;

    public ShoppingService(
        IProductRepository productRepository,
        IShoppingCartRepository cartRepository,
        ITourPurchaseTokenRepository tokenRepository,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi)
    {
        _productRepository = productRepository;
        _cartRepository = cartRepository;
        _tokenRepository = tokenRepository;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
    }

    public async Task AddToCartAsync(Guid buyerId, Guid tourId)
    {
        var cart = await GetOrCreateCartAsync(buyerId);
        await AddTourAsync(cart, tourId);

        await _unitOfWork.SaveChangesAsync();
    }

    // Adds a combination of tours, such as the one a budget plan recommends, all or none: a tour the
    // cart refuses leaves the cart as it was.
    public async Task AddToursToCartAsync(Guid buyerId, AddToursToCartDto dto)
    {
        var cart = await GetOrCreateCartAsync(buyerId);
        foreach (var tourId in dto.TourIds)
        {
            await AddTourAsync(cart, tourId);
        }

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveFromCartAsync(Guid buyerId, Guid tourId)
    {
        var cart = await _cartRepository.GetByBuyerIdAsync(buyerId);
        if (cart is null)
        {
            throw new NotFoundException($"Cart of buyer {buyerId} does not exist.");
        }

        cart.RemoveItem(tourId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<ShoppingCart> GetOrCreateCartAsync(Guid buyerId)
    {
        var cart = await _cartRepository.GetByBuyerIdAsync(buyerId);
        if (cart is null)
        {
            cart = new ShoppingCart(buyerId);
            _cartRepository.Add(cart);
        }

        return cart;
    }

    private async Task AddTourAsync(ShoppingCart cart, Guid tourId)
    {
        var tour = await _explorationApi.GetPublishedTourAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Published tour {tourId} does not exist.");
        }

        var product = await _productRepository.GetByEntityIdAsync(tourId);
        if (product is null)
        {
            product = new Product(tour.TourId, tour.Name, tour.AuthorId, tour.Price);
            _productRepository.Add(product);
        }

        var isAlreadyPurchased = await _tokenRepository.ExistsAsync(cart.BuyerId, tourId);
        cart.AddItem(product, isAlreadyPurchased);
    }
}
