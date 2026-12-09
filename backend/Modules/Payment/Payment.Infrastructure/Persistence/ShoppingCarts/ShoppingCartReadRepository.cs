using Microsoft.EntityFrameworkCore;
using Payment.Application.Shopping;
using Payment.Application.ShoppingCarts;

namespace Payment.Infrastructure.Persistence.ShoppingCarts;

internal sealed class ShoppingCartReadRepository : IShoppingCartReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public ShoppingCartReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The prices as stored; the queries class applies the discounts of the day.
    public Task<CartDto?> GetByBuyerIdAsync(Guid buyerId)
    {
        return _dbContext.ShoppingCarts
            .Where(cart => cart.BuyerId == buyerId)
            .Select(cart => new CartDto(
                cart.Items
                    .Select(item => new CartItemDto(item.EntityId, item.Name, item.Price, null, null))
                    .ToList(),
                cart.Items.Sum(item => item.Price)))
            .FirstOrDefaultAsync();
    }

    // A buyer without a cart has no items, so the count is 0.
    public Task<int> CountItemsAsync(Guid buyerId)
    {
        return _dbContext.ShoppingCarts
            .Where(cart => cart.BuyerId == buyerId)
            .Select(cart => cart.Items.Count)
            .FirstOrDefaultAsync();
    }
}
