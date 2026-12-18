namespace Payment.Contracts;

// A product as the calling module sells it: its identifier (a tour ID) and its full price.
public sealed record ProductPrice(Guid ProductId, int Price);
