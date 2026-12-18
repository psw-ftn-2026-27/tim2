using Games.Application.PersonalGoals;
using Games.Domain.PersonalGoals;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PersonalGoals;

internal sealed class PersonalGoalRepository : IPersonalGoalRepository
{
    private readonly GamesDbContext _dbContext;

    public PersonalGoalRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PersonalGoal?> GetByIdAndPlayerAsync(Guid id, Guid playerId)
    {
        return _dbContext.PersonalGoals.FirstOrDefaultAsync(goal => goal.Id == id && goal.PlayerId == playerId);
    }

    public Task<List<PersonalGoal>> GetAllByPlayerAsync(Guid playerId)
    {
        return _dbContext.PersonalGoals
            .Where(goal => goal.PlayerId == playerId)
            .ToListAsync();
    }

    public void Add(PersonalGoal goal)
    {
        _dbContext.PersonalGoals.Add(goal);
    }

    public void Remove(PersonalGoal goal)
    {
        _dbContext.PersonalGoals.Remove(goal);
    }
}
