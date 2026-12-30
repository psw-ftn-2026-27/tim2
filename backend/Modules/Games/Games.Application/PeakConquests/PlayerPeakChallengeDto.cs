using Games.Application.Locations;

namespace Games.Application.PeakConquests;

// Has no completion message, because players see it only after they solve the challenge. End is computed from Start and Duration.
public sealed record PlayerPeakChallengeDto(
    Guid Id,
    int Number,
    string Name,
    TimeOnly Start,
    TimeSpan Duration,
    TimeOnly End,
    int RequiredParticipants,
    int RangeInMeters,
    int Xp,
    LocationDto Location);
