namespace Games.Application.TreasureHuntManagement;

// The location challenges are numbered 2 to N by their position in the list; the quiz is number 1.
public sealed record UpdateTreasureHuntDto(
    string Name,
    string Description,
    int Xp,
    HuntQuizDto Quiz,
    List<HuntLocationChallengeDto> LocationChallenges);
