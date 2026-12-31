namespace Games.Domain.TraitorGames;

public sealed class TraitorGameStatisticsCalculator
{
    // Only finished games have an outcome, so the others are left out of everything but the rate of cancelled games.
    // The averages are per game, so every game counts the same whatever the number of its players. A game without votes
    // is left out only of the vote average. The rate of the locks with only the traitor in range is over the started
    // locks of all games together, not per game.
    public TraitorGameStatistics Calculate(List<TraitorGame> games)
    {
        var outcomes = games
            .Select(game => game.Outcome())
            .OfType<TraitorGameOutcome>()
            .ToList();
        var cancelledCount = games.Count(game => game.Status == TraitorGameStatus.Cancelled);

        // An average of nullable numbers leaves out the empty ones and is empty when there are no others.
        return new TraitorGameStatistics
        {
            TraitorWinRate = Rate(outcomes.Count(outcome => outcome.Winner() == TraitorGameWinner.Traitor), outcomes.Count),
            TraitorFoundRate = Rate(outcomes.Count(outcome => outcome.IsTraitorFound()), outcomes.Count),
            AverageSolvedTeamTaskRate = outcomes.Average(outcome => (double?)outcome.SolvedTeamTaskRate()),
            AverageTraitorVoteRate = outcomes.Average(outcome => outcome.TraitorVoteRate()),
            AveragePlayerCount = outcomes.Average(outcome => (double?)outcome.PlayerCount()),
            TraitorAloneInRangeLockRate = Rate(
                outcomes.Sum(outcome => outcome.LocksWithOnlyTraitorInRangeCount()),
                outcomes.Sum(outcome => outcome.StartedLockCount())),
            CancelledGameRate = Rate(cancelledCount, outcomes.Count + cancelledCount)
        };
    }

    private static double? Rate(int count, int total)
    {
        return total == 0 ? null : (double)count / total;
    }
}
