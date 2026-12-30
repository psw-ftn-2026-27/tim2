using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGameStatisticsViewing;

// The outcome of a game is never saved, so the statistics load the finished games and let the domain calculate
// them, like PersonalGoalsQueries.GetHistoryAsync. Every value depends on every finished game, so all of them are
// loaded; the queries do not finish games whose voting has expired and do not save the result.
public sealed class TraitorGameStatisticsViewingQueries
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly TraitorGameStatisticsCalculator _statisticsCalculator;

    public TraitorGameStatisticsViewingQueries(
        ITraitorGameRepository gameRepository,
        TraitorGameStatisticsCalculator statisticsCalculator)
    {
        _gameRepository = gameRepository;
        _statisticsCalculator = statisticsCalculator;
    }

    public async Task<TraitorGameStatisticsDto> GetStatisticsAsync()
    {
        var games = await _gameRepository.GetAllFinishedAsync();

        var statistics = _statisticsCalculator.Calculate(games);
        return new TraitorGameStatisticsDto(
            statistics.TraitorWinRate,
            statistics.TraitorFoundRate,
            statistics.AverageSolvedTeamTaskRate,
            statistics.AverageTraitorVoteRate,
            statistics.AveragePlayerCount,
            statistics.TraitorAloneInRangeLockRate);
    }
}
