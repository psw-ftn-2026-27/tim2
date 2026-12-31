using Games.Application.SocialChallenges;
using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGameStatisticsViewing;

// The outcome of a game is never saved, so the statistics load the finished and cancelled games and let the domain
// calculate them, like PersonalGoalsQueries.GetHistoryAsync. Every value depends on every such game, so all of them are
// loaded; the queries do not finish games whose voting has expired and do not save the result.
public sealed class TraitorGameStatisticsViewingQueries
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly ISocialChallengeReadRepository _challengeReadRepository;
    private readonly TraitorGameStatisticsCalculator _statisticsCalculator;

    public TraitorGameStatisticsViewingQueries(
        ITraitorGameRepository gameRepository,
        ISocialChallengeReadRepository challengeReadRepository,
        TraitorGameStatisticsCalculator statisticsCalculator)
    {
        _gameRepository = gameRepository;
        _challengeReadRepository = challengeReadRepository;
        _statisticsCalculator = statisticsCalculator;
    }

    // The values of all challenges are calculated over all games together, not as an average of the rows.
    public async Task<TraitorStatisticsOverviewDto> GetStatisticsAsync()
    {
        var games = await _gameRepository.GetAllFinishedAndCancelledAsync();
        var challenges = await _challengeReadRepository.GetAllOfferingTraitorAsync();

        var gamesByChallenge = games.ToLookup(game => game.ChallengeId);
        var rows = challenges
            .Select(challenge => new TraitorChallengeStatisticsDto(
                challenge.ChallengeId,
                challenge.Name,
                Calculate(gamesByChallenge[challenge.ChallengeId].ToList())))
            .ToList();
        return new TraitorStatisticsOverviewDto(rows, Calculate(games));
    }

    private TraitorGameStatisticsDto Calculate(List<TraitorGame> games)
    {
        var statistics = _statisticsCalculator.Calculate(games);
        return new TraitorGameStatisticsDto(
            TraitorWinRate: statistics.TraitorWinRate,
            TraitorFoundRate: statistics.TraitorFoundRate,
            AverageSolvedTeamTaskRate: statistics.AverageSolvedTeamTaskRate,
            AverageTraitorVoteRate: statistics.AverageTraitorVoteRate,
            AveragePlayerCount: statistics.AveragePlayerCount,
            TraitorAloneInRangeLockRate: statistics.TraitorAloneInRangeLockRate,
            CancelledGameRate: statistics.CancelledGameRate);
    }
}
