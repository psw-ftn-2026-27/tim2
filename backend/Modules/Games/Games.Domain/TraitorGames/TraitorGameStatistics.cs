namespace Games.Domain.TraitorGames;

// The rates are fractions from 0 to 1, and the player count is a plain number. A value that cannot be computed is
// null, never 0.
public sealed record TraitorGameStatistics
{
    public double? TraitorWinRate { get; init; }
    public double? TraitorFoundRate { get; init; }
    public double? AverageSolvedTeamTaskRate { get; init; }
    public double? AverageTraitorVoteRate { get; init; }
    public double? AveragePlayerCount { get; init; }
    public double? TraitorAloneInRangeLockRate { get; init; }
    public double? CancelledGameRate { get; init; }
}
