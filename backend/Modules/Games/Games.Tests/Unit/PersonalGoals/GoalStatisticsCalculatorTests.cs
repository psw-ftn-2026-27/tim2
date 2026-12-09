using FluentAssertions;
using Games.Domain.PersonalGoals;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class GoalStatisticsCalculatorTests
{
    private static readonly Guid PlayerId = Guid.NewGuid();
    private static readonly DateTime SetAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime PastDeadline = new(2026, 12, 5, 22, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FutureDeadline = new(2026, 12, 20, 22, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private readonly GoalStatisticsCalculator _calculator = new();

    // A completed and an expired quizzes goal, an expired social challenges goal, an active quizzes goal and an active
    // goal of collecting XP; no goal of location challenges or treasure hunts.
    private static List<PersonalGoal> PlayerGoals()
    {
        return
        [
            new PersonalGoal(PlayerId, GoalType.SolveQuizzes, 1, PastDeadline, SetAt),
            new PersonalGoal(PlayerId, GoalType.SolveQuizzes, 5, PastDeadline, SetAt),
            new PersonalGoal(PlayerId, GoalType.SolveSocialChallenges, 1, PastDeadline, SetAt),
            new PersonalGoal(PlayerId, GoalType.SolveQuizzes, 10, FutureDeadline, SetAt),
            new PersonalGoal(PlayerId, GoalType.CollectXp, 1000, FutureDeadline, SetAt)
        ];
    }

    [Fact]
    public void Statistics_leave_out_active_goals_count_ended_goals_by_their_type_and_cover_every_type()
    {
        List<XpGain> gains = [new XpGain(XpSource.Quiz, 40, SetAt.AddHours(2))];

        var statistics = _calculator.Calculate(PlayerGoals(), gains, Now);

        statistics.Should().BeEquivalentTo(new[]
        {
            new { Type = GoalType.CollectXp, CompletedCount = 0, ExpiredCount = 0 },
            new { Type = GoalType.SolveQuizzes, CompletedCount = 1, ExpiredCount = 1 },
            new { Type = GoalType.SolveLocationChallenges, CompletedCount = 0, ExpiredCount = 0 },
            new { Type = GoalType.SolveSocialChallenges, CompletedCount = 0, ExpiredCount = 1 },
            new { Type = GoalType.CompleteTreasureHunts, CompletedCount = 0, ExpiredCount = 0 }
        });
    }
}
