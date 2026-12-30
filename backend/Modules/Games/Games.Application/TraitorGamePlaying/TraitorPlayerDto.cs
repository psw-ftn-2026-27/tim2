namespace Games.Application.TraitorGamePlaying;

// A player who accepted the offer. Name is never an email, and nothing here tells who the traitor is.
public sealed record TraitorPlayerDto(Guid PlayerId, string Name);
