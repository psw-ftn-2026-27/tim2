namespace Payment.Application.PriceAlertManagement;

public sealed record CreatePriceAlertDto(Guid ProductId, int TargetPrice);
