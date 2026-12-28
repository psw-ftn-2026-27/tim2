using Games.Application.Locations;

namespace Games.Application.SocialChallengeManagement;

public sealed record CreateSocialChallengeDto(
    string Name,
    TimeOnly Start,
    TimeSpan Duration,
    int RequiredParticipants,
    bool OffersTraitor,
    int RangeInMeters,
    int Xp,
    string CompletionMessage,
    LocationDto? Location);
