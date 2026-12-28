namespace Payment.Application.PriceAlertManagement;

// CurrentPrice is what the product costs today, after a discount that applies; it is null, like
// Difference (how far that price is above the target), when the product is no longer offered.
public sealed record PriceAlertDto(Guid Id, Guid ProductId, string ProductName, int TargetPrice, int? CurrentPrice, int? Difference);
