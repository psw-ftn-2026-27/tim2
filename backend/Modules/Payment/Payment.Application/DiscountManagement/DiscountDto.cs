using Payment.Domain.Discounts;

namespace Payment.Application.DiscountManagement;

public sealed record DiscountDto(
    Guid Id,
    int Percent,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly? EndedOn,
    DiscountStatus Status,
    List<DiscountProductDto> Products);
