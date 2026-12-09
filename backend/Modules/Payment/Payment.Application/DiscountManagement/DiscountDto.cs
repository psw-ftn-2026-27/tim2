using Payment.Domain.Discounts;

namespace Payment.Application.DiscountManagement;

// Sales are known for an ended discount only.
// LastDay is the last day the discount applies: its planned end, or the day before it was ended early.
public sealed record DiscountDto(
    Guid Id,
    int Percent,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly? EndedOn,
    DiscountStatus Status,
    List<DiscountProductDto> Products,
    DateOnly LastDay,
    DiscountSalesDto? Sales);
