using Payment.Domain.BudgetPlans;

namespace Payment.Application.BudgetPlans;

public interface IBudgetPlanRepository
{
    Task<BudgetPlan?> GetByIdAsync(Guid id);

    // A tourist's own plans, a naturally small list, with the ones that start latest first.
    Task<List<BudgetPlan>> GetByTouristAsync(Guid touristId);

    void Add(BudgetPlan plan);

    void Remove(BudgetPlan plan);
}
