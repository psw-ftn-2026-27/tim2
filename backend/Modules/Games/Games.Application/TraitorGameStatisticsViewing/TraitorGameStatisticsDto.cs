namespace Games.Application.TraitorGameStatisticsViewing;

// The rates are fractions from 0 to 1, and the player count is a plain number. A value that cannot be computed is
// null, never 0.
public sealed record TraitorGameStatisticsDto(
    double? TraitorWinRate,
    double? TraitorFoundRate,
    double? AverageSolvedTeamTaskRate,
    double? AverageTraitorVoteRate,
    double? AveragePlayerCount,
    double? TraitorAloneInRangeLockRate,
    double? CancelledGameRate);
