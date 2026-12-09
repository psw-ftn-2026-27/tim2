using Exploration.Contracts;
using Payment.Application.TourPurchaseTokens;
using Shared.Domain;

namespace Payment.Application.PurchaseViewing;

public sealed class PurchaseViewingQueries
{
    private readonly ITourPurchaseTokenReadRepository _tokenReadRepository;
    private readonly IExplorationApi _explorationApi;

    public PurchaseViewingQueries(ITourPurchaseTokenReadRepository tokenReadRepository, IExplorationApi explorationApi)
    {
        _tokenReadRepository = tokenReadRepository;
        _explorationApi = explorationApi;
    }

    public async Task<PageResult<PurchasedTourDto>> GetPurchasedToursAsync(Guid buyerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var purchases = await _tokenReadRepository.GetByBuyerIdAsync(buyerId, page, pageSize);
        var startedTourIds = await _explorationApi.GetStartedTourIdsAsync(buyerId, purchases.Items.Select(purchase => purchase.TourId).ToList());
        var items = purchases.Items
            .Select(purchase => purchase with { IsStarted = startedTourIds.Contains(purchase.TourId) })
            .ToList();

        return new PageResult<PurchasedTourDto>(items, purchases.TotalCount);
    }
}
