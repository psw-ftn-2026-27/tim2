namespace Games.Domain.TraitorGames;

// Who gets which task at the start of a Traitor game. It does not depend on the state of the game, only on the order
// of the players and the shuffled points, so the same order and points always give the same tasks.
// The player at place i of the order gets the points i mod T and (i + 1) mod T, where T = min(N, K).
// Players on the same point take the next question of the point's shuffled list, round and round.
public sealed class TraitorTaskAssignment
{
    private readonly IReadOnlyList<Guid> _playerOrder;
    private readonly IReadOnlyList<TraitorTaskPoint> _points;
    // How many questions each point has handed out so far.
    private readonly int[] _handedOutQuestions;

    public TraitorTaskAssignment(IReadOnlyList<Guid> playerOrder, IReadOnlyList<TraitorTaskPoint> points)
    {
        _playerOrder = playerOrder;
        _points = points.Take(Math.Min(playerOrder.Count, points.Count)).ToList();
        _handedOutQuestions = new int[_points.Count];
    }

    public List<TraitorAssignedTask> Assign()
    {
        Array.Clear(_handedOutQuestions);
        var tasks = new List<TraitorAssignedTask>();
        for (var place = 0; place < _playerOrder.Count; place++)
        {
            tasks.Add(NextTask(_playerOrder[place], place % _points.Count));
            tasks.Add(NextTask(_playerOrder[place], (place + 1) % _points.Count));
        }
        return tasks;
    }

    private TraitorAssignedTask NextTask(Guid playerId, int pointIndex)
    {
        var point = _points[pointIndex];
        var questionIndex = point.QuestionIndexes[_handedOutQuestions[pointIndex] % point.QuestionIndexes.Count];
        _handedOutQuestions[pointIndex]++;
        return new TraitorAssignedTask(playerId, point.QuizId, questionIndex);
    }
}
