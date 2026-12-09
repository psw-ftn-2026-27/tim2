namespace Payment.Application.Shopping;

public sealed record UsableGiftCardDto(Guid Id, int Amount, DateTime ExpiresAt);
