using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGames;

public sealed record TraitorGamePlayerDto(Guid PlayerId, TraitorGameResponse Response, bool HasLeft);
