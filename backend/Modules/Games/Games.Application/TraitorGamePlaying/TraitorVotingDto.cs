namespace Games.Application.TraitorGamePlaying;

// How many of the players have voted, but not who. VotedForPlayerId is the vote of the player who asks, empty until
// they vote.
public sealed record TraitorVotingDto(DateTime EndsAt, int VotedCount, int PlayerCount, Guid? VotedForPlayerId);
