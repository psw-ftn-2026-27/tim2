using Games.Domain.Quizzes;
using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGameOffering;

// The random part of a game's start stays out of the domain, so the domain's tests can pass a known draw.
// Every player of the offer is shuffled twice, once for the order of the tasks and once for the traitor,
// and every quiz becomes a point with its questions shuffled.
public static class TraitorGameDrawer
{
    public static TraitorGameDraw Draw(TraitorGame game, IReadOnlyList<Quiz> quizzes)
    {
        return new TraitorGameDraw(ShufflePlayers(game), ShufflePlayers(game), ShufflePoints(quizzes));
    }

    private static Guid[] ShufflePlayers(TraitorGame game)
    {
        var playerIds = game.Players.Select(player => player.PlayerId).ToArray();
        Random.Shared.Shuffle(playerIds);
        return playerIds;
    }

    private static List<TraitorTaskPoint> ShufflePoints(IReadOnlyList<Quiz> quizzes)
    {
        var shuffledQuizzes = quizzes.ToArray();
        Random.Shared.Shuffle(shuffledQuizzes);
        return shuffledQuizzes
            .Select(quiz =>
            {
                var questionIndexes = Enumerable.Range(0, quiz.Questions.Count).ToArray();
                Random.Shared.Shuffle(questionIndexes);
                return new TraitorTaskPoint(quiz.Id, questionIndexes);
            })
            .ToList();
    }
}
