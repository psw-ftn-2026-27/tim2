namespace Games.Application.NearbyChallenges;

// The part of a nearby challenge that only a treasure hunt has. The challenge count includes the quiz.
// SolvedChallengeCount and DeadlineAt are filled only while the player has an attempt in progress.
public sealed record NearbyTreasureHuntDto(
    string Description,
    int ChallengeCount,
    int? SolvedChallengeCount,
    DateTime? DeadlineAt);
