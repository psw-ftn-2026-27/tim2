using FluentAssertions;
using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TreasureHuntAttempts;

public class TreasureHuntAttemptTests
{
    private const int TreasureHuntXp = 150;
    private static readonly DateTime StartedAt = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
    // One thousandth of a degree of latitude is about 111 m, so each hidden point is about 100 m north of its start.
    private static readonly Location FirstStart = new(45.2550, 19.8600);
    private static readonly Location FirstPoint = new(45.2559, 19.8600);
    private static readonly Location SecondStart = new(45.2650, 19.8600);
    private static readonly Location SecondPoint = new(45.2659, 19.8600);

    private static readonly List<HuntLocationChallenge> LocationChallenges =
    [
        new("Prvi izazov", new HiddenPointLayout(FirstStart, [new HiddenPoint("/uploads/prva.jpg", FirstPoint)])),
        new("Drugi izazov", new HiddenPointLayout(SecondStart, [new HiddenPoint("/uploads/druga.jpg", SecondPoint)]))
    ];

    private static TreasureHuntAttempt CreateAttempt()
    {
        return new TreasureHuntAttempt(Guid.NewGuid(), Guid.NewGuid(), StartedAt);
    }

    private static TreasureHuntAttempt CreateAttemptWithFailedQuiz()
    {
        var attempt = CreateAttempt();
        attempt.AnswerQuizQuestion(0, false, 2, StartedAt.AddMinutes(1));
        attempt.AnswerQuizQuestion(1, false, 2, StartedAt.AddMinutes(2));
        return attempt;
    }

    private static TreasureHuntAttempt CreateAttemptWithLastChallengeActivated()
    {
        var attempt = CreateAttempt();
        attempt.AnswerQuizQuestion(0, true, 1, StartedAt.AddMinutes(1));
        attempt.ActivateLocationChallenge(LocationChallenges, FirstStart, 20, StartedAt.AddMinutes(10));
        attempt.DiscoverPoints(LocationChallenges, FirstPoint, TreasureHuntXp, StartedAt.AddMinutes(20));
        attempt.ActivateLocationChallenge(LocationChallenges, SecondStart, 20, StartedAt.AddMinutes(30));
        return attempt;
    }

    [Theory]
    [InlineData(2, 4, true)]
    [InlineData(1, 4, false)]
    [InlineData(2, 3, true)]
    [InlineData(1, 3, false)]
    public void Treasure_hunt_quiz_is_solved_only_with_at_least_half_of_the_answers_correct(int correctCount, int questionCount, bool expectedSolved)
    {
        var attempt = CreateAttempt();
        for (var index = 0; index < questionCount - 1; index++)
        {
            attempt.AnswerQuizQuestion(index, index < correctCount, questionCount, StartedAt.AddMinutes(index + 1));
        }

        attempt.AnswerQuizQuestion(questionCount - 1, questionCount - 1 < correctCount, questionCount, StartedAt.AddMinutes(questionCount));

        attempt.QuizProgress.Result.Should().Be(new QuizResult(correctCount, questionCount));
        attempt.CurrentChallengeIndex.Should().Be(expectedSolved ? 1 : 0);
    }

    [Fact]
    public void Retried_quiz_starts_from_the_first_question_while_the_start_and_the_deadline_stay_the_same()
    {
        var attempt = CreateAttemptWithFailedQuiz();

        attempt.RetryQuiz(StartedAt.AddMinutes(5));

        attempt.QuizProgress.AnsweredCount.Should().Be(0);
        attempt.QuizProgress.Result.Should().BeNull();
        attempt.StartedAt.Should().Be(StartedAt);
        attempt.DeadlineAt.Should().Be(StartedAt.AddHours(24));
    }

    [Fact]
    public void Location_challenge_cannot_be_activated_before_the_quiz_is_solved()
    {
        var attempt = CreateAttemptWithFailedQuiz();

        var activation = () => attempt.ActivateLocationChallenge(LocationChallenges, FirstStart, 20, StartedAt.AddMinutes(5));

        activation.Should().Throw<DomainException>();
        attempt.LocationChallengeProgress.SearchRadiusInMeters.Should().BeNull();
    }

    [Fact]
    public void Solved_challenge_moves_the_deadline_to_twenty_four_hours_after_it_was_solved()
    {
        var attempt = CreateAttempt();
        var solvedAt = StartedAt.AddHours(5);

        attempt.AnswerQuizQuestion(0, true, 1, solvedAt);

        attempt.DeadlineAt.Should().Be(solvedAt.AddHours(24));
    }

    [Fact]
    public void Solving_the_last_challenge_completes_the_attempt_with_its_completion_time_and_the_treasure_hunt_xp()
    {
        var attempt = CreateAttemptWithLastChallengeActivated();
        var completedAt = StartedAt.AddMinutes(40);

        attempt.DiscoverPoints(LocationChallenges, SecondPoint, TreasureHuntXp, completedAt);

        attempt.Status.Should().Be(TreasureHuntAttemptStatus.Completed);
        attempt.CompletedAt.Should().Be(completedAt);
        attempt.AwardedXp.Should().Be(TreasureHuntXp);
    }

    [Fact]
    public void Attempt_whose_deadline_has_passed_does_not_accept_an_answer()
    {
        var attempt = CreateAttempt();

        var answer = () => attempt.AnswerQuizQuestion(0, true, 1, StartedAt.AddHours(24));

        answer.Should().Throw<DomainException>();
        attempt.QuizProgress.AnsweredCount.Should().Be(0);
    }

    [Fact]
    public void Quiz_question_cannot_be_answered_out_of_order()
    {
        var attempt = CreateAttempt();

        var answer = () => attempt.AnswerQuizQuestion(1, true, 2, StartedAt.AddMinutes(1));

        answer.Should().Throw<DomainException>();
        attempt.QuizProgress.AnsweredCount.Should().Be(0);
    }

    [Fact]
    public void Failed_quiz_does_not_accept_another_answer_before_it_is_retried()
    {
        var attempt = CreateAttemptWithFailedQuiz();

        var answer = () => attempt.AnswerQuizQuestion(0, true, 2, StartedAt.AddMinutes(3));

        answer.Should().Throw<DomainException>();
        attempt.QuizProgress.Result.Should().Be(new QuizResult(0, 2));
    }

    [Fact]
    public void Activated_location_challenge_cannot_be_activated_again()
    {
        var attempt = CreateAttemptWithLastChallengeActivated();
        var searchRadius = attempt.LocationChallengeProgress.SearchRadiusInMeters;

        var activation = () => attempt.ActivateLocationChallenge(LocationChallenges, SecondStart, 50, StartedAt.AddMinutes(35));

        activation.Should().Throw<DomainException>();
        attempt.LocationChallengeProgress.SearchRadiusInMeters.Should().Be(searchRadius);
    }

    [Fact]
    public void Location_challenge_cannot_be_activated_outside_the_activation_range_of_its_start()
    {
        var attempt = CreateAttempt();
        attempt.AnswerQuizQuestion(0, true, 1, StartedAt.AddMinutes(1));

        var activation = () => attempt.ActivateLocationChallenge(LocationChallenges, FirstPoint, 20, StartedAt.AddMinutes(10));

        activation.Should().Throw<DomainException>();
        attempt.LocationChallengeProgress.SearchRadiusInMeters.Should().BeNull();
    }

    [Fact]
    public void Position_cannot_be_checked_before_the_location_challenge_is_activated()
    {
        var attempt = CreateAttempt();
        attempt.AnswerQuizQuestion(0, true, 1, StartedAt.AddMinutes(1));

        var check = () => attempt.DiscoverPoints(LocationChallenges, FirstPoint, TreasureHuntXp, StartedAt.AddMinutes(10));

        check.Should().Throw<DomainException>();
        attempt.CurrentChallengeIndex.Should().Be(1);
    }

    [Fact]
    public void Check_without_hidden_points_in_range_leaves_the_challenge_and_the_deadline_unchanged()
    {
        var attempt = CreateAttemptWithLastChallengeActivated();
        var deadline = attempt.DeadlineAt;

        attempt.DiscoverPoints(LocationChallenges, SecondStart, TreasureHuntXp, StartedAt.AddMinutes(35));

        attempt.LocationChallengeProgress.DiscoveredPointNumbers.Should().BeEmpty();
        attempt.CurrentChallengeIndex.Should().Be(2);
        attempt.DeadlineAt.Should().Be(deadline);
    }
}
