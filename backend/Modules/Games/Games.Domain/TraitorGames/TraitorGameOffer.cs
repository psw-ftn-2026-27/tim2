using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// The rules of the offer: its deadlines, the number of confirmations and who may play. Everything is calculated from
// the players' answers and nothing is stored or changed here; TraitorGame checks its status and changes the state.
internal sealed class TraitorGameOffer
{
    private static readonly TimeSpan LateRequestLimit = TimeSpan.FromMinutes(1);

    private readonly IReadOnlyList<TraitorGamePlayer> _players;
    private readonly DateTime _endsAt;

    internal TraitorGameOffer(IReadOnlyList<TraitorGamePlayer> players, DateTime endsAt)
    {
        _players = players;
        _endsAt = endsAt;
    }

    internal bool IsOpenAt(DateTime now)
    {
        return now < _endsAt;
    }

    // Longer than the offer is open, because its first request after the end may come up to a minute late.
    internal bool IsActiveAt(DateTime now)
    {
        return now <= _endsAt + LateRequestLimit;
    }

    internal bool IsReadyToStart(DateTime now)
    {
        var everyoneAnswered = CountPlayers(TraitorGameResponse.Pending) == 0;
        return (everyoneAnswered || !IsOpenAt(now))
            && CountPlayers(TraitorGameResponse.Accepted) >= TraitorGame.MinimumPlayers;
    }

    // Empty while the game can still start. The players who have not answered count as possible confirmations only
    // until the end of the offer. An offer with enough confirmations fails only when its first request after the end
    // comes more than a minute late.
    internal TraitorGameFailureReason? FailureReasonAt(DateTime now)
    {
        var pending = IsOpenAt(now) ? CountPlayers(TraitorGameResponse.Pending) : 0;
        if (CountPlayers(TraitorGameResponse.Accepted) + pending < TraitorGame.MinimumPlayers)
        {
            return TraitorGameFailureReason.NotEnoughPlayers;
        }

        return IsActiveAt(now) ? null : TraitorGameFailureReason.StartedTooLate;
    }

    internal void EnsureOrderAndTraitorAccepted(IReadOnlyList<Guid> playerOrder, Guid traitorId)
    {
        var acceptedIds = _players
            .Where(player => player.Response == TraitorGameResponse.Accepted)
            .Select(player => player.PlayerId)
            .ToHashSet();
        // The set is equal only when nobody is missing or extra, and the count only when nobody is repeated.
        if (playerOrder.Count != acceptedIds.Count || !acceptedIds.SetEquals(playerOrder))
        {
            throw new DomainException("The order of a Traitor game must hold exactly the players who accepted the offer.");
        }
        if (!acceptedIds.Contains(traitorId))
        {
            throw new DomainException("The traitor must be one of the players who accepted the offer.");
        }
    }

    private int CountPlayers(TraitorGameResponse response)
    {
        return _players.Count(player => player.Response == response);
    }
}
