namespace Games.Application.TraitorGameStatisticsViewing;

// AllChallenges is calculated over every game, also those of a challenge that no longer offers a Traitor game or no
// longer exists, which has no row in Challenges.
public sealed record TraitorStatisticsOverviewDto(List<TraitorChallengeStatisticsDto> Challenges, TraitorGameStatisticsDto AllChallenges);
