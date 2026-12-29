using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGamePlaying;

public sealed record TraitorGamePlayerDto(Guid PlayerId, TraitorGameResponse Response);
