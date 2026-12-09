using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public interface IPersonalGoalRepository
{
    Task<PersonalGoal?> GetByIdAndPlayerAsync(Guid id, Guid playerId);
    Task<List<PersonalGoal>> GetAllByPlayerAsync(Guid playerId);
    void Add(PersonalGoal goal);
    void Remove(PersonalGoal goal);
}
