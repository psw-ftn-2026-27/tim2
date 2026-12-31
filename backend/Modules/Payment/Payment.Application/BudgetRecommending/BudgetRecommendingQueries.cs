using Exploration.Contracts;
using Payment.Application.BudgetPlans;
using Payment.Application.Discounts;
using Payment.Application.ShoppingCarts;
using Payment.Application.TourPurchaseTokens;
using Payment.Domain.BudgetPlans;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;

namespace Payment.Application.BudgetRecommending;

// Gathers the tours the tourist could buy: published ones the tourist does not own, has not put in the
// cart and did not make, priced as of today, with how many explorers own them and whether they match the
// tourist's preferences. Which of them are recommended, and the combination, BudgetRecommendation decides.
public sealed class BudgetRecommendingQueries
{
    private readonly IBudgetPlanRepository _planRepository;
    private readonly ITourPurchaseTokenReadRepository _tokenReadRepository;
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IDiscountReadRepository _discountReadRepository;
    private readonly IExplorationApi _explorationApi;
    private readonly BudgetRecommendation _budgetRecommendation;

    public BudgetRecommendingQueries(
        IBudgetPlanRepository planRepository,
        ITourPurchaseTokenReadRepository tokenReadRepository,
        IShoppingCartReadRepository cartReadRepository,
        IDiscountReadRepository discountReadRepository,
        IExplorationApi explorationApi,
        BudgetRecommendation budgetRecommendation)
    {
        _planRepository = planRepository;
        _tokenReadRepository = tokenReadRepository;
        _cartReadRepository = cartReadRepository;
        _discountReadRepository = discountReadRepository;
        _explorationApi = explorationApi;
        _budgetRecommendation = budgetRecommendation;
    }

    public async Task<BudgetRecommendationsDto> GetRecommendationsAsync(Guid touristId, Guid planId)
    {
        var plan = await _planRepository.GetByIdAsync(planId);
        if (plan is null || plan.TouristId != touristId)
        {
            throw new NotFoundException($"Budget plan {planId} does not exist.");
        }

        var today = DiscountCalendar.Today();
        var purchases = await _tokenReadRepository.GetUnrefundedForBudgetAsync(touristId);
        var spent = plan.Spent(purchases.Select(purchase => new BudgetPurchase(purchase.PurchasedAt, purchase.Price)));
        // An ended plan gets nothing from the domain service, so Exploration is not asked about its tours.
        var tours = plan.HasEndedBefore(today)
            ? []
            : await GetCandidateToursAsync(touristId, purchases.Select(purchase => purchase.TourId), today);

        var result = _budgetRecommendation.Recommend(plan, spent, tours.Select(ToCandidate), today);

        return new BudgetRecommendationsDto(
            result.Tours.Select(candidate => Find(tours, candidate)).ToList(),
            result.Combination.Select(candidate => Find(tours, candidate)).ToList(),
            result.Combination.Sum(candidate => candidate.Price));
    }

    private async Task<List<RecommendedTourDto>> GetCandidateToursAsync(Guid touristId, IEnumerable<Guid> ownedTourIds, DateOnly today)
    {
        var cart = await _cartReadRepository.GetByBuyerIdAsync(touristId);
        var excludedTourIds = ownedTourIds.Concat(cart?.Items.Select(item => item.TourId) ?? []).ToHashSet();
        var published = await _explorationApi.GetPublishedToursAsync();
        var tours = published.Where(tour => tour.AuthorId != touristId && !excludedTourIds.Contains(tour.TourId)).ToList();
        var tourIds = tours.Select(tour => tour.TourId).ToList();

        var purchaseCounts = (await _tokenReadRepository.GetPurchaseCountsAsync(tourIds))
            .ToDictionary(count => count.TourId, count => count.PurchaseCount);
        var preferred = (await _explorationApi.GetToursMatchingPreferencesAsync(touristId, tourIds)).ToHashSet();
        var discounts = await _discountReadRepository.GetActiveAsync(today);

        return tours
            .Select(tour => new RecommendedTourDto(
                tour.TourId,
                tour.Name,
                PriceToday(tour, discounts),
                purchaseCounts.GetValueOrDefault(tour.TourId),
                preferred.Contains(tour.TourId)))
            .ToList();
    }

    private static int PriceToday(PublishedTourSummary tour, List<ActiveDiscountDto> discounts)
    {
        var discount = discounts.FirstOrDefault(discount => discount.ProductEntityId == tour.TourId);

        return discount is null ? tour.Price : Discount.Apply(discount.DiscountPercent, tour.Price);
    }

    private static BudgetCandidate ToCandidate(RecommendedTourDto tour)
    {
        return new BudgetCandidate(tour.TourId, tour.Price, tour.PurchaseCount, tour.MatchesPreferences);
    }

    private static RecommendedTourDto Find(List<RecommendedTourDto> tours, BudgetCandidate candidate)
    {
        return tours.Single(tour => tour.TourId == candidate.TourId);
    }
}
