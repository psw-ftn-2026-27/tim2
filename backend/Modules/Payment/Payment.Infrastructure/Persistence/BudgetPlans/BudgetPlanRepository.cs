using Microsoft.EntityFrameworkCore;
using Payment.Application.BudgetPlans;
using Payment.Domain.BudgetPlans;

namespace Payment.Infrastructure.Persistence.BudgetPlans;

internal sealed class BudgetPlanRepository : IBudgetPlanRepository
{
    private readonly PaymentDbContext _dbContext;

    public BudgetPlanRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<BudgetPlan?> GetByIdAsync(Guid id)
    {
        return _dbContext.BudgetPlans.FirstOrDefaultAsync(plan => plan.Id == id);
    }

    public Task<List<BudgetPlan>> GetByTouristAsync(Guid touristId)
    {
        return _dbContext.BudgetPlans
            .Where(plan => plan.TouristId == touristId)
            .OrderByDescending(plan => plan.Period.StartsOn)
            .ThenBy(plan => plan.Name)
            .ToListAsync();
    }

    public void Add(BudgetPlan plan)
    {
        _dbContext.BudgetPlans.Add(plan);
    }

    public void Remove(BudgetPlan plan)
    {
        _dbContext.BudgetPlans.Remove(plan);
    }
}
