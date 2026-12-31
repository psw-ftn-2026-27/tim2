using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGameOffering;

// AcceptedPlayers holds names, never emails. FailureReason is filled only in the Failed state. HasLeft tells whether the
// player who asks left the game; a game cancelled because the traitor left is in the Cancelled state.
// TraitorAbsenceLimitInMinutes goes to every player alike, so it does not tell who the traitor is.
public sealed record TraitorOfferDto(
    Guid GameId,
    TraitorGameStatus Status,
    TraitorGameResponse Response,
    DateTime OfferEndsAt,
    int GameDurationInMinutes,
    int TraitorAbsenceLimitInMinutes,
    List<string> AcceptedPlayers,
    int MissingPlayers,
    TraitorGameFailureReason? FailureReason,
    bool HasLeft);
