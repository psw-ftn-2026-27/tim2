using Games.Application.Challenges;

namespace Games.Application.NearbyChallenges;

// MetersToRange is 0 when the player is inside the challenge range.
// IsStarted means an attempt exists for a quiz, and that the player is in the active run for a social challenge,
// and that an attempt exists in the current round for a location challenge.
// EarnedXp holds the XP the player earned by solving the challenge (the quiz attempt, the latest solved run of a social
// challenge, the attempt of the current round of a location challenge) and stays null until then; IsSolved is derived from it.
// Social holds the fields only a social challenge has and is null for the other types.
// For a treasure hunt, the location and the range are those of its quiz, IsStarted means an attempt in progress whose
// deadline has not passed, and EarnedXp is the XP awarded for completing it. TreasureHunt holds the fields only a
// treasure hunt has and is null for the other types.
public sealed record NearbyChallengeDto(
    Guid Id,
    ChallengeType Type,
    string Name,
    int Xp,
    double Latitude,
    double Longitude,
    double DistanceInMeters,
    int MetersToRange,
    bool IsStarted,
    bool IsSolved,
    int? EarnedXp,
    NearbySocialChallengeDto? Social,
    NearbyTreasureHuntDto? TreasureHunt);
