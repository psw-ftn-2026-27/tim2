namespace Games.Application.Challenges;

public enum ChallengeType
{
    SocialChallenge,
    Quiz,
    LocationChallenge,
    // Listed only among the nearby challenges; the administrator's challenge table never holds a treasure hunt.
    TreasureHunt
}
