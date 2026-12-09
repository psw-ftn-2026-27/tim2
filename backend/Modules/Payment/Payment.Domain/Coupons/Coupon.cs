using System.Security.Cryptography;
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
    // expensive item of its owner. The names of the tours it applies to only fill the rejection message.
    public CouponDiscount DiscountOn(IReadOnlyList<OrderItem> items, IReadOnlyList<string> applicableTourNames)
    {
        var item = ProductEntityId is null
            ? items.Where(item => item.OwnerId == OwnerId).MaxBy(item => item.Price)
            : items.FirstOrDefault(item => item.EntityId == ProductEntityId);
        if (item is null)
        {
            throw new DomainException($"The coupon applies only to these tours: {string.Join(", ", applicableTourNames)}.");
        }

        return new CouponDiscount(item.EntityId, item.Name, item.Price * Percent / 100);
    }
}
