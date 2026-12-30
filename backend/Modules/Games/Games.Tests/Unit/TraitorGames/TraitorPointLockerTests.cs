using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.Quizzes;
using Games.Domain.TraitorGames;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorPointLockerTests
{
    private const double QuizLatitude = 45;
    private const double QuizLongitude = 19;
    private static readonly Location WithinRange = new(QuizLatitude, QuizLongitude);
    // About 111 m north of the quiz, whose range is 30 m.
    private static readonly Location OutsideRange = new(QuizLatitude + 0.001, QuizLongitude);
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DuringTasks = Now.AddMinutes(1);

    private readonly TraitorPointLocker _locker = new();

    private static List<Quiz> CreatePublishedQuizzes()
    {
        return Enumerable.Range(0, 4)
            .Select(index =>
            {
                var quiz = new Quiz(
                    $"Kviz {index}",
                    "Odgovorite na pitanje.",
                    20,
                    [new Question("Koje godine?", [new AnswerOption("1909", true), new AnswerOption("1850", false)])],
                    new QuizLocation(new Location(QuizLatitude, QuizLongitude), 30));
                quiz.Publish();
                return quiz;
            })
            .ToList();
    }

    // The second player is the traitor.
    private static TraitorGame CreateGameInTaskPhase(List<Guid> players, List<Quiz> quizzes)
    {
        var game = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), players, TraitorGameSettings.Default, Now.AddSeconds(-30));
        players.ForEach(player => game.Accept(player, Now.AddSeconds(-20)));
        game.Start(players, players[1], quizzes.Select(quiz => new TraitorTaskPoint(quiz.Id, [0])).ToList(), Now);
        return game;
    }

    [Fact]
    public void Only_players_within_range_are_recorded_and_a_player_without_a_saved_position_is_left_out()
    {
        var players = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
        var quizzes = CreatePublishedQuizzes();
        var game = CreateGameInTaskPhase(players, quizzes);
        var positions = new Dictionary<Guid, Location?>
        {
            [players[0]] = WithinRange,
            [players[1]] = WithinRange,
            [players[2]] = OutsideRange,
            [players[3]] = null
        };

        _locker.Lock(game, quizzes[0], positions, players[1], DuringTasks);

        game.PointLocks.Should().ContainSingle().Which.PlayersInRangeIds.Should().BeEquivalentTo([players[0], players[1]]);
    }

    // The traitor locked the point and walked away before the lock started, and another player came.
    [Fact]
    public void Players_recorded_at_the_start_of_a_lock_are_those_within_range_then()
    {
        var players = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
        var quizzes = CreatePublishedQuizzes();
        var game = CreateGameInTaskPhase(players, quizzes);
        _locker.Lock(game, quizzes[0], new Dictionary<Guid, Location?> { [players[1]] = WithinRange }, players[1], DuringTasks);
        var positionsAtStart = new Dictionary<Guid, Location?>
        {
            [players[0]] = WithinRange,
            [players[1]] = OutsideRange,
            [players[2]] = null,
            [players[3]] = null
        };

        _locker.RecordStart(game, quizzes[0], positionsAtStart, DuringTasks + TraitorGameSettings.Default.LockDelay);

        game.PointLocks.Should().ContainSingle().Which.PlayersInRangeAtStartIds.Should().Equal(players[0]);
    }
}
