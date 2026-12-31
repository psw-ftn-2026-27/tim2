using Payment.Application.BudgetPlans;
using Payment.Domain.BudgetPlans;
using Shared.Domain.Exceptions;

namespace Payment.Application.BudgetPlanning;

public sealed class BudgetPlanningService
{
    private readonly IBudgetPlanRepository _planRepository;
    private readonly IUnitOfWork _unitOfWork;

    public BudgetPlanningService(IBudgetPlanRepository planRepository, IUnitOfWork unitOfWork)
    {
        _planRepository = planRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreatePlanAsync(Guid touristId, CreateBudgetPlanDto dto)
    {
        var plan = new BudgetPlan(touristId, dto.Name, dto.Amount, new BudgetPeriod(dto.StartsOn, dto.EndsOn));
        _planRepository.Add(plan);
        await _unitOfWork.SaveChangesAsync();

        return plan.Id;
    }

    public async Task UpdatePlanAsync(Guid touristId, Guid planId, UpdateBudgetPlanDto dto)
    {
        var plan = await GetOwnPlanAsync(touristId, planId);
        plan.Change(dto.Name, dto.Amount, new BudgetPeriod(dto.StartsOn, dto.EndsOn));

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeletePlanAsync(Guid touristId, Guid planId)
    {
        var plan = await GetOwnPlanAsync(touristId, planId);

        _planRepository.Remove(plan);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<BudgetPlan> GetOwnPlanAsync(Guid touristId, Guid planId)
    {
        var plan = await _planRepository.GetByIdAsync(planId);
        if (plan is null || plan.TouristId != touristId)
        {
            throw new NotFoundException($"Budget plan {planId} does not exist.");
        }

        return plan;
    }
}
