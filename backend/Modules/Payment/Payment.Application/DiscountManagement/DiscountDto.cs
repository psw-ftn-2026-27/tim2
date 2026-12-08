using Payment.Domain.Discounts;

namespace Payment.Application.DiscountManagement;

// SalesDuring and SalesBefore are set only for an ended discount: the purchases of its products
// during the discount and during the same number of days right before it started.
public sealed record DiscountDto(
    Guid Id,
    int Percent,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateOnly? EndedOn,
    DiscountStatus Status,
    List<DiscountProductDto> Products,
    int? SalesDuring,
    int? SalesBefore);
