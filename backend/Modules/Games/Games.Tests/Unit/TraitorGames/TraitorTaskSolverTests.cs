using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.Quizzes;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorTaskSolverTests
{
    private const double QuizLatitude = 45;
    private const double QuizLongitude = 19;
    private const int QuizRangeInMeters = 30;
    private static readonly Location WithinRange = new(QuizLatitude, QuizLongitude);
    // About 111 m north of the quiz.
    private static readonly Location OutsideRange = new(QuizLatitude + 0.001, QuizLongitude);
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DuringTasks = Now.AddMinutes(1);

    private readonly TraitorTaskSolver _solver = new();

    // The first quiz has one question whose first option is correct.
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
                    new QuizLocation(new Location(QuizLatitude, QuizLongitude), QuizRangeInMeters));
                quiz.Publish();
                return quiz;
            })
            .ToList();
    }

    // The first player of the order gets the first two quizzes.
    private static TraitorGame CreateGameInTaskPhase(List<Guid> players, List<Quiz> quizzes)
    {
        var settings = new TraitorGameSettings(
            offerDuration: TimeSpan.FromMinutes(2),
            taskPhaseDuration: TimeSpan.FromMinutes(10),
            lockDelay: TimeSpan.FromSeconds(30),
            lockDuration: TimeSpan.FromMinutes(1),
            lockCount: 1,
            votingDuration: TimeSpan.FromMinutes(3),
            traitorAbsenceLimit: TimeSpan.FromMinutes(2),
            neighborhoodRadiusInMeters: 300);
        var game = new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), players, settings, Now.AddSeconds(-30));
        players.ForEach(player => game.Accept(player, Now.AddSeconds(-20)));
        game.Start(players, players[1], quizzes.Select(quiz => new TraitorTaskPoint(quiz.Id, [0])).ToList(), Now);
        return game;
    }

    private static List<Guid> CreatePlayers()
    {
        return Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
    }

    private static TraitorTaskAnswer? AnswerOf(TraitorGame game, Guid playerId, Guid quizId)
    {
        return game.Players.Single(player => player.PlayerId == playerId).Tasks.Single(task => task.QuizId == quizId).Answer;
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Chosen_option_decides_whether_the_answer_is_correct(int optionIndex, bool expected)
    {
        var players = CreatePlayers();
        var quizzes = CreatePublishedQuizzes();
        var game = CreateGameInTaskPhase(players, quizzes);

        _solver.Answer(game, quizzes[0], WithinRange, players[0], optionIndex, DuringTasks);

        AnswerOf(game, players[0], quizzes[0].Id).Should().Be(new TraitorTaskAnswer(optionIndex, expected));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Opening_and_answering_outside_the_range_are_rejected_and_the_task_stays_without_an_answer(bool opening)
    {
        var players = CreatePlayers();
        var quizzes = CreatePublishedQuizzes();
        var game = CreateGameInTaskPhase(players, quizzes);

        Action solving = opening
            ? () => _solver.Open(game, quizzes[0], OutsideRange, players[0], DuringTasks)
            : () => _solver.Answer(game, quizzes[0], OutsideRange, players[0], 0, DuringTasks);

        solving.Should().Throw<DomainException>();
        AnswerOf(game, players[0], quizzes[0].Id).Should().BeNull();
    }

    [Fact]
    public void Option_that_does_not_exist_is_rejected_and_the_task_stays_without_an_answer()
    {
        var players = CreatePlayers();
        var quizzes = CreatePublishedQuizzes();
        var game = CreateGameInTaskPhase(players, quizzes);

        var answering = () => _solver.Answer(game, quizzes[0], WithinRange, players[0], 2, DuringTasks);

        answering.Should().Throw<DomainException>();
        AnswerOf(game, players[0], quizzes[0].Id).Should().BeNull();
    }

    [Fact]
    public void Opening_gives_the_question_of_the_task()
    {
        var players = CreatePlayers();
        var quizzes = CreatePublishedQuizzes();
        var game = CreateGameInTaskPhase(players, quizzes);

        var question = _solver.Open(game, quizzes[0], WithinRange, players[0], DuringTasks);

        question.Should().Be(quizzes[0].Questions[0]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Task_whose_quiz_was_retired_after_the_start_can_still_be_opened_and_answered(bool opening)
    {
        var players = CreatePlayers();
        var quizzes = CreatePublishedQuizzes();
        var game = CreateGameInTaskPhase(players, quizzes);
        quizzes[0].Retire();

        Action solving = opening
            ? () => _solver.Open(game, quizzes[0], WithinRange, players[0], DuringTasks)
            : () => _solver.Answer(game, quizzes[0], WithinRange, players[0], 0, DuringTasks);

        solving.Should().NotThrow();
    }
}
