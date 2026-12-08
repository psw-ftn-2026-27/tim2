namespace Payment.Domain.Discounts;

public sealed record DiscountedProduct
{
    public Guid ProductEntityId { get; private init; }
    public Guid OwnerId { get; private init; }

    private DiscountedProduct() { }

    public DiscountedProduct(Guid productEntityId, Guid ownerId)
    {
        ProductEntityId = productEntityId;
        OwnerId = ownerId;
    }
}
