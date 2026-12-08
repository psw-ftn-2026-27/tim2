namespace Payment.Application.DiscountManagement;

public sealed record CreateDiscountDto(List<Guid> ProductIds, int Percent, DateOnly StartsOn, DateOnly EndsOn);
