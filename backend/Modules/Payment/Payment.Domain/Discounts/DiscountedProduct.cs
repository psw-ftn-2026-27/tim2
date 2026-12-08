namespace Payment.Domain.Discounts;

public sealed record DiscountedProduct
{
    public Guid EntityId { get; private init; }
    public Guid OwnerId { get; private init; }

    private DiscountedProduct() { }

    public DiscountedProduct(Guid entityId, Guid ownerId)
    {
        EntityId = entityId;
        OwnerId = ownerId;
    }
}
