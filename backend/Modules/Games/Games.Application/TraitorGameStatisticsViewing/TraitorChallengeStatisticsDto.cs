namespace Games.Application.TraitorGameStatisticsViewing;

// The statistics of the games of one social challenge that offers a Traitor game. All values are null without games.
public sealed record TraitorChallengeStatisticsDto(Guid ChallengeId, string ChallengeName, TraitorGameStatisticsDto Statistics);
