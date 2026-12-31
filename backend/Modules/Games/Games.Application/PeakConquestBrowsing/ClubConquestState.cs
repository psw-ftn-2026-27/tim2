namespace Games.Application.PeakConquestBrowsing;

// What a published conquest is for one club. Available means that the club can register for it now, as far as its badges
// and its other registrations are concerned.
public enum ClubConquestState
{
    Available,
    Registered,
    Completed,
    MissingBadges
}
