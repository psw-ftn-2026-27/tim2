using Games.Application.Locations;

namespace Games.Application.PeakConquestManagement;

// End is computed from Start and Duration; Location is null while the challenge has none.
public sealed record PeakChallengeDto(
    Guid Id,
    int Number,
    string Name,
    TimeOnly Start,
    TimeSpan Duration,
    TimeOnly End,
    int RequiredParticipants,
    int RangeInMeters,
    int Xp,
    string CompletionMessage,
    LocationDto? Location);
