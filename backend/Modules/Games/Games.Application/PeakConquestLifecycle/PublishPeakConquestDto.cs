namespace Games.Application.PeakConquestLifecycle;

// LastSeenChangeAt is the LastChangedAt of the details the administrator was looking at when publishing.
public sealed record PublishPeakConquestDto(DateTime LastSeenChangeAt);
