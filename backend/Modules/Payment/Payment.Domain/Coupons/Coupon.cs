using System.Security.Cryptography;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Coupons;

public sealed class Coupon : AggregateRoot
{
    public const int CodeLength = 8;
    public const int MinPercent = 1;
    public const int MaxPercent = 100;

    private const string CodeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public Guid OwnerId { get; private set; }
    public string Code { get; private set; }
    public int Percent { get; private set; }
    public DateOnly ExpiresOn { get; private set; }
    public Guid? ProductEntityId { get; private set; }

    private Coupon()
    {
        Code = null!;
    }

    public Coupon(Guid ownerId, Guid? productEntityId, Guid? productOwnerId, int percent, DateOnly expiresOn, DateTime now) : base(Guid.NewGuid())
    {
        if (productEntityId is not null && productOwnerId != ownerId)
        {
            throw new DomainException("A coupon can only be bound to a product its owner owns.");
        }
        if (percent < MinPercent || percent > MaxPercent)
        {
            throw new DomainException($"A coupon discount must be between {MinPercent} and {MaxPercent} percent.");
        }
        if (expiresOn <= DateOnly.FromDateTime(now))
        {
            throw new DomainException("A coupon must expire after today.");
        }

        OwnerId = ownerId;
        ProductEntityId = productEntityId;
        Percent = percent;
        ExpiresOn = expiresOn;
        Code = RandomNumberGenerator.GetString(CodeCharacters, CodeLength);
    }

    public void EnsureValidOn(DateOnly today)
    {
        if (today > ExpiresOn)
        {
            throw new DomainException("The coupon has expired.");
        }
    }

    // A coupon bound to a product discounts only that product; any other coupon discounts the most
    // expensive item of its owner. The author of an item comes from its product; an item whose product
    // no longer exists gets no discount. The names of the tours it applies to only fill the rejection message.
    public CouponDiscount DiscountOn(IReadOnlyList<OrderItem> items, IReadOnlyList<Product> products, IReadOnlyList<string> applicableTourNames)
    {
        var item = ApplicableItems(items, products).MaxBy(item => item.Price);
        if (item is null && applicableTourNames.Count == 0)
        {
            throw new DomainException("The coupon does not apply to any tour in your cart.");
        }
        if (item is null)
        {
            throw new DomainException($"The coupon applies only to these tours: {string.Join(", ", applicableTourNames)}.");
        }

        return new CouponDiscount(Code, item.EntityId, item.Name, item.Price * Percent / 100);
    }

    // Lets the caller look up the names for the rejection message only when the coupon does not apply.
    public bool AppliesToAnyOf(IReadOnlyList<OrderItem> items, IReadOnlyList<Product> products)
    {
        return ApplicableItems(items, products).Any();
    }

    // The items whose product the coupon applies to; an item whose product no longer exists gets none.
    private IEnumerable<OrderItem> ApplicableItems(IReadOnlyList<OrderItem> items, IReadOnlyList<Product> products)
    {
        return items.Where(item => products.Any(product => product.EntityId == item.EntityId && AppliesTo(product)));
    }

    private bool AppliesTo(Product product)
    {
        return ProductEntityId is null ? product.OwnerId == OwnerId : product.EntityId == ProductEntityId;
    }
}
