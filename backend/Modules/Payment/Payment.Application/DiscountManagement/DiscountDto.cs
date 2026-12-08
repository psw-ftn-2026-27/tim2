using Payment.Domain.Discounts;

namespace Payment.Application.DiscountManagement;

// Sales are known for an ended discount only.
public sealed record DiscountDto(
    Guid Id,
    int Percent,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly? EndedOn,
    DiscountStatus Status,
    List<DiscountProductDto> Products,
    DiscountSalesDto? Sales);
