using FluentAssertions;
using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class PersonalGoalTests
{
    private static readonly DateTime SetAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Deadline = new(2026, 12, 10, 22, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime BeforeDeadline = Deadline.AddDays(-1);
    private static readonly DateTime AfterDeadline = Deadline.AddDays(1);

    private static PersonalGoal CreateGoal(GoalType type, int targetValue)
    {
        return new PersonalGoal(Guid.NewGuid(), type, targetValue, Deadline, SetAt);
    }

    // One gain of each source inside the period, plus gains that must not count: one before the goal was set,
    // one after the deadline, and one that brought 0 XP.
    private static List<XpGain> MixedGains()
    {
        return
        [
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1)),
            new XpGain(XpSource.LocationChallenge, 110, SetAt.AddHours(2)),
            new XpGain(XpSource.SocialChallenge, 80, SetAt.AddHours(3)),
            new XpGain(XpSource.TreasureHunt, 200, SetAt.AddHours(4)),
            new XpGain(XpSource.Quiz, 30, SetAt.AddHours(5)),
            new XpGain(XpSource.Quiz, 0, SetAt.AddHours(6)),
            new XpGain(XpSource.Quiz, 50, SetAt.AddHours(-1)),
            new XpGain(XpSource.Quiz, 60, Deadline.AddHours(1))
        ];
    }

    [Theory]
    [InlineData(GoalType.CollectXp, 460)]
    [InlineData(GoalType.SolveQuizzes, 2)]
    [InlineData(GoalType.SolveLocationChallenges, 1)]
    [InlineData(GoalType.SolveSocialChallenges, 1)]
    [InlineData(GoalType.CompleteTreasureHunts, 1)]
    public void Progress_counts_only_gains_with_xp_between_setting_the_goal_and_its_deadline(GoalType type, int expectedValue)
    {
        var goal = CreateGoal(type, 1000);

        var progress = goal.ProgressFrom(MixedGains());

        progress.Value.Should().Be(expectedValue);
    }

    [Fact]
    public void Goal_is_reached_at_the_gain_that_reached_the_target_value_and_not_at_the_last_gain()
    {
        var goal = CreateGoal(GoalType.CollectXp, 100);
        var reachingGainAt = SetAt.AddHours(2);
        List<XpGain> gains =
        [
            new XpGain(XpSource.Quiz, 60, SetAt.AddHours(3)),
            new XpGain(XpSource.Quiz, 70, reachingGainAt),
            new XpGain(XpSource.LocationChallenge, 50, SetAt.AddHours(1))
        ];

        var progress = goal.ProgressFrom(gains);

        progress.ReachedAt.Should().Be(reachingGainAt);
    }

    [Fact]
    public void Goal_is_active_before_its_deadline()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 2);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var state = goal.StateAt(progress, BeforeDeadline);

        state.Should().Be(GoalState.Active);
    }

    [Fact]
    public void Completed_goal_stays_completed_after_its_deadline()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 1);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var state = goal.StateAt(progress, AfterDeadline);

        state.Should().Be(GoalState.Completed);
    }

    [Fact]
    public void Unfinished_goal_is_expired_after_its_deadline_even_with_gains_after_the_deadline()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 1);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, Deadline.AddHours(1))]);

        var state = goal.StateAt(progress, AfterDeadline);

        state.Should().Be(GoalState.Expired);
    }

    [Fact]
    public void Goal_completed_by_a_change_lasted_from_setting_it_to_the_change_and_not_to_the_earlier_gain()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 5);
        var gains = new List<XpGain>
        {
            new(XpSource.Quiz, 40, SetAt.AddHours(1)),
            new(XpSource.Quiz, 40, SetAt.AddHours(2))
        };
        goal.Update(2, Deadline, goal.ProgressFrom(gains), BeforeDeadline);

        var duration = goal.CompletionDuration(goal.ProgressFrom(gains));

        duration.Should().Be(BeforeDeadline - SetAt);
    }

    [Fact]
    public void Goal_completed_by_a_gain_lasted_from_setting_it_to_the_gain_that_reached_the_target_value()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 1);
        var progress = goal.ProgressFrom(
        [
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(3)),
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(5))
        ]);

        var duration = goal.CompletionDuration(progress);

        duration.Should().Be(TimeSpan.FromHours(3));
    }

    [Fact]
    public void Unfinished_goal_has_no_completion_duration()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 2);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var duration = goal.CompletionDuration(progress);

        duration.Should().BeNull();
    }

    [Fact]
    public void Completed_goal_ended_when_it_was_completed()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 1);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var endedAt = goal.EndedAt(progress, AfterDeadline);

        endedAt.Should().Be(SetAt.AddHours(1));
    }

    [Fact]
    public void Expired_goal_ended_at_its_deadline()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 2);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var endedAt = goal.EndedAt(progress, AfterDeadline);

        endedAt.Should().Be(Deadline);
    }

    [Fact]
    public void Active_goal_has_not_ended()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 2);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var endedAt = goal.EndedAt(progress, BeforeDeadline);

        endedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Goal_cannot_be_set_with_a_target_value_less_than_one(int targetValue)
    {
        var setting = () => new PersonalGoal(Guid.NewGuid(), GoalType.CollectXp, targetValue, Deadline, SetAt);

        setting.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Goal_cannot_be_set_with_a_deadline_that_is_not_in_the_future(int minutesFromNow)
    {
        var setting = () => new PersonalGoal(Guid.NewGuid(), GoalType.CollectXp, 100, SetAt.AddMinutes(minutesFromNow), SetAt);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Completed_goal_cannot_be_changed()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 1);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var change = () => goal.Update(5, Deadline.AddDays(5), progress, BeforeDeadline);

        change.Should().Throw<DomainException>();
        goal.TargetValue.Should().Be(1);
        goal.Deadline.Should().Be(Deadline);
    }

    [Fact]
    public void Expired_goal_cannot_be_changed()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 3);
        var progress = goal.ProgressFrom([]);

        var change = () => goal.Update(5, AfterDeadline.AddDays(5), progress, AfterDeadline);

        change.Should().Throw<DomainException>();
        goal.TargetValue.Should().Be(3);
        goal.Deadline.Should().Be(Deadline);
    }

    [Fact]
    public void Target_value_cannot_be_changed_to_less_than_the_progress()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 5);
        var progress = goal.ProgressFrom(
        [
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1)),
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(2)),
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(3))
        ]);

        var change = () => goal.Update(2, Deadline, progress, BeforeDeadline);

        change.Should().Throw<DomainException>();
        goal.TargetValue.Should().Be(5);
    }

    [Fact]
    public void Target_value_changed_to_the_progress_completes_the_goal_at_the_time_of_the_change()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 5);
        var progress = goal.ProgressFrom(
        [
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1)),
            new XpGain(XpSource.Quiz, 40, SetAt.AddHours(2))
        ]);

        goal.Update(2, Deadline, progress, BeforeDeadline);

        goal.CompletedAt.Should().Be(BeforeDeadline);
        goal.StateAt(progress, BeforeDeadline).Should().Be(GoalState.Completed);
    }

    [Fact]
    public void Active_goal_can_be_deleted()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 2);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var deletion = () => goal.EnsureCanBeDeleted(progress, BeforeDeadline);

        deletion.Should().NotThrow();
    }

    [Fact]
    public void Completed_goal_cannot_be_deleted()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 1);
        var progress = goal.ProgressFrom([new XpGain(XpSource.Quiz, 40, SetAt.AddHours(1))]);

        var deletion = () => goal.EnsureCanBeDeleted(progress, BeforeDeadline);

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Expired_goal_cannot_be_deleted()
    {
        var goal = CreateGoal(GoalType.SolveQuizzes, 1);
        var progress = goal.ProgressFrom([]);

        var deletion = () => goal.EnsureCanBeDeleted(progress, AfterDeadline);

        deletion.Should().Throw<DomainException>();
    }
}
