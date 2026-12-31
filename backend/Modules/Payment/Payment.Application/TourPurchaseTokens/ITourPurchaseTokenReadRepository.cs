using Payment.Application.BudgetRecommending;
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

    // How many purchases that are not refunded each of the given tours has. A tour nobody owns is left out.
    Task<List<TourPurchaseCountDto>> GetPurchaseCountsAsync(IReadOnlyList<Guid> tourIds);
}
