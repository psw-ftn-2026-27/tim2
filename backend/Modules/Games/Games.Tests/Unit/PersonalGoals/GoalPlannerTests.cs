using FluentAssertions;
using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class GoalPlannerTests
{
    private static readonly Guid PlayerId = Guid.NewGuid();
    private static readonly DateTime SetAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime NewDeadline = new(2026, 12, 20, 22, 0, 0, DateTimeKind.Utc);

    private readonly GoalPlanner _planner = new();

    private static PersonalGoal CreateActiveGoal()
    {
        return new PersonalGoal(PlayerId, GoalType.SolveLocationChallenges, 10, NewDeadline, SetAt);
    }

    private static List<PersonalGoal> FourActiveGoals()
    {
        return [CreateActiveGoal(), CreateActiveGoal(), CreateActiveGoal(), CreateActiveGoal()];
    }

    [Fact]
    public void Player_with_five_active_goals_cannot_set_a_new_one()
    {
        List<PersonalGoal> playerGoals = [.. FourActiveGoals(), CreateActiveGoal()];

        var setting = () => _planner.Set(PlayerId, GoalType.CollectXp, 100, NewDeadline, playerGoals, [], Now);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_with_five_goals_of_which_one_is_completed_can_set_a_new_one()
    {
        var completedGoal = new PersonalGoal(PlayerId, GoalType.SolveQuizzes, 1, NewDeadline, SetAt);
        List<PersonalGoal> playerGoals = [.. FourActiveGoals(), completedGoal];
        List<XpGain> gains = [new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))];

        var goal = _planner.Set(PlayerId, GoalType.CollectXp, 100, NewDeadline, playerGoals, gains, Now);

        goal.PlayerId.Should().Be(PlayerId);
        goal.Type.Should().Be(GoalType.CollectXp);
    }

    [Fact]
    public void Player_with_five_goals_of_which_one_is_expired_can_set_a_new_one()
    {
        var expiredGoal = new PersonalGoal(PlayerId, GoalType.SolveQuizzes, 1, SetAt.AddDays(1), SetAt);
        List<PersonalGoal> playerGoals = [.. FourActiveGoals(), expiredGoal];

        var goal = _planner.Set(PlayerId, GoalType.CollectXp, 100, NewDeadline, playerGoals, [], Now);

        goal.PlayerId.Should().Be(PlayerId);
        goal.Type.Should().Be(GoalType.CollectXp);
    }
}
