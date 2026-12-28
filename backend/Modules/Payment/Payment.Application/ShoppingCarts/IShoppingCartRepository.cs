using Payment.Domain.ShoppingCarts;

namespace Payment.Application.ShoppingCarts;

public interface IShoppingCartRepository
{
    Task<ShoppingCart?> GetByBuyerIdAsync(Guid buyerId);

    Task<List<ShoppingCart>> GetWithProductAsync(Guid productEntityId);

    void Add(ShoppingCart cart);
}
