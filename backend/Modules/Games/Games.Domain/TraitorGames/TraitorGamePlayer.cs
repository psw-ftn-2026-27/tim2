using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

public sealed class TraitorGamePlayer : Entity
{
    private readonly List<TraitorTask> _tasks = [];

    public Guid PlayerId { get; private set; }
    public TraitorGameResponse Response { get; private set; }
    public IReadOnlyList<TraitorTask> Tasks => _tasks;
    // Empty until the player votes; still empty after the voting means that the player abstained.
    public TraitorVote? Vote { get; private set; }
    // Empty while the player is in the game. The traitor never gets it, since their leaving cancels the game.
    public DateTime? LeftAt { get; private set; }
    // The last check of the traitor, starting with the start of the game; empty for every other player.
    public DateTime? LastSeenAt { get; private set; }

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

    // Returns the index of the task's question. A player opens and answers only their own tasks.
    internal int OpenTask(Guid quizId)
    {
        var task = GetTask(quizId);
        task.EnsureIsNotAnswered();
        return task.QuestionIndex;
    }

    internal void AnswerTask(Guid quizId, TraitorTaskAnswer answer)
    {
        GetTask(quizId).RecordAnswer(answer);
    }

    internal bool HasAnsweredAllTasks()
    {
        return _tasks.All(task => task.Answer is not null);
    }

    // Called only by TraitorGame, which checks the phase and the chosen player. A vote is final.
    internal void CastVote(Guid votedForPlayerId)
    {
        if (Vote is not null)
        {
            throw new DomainException("You have already voted.");
        }
        Vote = new TraitorVote(votedForPlayerId);
    }

    // A vote is final, so the player who gave it stays in the game to its end.
    internal void EnsureCanLeave()
    {
        if (Vote is not null)
        {
            throw new DomainException("You have already voted, so you cannot leave this Traitor game.");
        }
    }

    internal void Leave(DateTime now)
    {
        LeftAt = now;
    }

    internal void RecordPresence(DateTime now)
    {
        LastSeenAt = now;
    }

    // A player's two tasks are on two different quizzes, so the quiz finds the task.
    private TraitorTask GetTask(Guid quizId)
    {
        var task = _tasks.FirstOrDefault(candidate => candidate.QuizId == quizId);
        if (task is null)
        {
            throw new DomainException("This is not one of your tasks.");
        }
        return task;
    }

    private void EnsureHasNotResponded()
    {
        if (Response != TraitorGameResponse.Pending)
        {
            throw new DomainException("You have already answered this offer.");
        }
    }
}
