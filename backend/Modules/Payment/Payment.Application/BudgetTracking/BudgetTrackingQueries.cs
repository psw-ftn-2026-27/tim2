using Payment.Application.BudgetPlans;
using Payment.Application.Discounts;
using Payment.Application.TourPurchaseTokens;
using Payment.Domain.BudgetPlans;
using Shared.Domain.Exceptions;

namespace Payment.Application.BudgetTracking;

// What a plan has spent is derived by the plan from the purchases, so the plans are loaded as aggregates.
public sealed class BudgetTrackingQueries
{
    private readonly IBudgetPlanRepository _planRepository;
    private readonly ITourPurchaseTokenReadRepository _tokenReadRepository;
    private readonly BudgetAnalysis _budgetAnalysis;

    public BudgetTrackingQueries(
        IBudgetPlanRepository planRepository,
        ITourPurchaseTokenReadRepository tokenReadRepository,
        BudgetAnalysis budgetAnalysis)
    {
        _planRepository = planRepository;
        _tokenReadRepository = tokenReadRepository;
        _budgetAnalysis = budgetAnalysis;
    }

    public async Task<List<BudgetPlanDto>> GetMyPlansAsync(Guid touristId)
    {
        var plans = await _planRepository.GetByTouristAsync(touristId);
        var purchases = await GetPurchasesAsync(touristId);

        return plans.Select(plan => ToDto(plan, purchases)).ToList();
    }

    public async Task<BudgetPlanDetailsDto> GetPlanAsync(Guid touristId, Guid planId)
    {
        var plan = await _planRepository.GetByIdAsync(planId);
        if (plan is null || plan.TouristId != touristId)
        {
            throw new NotFoundException($"Budget plan {planId} does not exist.");
        }

        var purchases = await _tokenReadRepository.GetUnrefundedForBudgetAsync(touristId);
        var counted = purchases.Where(purchase => plan.Counts(purchase.PurchasedAt)).ToList();
        var budgetPurchases = ToBudgetPurchases(purchases);
        var analysis = _budgetAnalysis.Analyze(plan, budgetPurchases, DiscountCalendar.Today());

        return new BudgetPlanDetailsDto(ToDto(plan, budgetPurchases), counted, ToDto(analysis));
    }

    // The plans that a purchase of the given amount made today would take over their budget, so that
    // the cart can warn before the tourist buys.
    public async Task<List<BudgetPlanDto>> GetPlansExceededByAsync(Guid touristId, int amount)
    {
        var plans = await _planRepository.GetByTouristAsync(touristId);
        var purchases = await GetPurchasesAsync(touristId);
        var today = DiscountCalendar.Today();

        return plans
            .Where(plan => plan.WouldBeExceededBy(amount, plan.Spent(purchases), today))
            .Select(plan => ToDto(plan, purchases))
            .ToList();
    }

    private async Task<List<BudgetPurchase>> GetPurchasesAsync(Guid touristId)
    {
        return ToBudgetPurchases(await _tokenReadRepository.GetUnrefundedForBudgetAsync(touristId));
    }

    private static List<BudgetPurchase> ToBudgetPurchases(List<BudgetPurchaseDto> purchases)
    {
        return purchases.Select(purchase => new BudgetPurchase(purchase.PurchasedAt, purchase.Price)).ToList();
    }

    private static BudgetAnalysisDto ToDto(BudgetAnalysisResult analysis)
    {
        return new BudgetAnalysisDto(
            analysis.PurchaseCount,
            analysis.LargestPurchase,
            analysis.ElapsedDays,
            analysis.DaysLeft,
            analysis.AveragePerDay,
            analysis.ProjectedSpent,
            analysis.ProjectedUsage,
            analysis.DailyLimit,
            analysis.NearLimitReachedOn,
            analysis.ExceededOn,
            analysis.Days.Select(day => new DailySpendingDto(day.Day, day.Spent, day.SpentByEndOfDay)).ToList());
    }

    private static BudgetPlanDto ToDto(BudgetPlan plan, List<BudgetPurchase> purchases)
    {
        var spent = plan.Spent(purchases);

        return new BudgetPlanDto(plan.Id, plan.Name, plan.Amount, plan.Period.StartsOn, plan.Period.EndsOn, spent, plan.Remaining(spent), plan.Usage(spent));
    }
}
