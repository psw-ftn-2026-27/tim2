namespace Games.Domain.TraitorGames;

public sealed class TraitorGameStatisticsCalculator
{
    // Only finished games have an outcome, so the others are left out. The averages are per game, so every game
    // counts the same whatever the number of its players. A game without votes is left out only of the vote average.
    public TraitorGameStatistics Calculate(List<TraitorGame> games)
    {
        var outcomes = games
            .Select(game => game.Outcome())
            .OfType<TraitorGameOutcome>()
            .ToList();
        if (outcomes.Count == 0)
        {
            return new TraitorGameStatistics(null, null, null, null, null);
        }

        var traitorVoteRates = outcomes
            .Select(outcome => outcome.TraitorVoteRate())
            .OfType<double>()
            .ToList();

        return new TraitorGameStatistics(
            (double)outcomes.Count(outcome => outcome.Winner() == TraitorGameWinner.Traitor) / outcomes.Count,
            (double)outcomes.Count(outcome => outcome.IsTraitorFound()) / outcomes.Count,
            outcomes.Average(outcome => outcome.SolvedTeamTaskRate()),
            traitorVoteRates.Count == 0 ? null : traitorVoteRates.Average(),
            outcomes.Average(outcome => outcome.PlayerCount()));
    }
}
