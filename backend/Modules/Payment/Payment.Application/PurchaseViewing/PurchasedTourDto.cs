namespace Payment.Application.PurchaseViewing;

public sealed record PurchasedTourDto(
    Guid TourId,
    string Name,
    int Price,
    int PaidPrice,
    DateTime PurchasedAt,
    DateTime RefundDeadline,
    DateTime? RefundedAt,
    bool IsReducedPrice,
    bool IsStarted);
