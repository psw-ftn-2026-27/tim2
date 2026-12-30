namespace Games.Domain.TraitorGames;

// The rates are fractions from 0 to 1, and the player count is a plain number. A value that cannot be computed is
// null, never 0.
public sealed record TraitorGameStatistics
{
    public double? TraitorWinRate { get; }
    public double? TraitorFoundRate { get; }
    public double? AverageSolvedTeamTaskRate { get; }
    public double? AverageTraitorVoteRate { get; }
    public double? AveragePlayerCount { get; }
    public double? TraitorAloneInRangeLockRate { get; }

    public TraitorGameStatistics(
        double? traitorWinRate,
        double? traitorFoundRate,
        double? averageSolvedTeamTaskRate,
        double? averageTraitorVoteRate,
        double? averagePlayerCount,
        double? traitorAloneInRangeLockRate)
    {
        TraitorWinRate = traitorWinRate;
        TraitorFoundRate = traitorFoundRate;
        AverageSolvedTeamTaskRate = averageSolvedTeamTaskRate;
        AverageTraitorVoteRate = averageTraitorVoteRate;
        AveragePlayerCount = averagePlayerCount;
        TraitorAloneInRangeLockRate = traitorAloneInRangeLockRate;
    }
}
