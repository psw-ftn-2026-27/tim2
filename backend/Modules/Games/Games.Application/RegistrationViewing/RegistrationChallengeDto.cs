using Games.Application.PeakConquests;

namespace Games.Application.RegistrationViewing;

// A challenge of the conquest with the progress of the club and of the user who asks.
// HasTakenPart tells that the user was in the attempt when it was solved, and only then CompletionMessage is not null.
// EarnedXp is what the user got for this solution; it is null for one who took no part or already had the XP.
// IsAlreadyAwarded tells that the user has the XP of this challenge from any registration, this one included.
public sealed record RegistrationChallengeDto(
    PlayerPeakChallengeDto Challenge,
    RegistrationChallengeState State,
    bool HasTakenPart,
    int? EarnedXp,
    bool IsAlreadyAwarded,
    string? CompletionMessage);
