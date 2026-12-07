using Games.Domain.TreasureHunts;

namespace Games.Application.TreasureHuntManagement;

// The location challenges are numbered 2 to N by their position in the list; the quiz is number 1.
public sealed record TreasureHuntDto(
    Guid Id,
    string Name,
    string Description,
    int Xp,
    TreasureHuntStatus Status,
    HuntQuizDto Quiz,
    List<HuntLocationChallengeDto> LocationChallenges);
