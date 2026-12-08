using FluentAssertions;
using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntAttempts;

public class TreasureHuntSolverTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Location QuizCenter = new(45.2551, 19.8451);
    private static readonly Location FirstStart = new(45.2550, 19.8600);
    private static readonly Location FirstPoint = new(45.2559, 19.8600);
    private static readonly Location SecondStart = new(45.2650, 19.8600);
    private static readonly Location SecondPoint = new(45.2659, 19.8600);

    private readonly TreasureHuntSolver _solver = new();
    private readonly Guid _playerId = Guid.NewGuid();

    // The only question has its correct answer at index 0.
    private static TreasureHunt CreatePublishedTreasureHunt()
    {
        var treasureHunt = new TreasureHunt(
            "Blago Starog grada",
            "Pratite tragove kroz Stari grad.",
            150,
            new HuntQuiz(
                "Trg slobode",
                "Odgovorite na pitanje.",
                new QuizQuestions([new Question("Čiji spomenik stoji na trgu?", [new AnswerOption("Miletića", true), new AnswerOption("Zmaja", false)])]),
                new QuizLocation(QuizCenter, 50)),
            [
                new HuntLocationChallenge("Prvi izazov", new HiddenPointLayout(FirstStart, [new HiddenPoint("/uploads/prva.jpg", FirstPoint)])),
                new HuntLocationChallenge("Drugi izazov", new HiddenPointLayout(SecondStart, [new HiddenPoint("/uploads/druga.jpg", SecondPoint)]))
            ]);
        treasureHunt.Publish();
        return treasureHunt;
    }

    private TreasureHuntAttempt CreateCompletedAttempt(TreasureHunt treasureHunt)
    {
        var startedAt = Now.AddDays(-3);
        var attempt = new TreasureHuntAttempt(treasureHunt.Id, _playerId, startedAt);
        attempt.AnswerQuizQuestion(0, true, 1, startedAt.AddMinutes(1));
        attempt.ActivateLocationChallenge(treasureHunt.LocationChallenges, FirstStart, 20, startedAt.AddMinutes(10));
        attempt.DiscoverPoints(treasureHunt.LocationChallenges, FirstPoint, treasureHunt.Xp, startedAt.AddMinutes(20));
        attempt.ActivateLocationChallenge(treasureHunt.LocationChallenges, SecondStart, 20, startedAt.AddMinutes(30));
        attempt.DiscoverPoints(treasureHunt.LocationChallenges, SecondPoint, treasureHunt.Xp, startedAt.AddMinutes(40));
        return attempt;
    }

    [Fact]
    public void Player_with_an_attempt_in_progress_cannot_start_another()
    {
        var treasureHunt = CreatePublishedTreasureHunt();
        List<TreasureHuntAttempt> playerAttempts = [new TreasureHuntAttempt(treasureHunt.Id, _playerId, Now.AddHours(-1))];

        var start = () => _solver.Start(treasureHunt, playerAttempts, QuizCenter, _playerId, Now);

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_who_completed_the_treasure_hunt_cannot_start_it_again()
    {
        var treasureHunt = CreatePublishedTreasureHunt();
        List<TreasureHuntAttempt> playerAttempts = [CreateCompletedAttempt(treasureHunt)];

        var start = () => _solver.Start(treasureHunt, playerAttempts, QuizCenter, _playerId, Now);

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_start_marks_the_expired_attempt_as_abandoned_because_of_the_deadline_and_creates_one_with_a_new_start_time()
    {
        var treasureHunt = CreatePublishedTreasureHunt();
        var expiredAttempt = new TreasureHuntAttempt(treasureHunt.Id, _playerId, Now.AddDays(-2));

        var attempt = _solver.Start(treasureHunt, [expiredAttempt], QuizCenter, _playerId, Now);

        expiredAttempt.Status.Should().Be(TreasureHuntAttemptStatus.Abandoned);
        expiredAttempt.AbandonReason.Should().Be(TreasureHuntAbandonReason.Expired);
        attempt.Id.Should().NotBe(expiredAttempt.Id);
        attempt.Status.Should().Be(TreasureHuntAttemptStatus.InProgress);
        attempt.StartedAt.Should().Be(Now);
    }

    [Fact]
    public void Attempt_in_progress_in_a_retired_treasure_hunt_can_solve_a_challenge()
    {
        var treasureHunt = CreatePublishedTreasureHunt();
        var attempt = new TreasureHuntAttempt(treasureHunt.Id, _playerId, Now.AddHours(-1));
        treasureHunt.Retire();

        _solver.AnswerQuestion(treasureHunt, attempt, 0, 0, Now);

        attempt.CurrentChallengeIndex.Should().Be(1);
        attempt.SolvedChallenges.Should().ContainSingle(solved => solved.Index == 0);
    }

    // The quiz has one question with two answer options.
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 2)]
    public void Answer_to_a_question_or_an_option_the_quiz_does_not_have_is_rejected(int questionIndex, int optionIndex)
    {
        var treasureHunt = CreatePublishedTreasureHunt();
        var attempt = new TreasureHuntAttempt(treasureHunt.Id, _playerId, Now.AddHours(-1));

        var answer = () => _solver.AnswerQuestion(treasureHunt, attempt, questionIndex, optionIndex, Now);

        answer.Should().Throw<DomainException>();
        attempt.QuizProgress.AnsweredCount.Should().Be(0);
    }
}
