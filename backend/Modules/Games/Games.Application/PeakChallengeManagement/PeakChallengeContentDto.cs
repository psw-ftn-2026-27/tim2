using Games.Application.Locations;

namespace Games.Application.PeakChallengeManagement;

// What the administrator enters for one challenge, the same when adding and when changing it.
public sealed record PeakChallengeContentDto(
    string Name,
    TimeOnly Start,
    TimeSpan Duration,
    int RequiredParticipants,
    int RangeInMeters,
    int Xp,
    string CompletionMessage,
    LocationDto? Location);
