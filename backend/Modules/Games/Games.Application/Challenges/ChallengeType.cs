namespace Games.Application.Challenges;

public enum ChallengeType
{
    SocialChallenge,
    Quiz,
    LocationChallenge,
    // Listed among the nearby challenges and as a source in the XP history; the administrator's challenge table never holds a treasure hunt.
    TreasureHunt
}
