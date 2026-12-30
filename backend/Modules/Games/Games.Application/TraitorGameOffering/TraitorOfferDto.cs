using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGameOffering;

// AcceptedPlayers holds names, never emails. FailureReason is filled only in the Failed state.
public sealed record TraitorOfferDto(
    Guid GameId,
    TraitorGameStatus Status,
    TraitorGameResponse Response,
    DateTime OfferEndsAt,
    int GameDurationInMinutes,
    List<string> AcceptedPlayers,
    int MissingPlayers,
    TraitorGameFailureReason? FailureReason);
