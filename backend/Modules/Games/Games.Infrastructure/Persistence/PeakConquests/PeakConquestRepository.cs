using Games.Application.PeakConquests;
using Games.Domain.PeakConquests;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PeakConquests;

internal sealed class PeakConquestRepository : IPeakConquestRepository
{
    private readonly GamesDbContext _dbContext;

    public PeakConquestRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PeakConquest?> GetByIdAsync(Guid id)
    {
        return _dbContext.PeakConquests.FirstOrDefaultAsync(conquest => conquest.Id == id);
    }

    public Task<PeakConquest?> GetPublishedByIdAsync(Guid id)
    {
        return _dbContext.PeakConquests.FirstOrDefaultAsync(conquest => conquest.Id == id && conquest.Status == PeakConquestStatus.Published);
    }

    public void Add(PeakConquest conquest)
    {
        _dbContext.PeakConquests.Add(conquest);
    }

    public void Remove(PeakConquest conquest)
    {
        _dbContext.PeakConquests.Remove(conquest);
    }
}
