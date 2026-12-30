namespace Games.Domain.TraitorGames;

// A point the traitor locked. It is written once and never changes, so it is a value object of the game; whether it
// is pending, active or over is calculated from the time and never stored.
public sealed record TraitorPointLock
{
    public Guid QuizId { get; private init; }
    public DateTime ActivatedAt { get; private init; }
    public DateTime StartsAt { get; private init; }
    public DateTime EndsAt { get; private init; }
    // The players still in the game who were in range of the point at the activation, the traitor among them. Only the
    // activation is recorded, so a player who leaves or walks away afterwards stays here.
    public List<Guid> PlayersInRangeIds { get; private init; }

    private TraitorPointLock()
    {
        PlayersInRangeIds = null!;
    }

    // Created only by TraitorGame.LockPoint, which checks the rules of the whole game.
    internal TraitorPointLock(Guid quizId, IReadOnlyList<Guid> playersInRangeIds, TimeSpan delay, TimeSpan duration, DateTime activatedAt)
    {
        QuizId = quizId;
        ActivatedAt = activatedAt;
        StartsAt = activatedAt + delay;
        EndsAt = StartsAt + duration;
        PlayersInRangeIds = [.. playersInRangeIds];
    }

    public bool IsActive(DateTime now)
    {
        return StartsAt <= now && now < EndsAt;
    }

    public bool IsPendingOrActive(DateTime now)
    {
        return now < EndsAt;
    }

    public bool OnlyTraitorInRange(Guid traitorId)
    {
        return PlayersInRangeIds.Count == 1 && PlayersInRangeIds[0] == traitorId;
    }
}
