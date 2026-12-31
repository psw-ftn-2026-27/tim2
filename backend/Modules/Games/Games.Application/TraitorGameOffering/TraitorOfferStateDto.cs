using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGameOffering;

// The offer as the read repository finds it, with every player of the offer; the queries turn the players into names.
public sealed record TraitorOfferStateDto(
    Guid GameId,
    TraitorGameStatus Status,
    DateTime OfferEndsAt,
    TimeSpan GameDuration,
    TimeSpan TraitorAbsenceLimit,
    TraitorGameFailureReason? FailureReason,
    List<TraitorGamePlayerDto> Players);
