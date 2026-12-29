namespace Games.Domain.TraitorGames;

// The vote of a player. It is written once and never changes, so it is a value object of the player.
public sealed record TraitorVote
{
    public Guid VotedForPlayerId { get; private init; }

    private TraitorVote() { }

    public TraitorVote(Guid votedForPlayerId)
    {
        VotedForPlayerId = votedForPlayerId;
    }
}
