namespace Games.Application.TraitorGameVoting;

// VotedForPlayerId is empty for a player who abstained.
public sealed record TraitorRevealedVoteDto(Guid PlayerId, Guid? VotedForPlayerId);
