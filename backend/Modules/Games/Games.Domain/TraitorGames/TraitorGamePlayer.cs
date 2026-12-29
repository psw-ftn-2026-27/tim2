using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

public sealed class TraitorGamePlayer : Entity
{
    private readonly List<TraitorTask> _tasks = [];

    public Guid PlayerId { get; private set; }
    public TraitorGameResponse Response { get; private set; }
    public IReadOnlyList<TraitorTask> Tasks => _tasks;

    private TraitorGamePlayer() { }

    internal TraitorGamePlayer(Guid playerId)
        : base(Guid.NewGuid())
    {
        PlayerId = playerId;
        Response = TraitorGameResponse.Pending;
    }

    internal void Accept()
    {
        EnsureHasNotResponded();
        Response = TraitorGameResponse.Accepted;
    }

    internal void Decline()
    {
        EnsureHasNotResponded();
        Response = TraitorGameResponse.Declined;
    }

    internal void AddTask(Guid quizId, int questionIndex)
    {
        _tasks.Add(new TraitorTask(quizId, questionIndex));
    }

    private void EnsureHasNotResponded()
    {
        if (Response != TraitorGameResponse.Pending)
        {
            throw new DomainException("You have already answered this offer.");
        }
    }
}
