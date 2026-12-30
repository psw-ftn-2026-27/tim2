using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TraitorGames;

internal sealed class TraitorGameRepository : ITraitorGameRepository
{
    private readonly GamesDbContext _dbContext;

    public TraitorGameRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TraitorGame?> GetByIdAsync(Guid id)
    {
        return _dbContext.TraitorGames.FirstOrDefaultAsync(game => game.Id == id);
    }

    // Whether such a game is still active is decided by the game itself, so only the games in a final state
    // are left out here.
    public Task<List<TraitorGame>> GetUnfinishedAcceptedByPlayerAsync(Guid playerId, Guid excludedGameId)
    {
        return _dbContext.TraitorGames
            .Where(game => game.Id != excludedGameId
                && game.Status != TraitorGameStatus.Failed
                && game.Status != TraitorGameStatus.Finished
                && game.Status != TraitorGameStatus.Cancelled
                && game.Players.Any(player => player.PlayerId == playerId && player.Response == TraitorGameResponse.Accepted))
            .ToListAsync();
    }

    // Only to read fewer games; which games count in which value is decided by TraitorGameStatisticsCalculator.
    public Task<List<TraitorGame>> GetAllFinishedAndCancelledAsync()
    {
        return _dbContext.TraitorGames
            .Where(game => game.Status == TraitorGameStatus.Finished || game.Status == TraitorGameStatus.Cancelled)
            .ToListAsync();
    }

    public void Add(TraitorGame game)
    {
        _dbContext.TraitorGames.Add(game);
    }
}
