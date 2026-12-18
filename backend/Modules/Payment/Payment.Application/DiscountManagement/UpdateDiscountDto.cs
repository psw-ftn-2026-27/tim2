namespace Payment.Application.DiscountManagement;

public sealed record UpdateDiscountDto(List<Guid> ProductIds, int Percent, DateOnly StartsOn, DateOnly EndsOn);
