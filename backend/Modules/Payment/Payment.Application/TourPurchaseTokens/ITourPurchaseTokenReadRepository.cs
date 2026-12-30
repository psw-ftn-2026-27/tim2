using Payment.Application.BudgetRecommending;
using Payment.Application.BudgetTracking;
using Payment.Application.PurchaseViewing;
using Shared.Domain;

namespace Payment.Application.TourPurchaseTokens;

public interface ITourPurchaseTokenReadRepository
{
    Task<PageResult<PurchasedTourDto>> GetByBuyerIdAsync(Guid buyerId, int page, int pageSize);
    Task<bool> ExistsAsync(Guid buyerId, Guid tourId);
    Task<int> CountPurchasesAsync(IReadOnlyList<Guid> tourIds, DateOnly from, DateOnly to);

    // Every purchase of the buyer that is not refunded, the latest first; a refund gives the amount back to the budget.
    Task<List<BudgetPurchaseDto>> GetUnrefundedForBudgetAsync(Guid buyerId);

    // The tours with the most purchases that are not refunded, leaving out the given tours.
    Task<List<PopularTourDto>> GetMostPurchasedAsync(IReadOnlyList<Guid> excludedTourIds, int count);
}
