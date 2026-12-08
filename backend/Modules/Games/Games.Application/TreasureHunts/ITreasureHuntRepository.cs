using Games.Domain.TreasureHunts;

namespace Games.Application.TreasureHunts;

public interface ITreasureHuntRepository
{
    Task<TreasureHunt?> GetByIdAsync(Guid id);
    void Add(TreasureHunt treasureHunt);
    void Remove(TreasureHunt treasureHunt);
}
