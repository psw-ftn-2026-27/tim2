using Games.Application.Challenges;

namespace Games.Application.XpHistory;

// ChallengeName is null when the quiz, social challenge or treasure hunt the XP came from has been deleted.
public sealed record XpGainDto(
    ChallengeType Source,
    string? ChallengeName,
    int Xp,
    DateTime EarnedAt);
