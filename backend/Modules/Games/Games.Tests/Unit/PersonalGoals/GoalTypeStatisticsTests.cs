using FluentAssertions;
using Games.Domain.PersonalGoals;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class GoalTypeStatisticsTests
{
    [Fact]
    public void Completion_rate_is_completed_goals_divided_by_completed_and_expired_goals_and_the_average_covers_only_completed_goals()
    {
        var statistics = new GoalTypeStatistics(GoalType.SolveQuizzes, 3, [TimeSpan.FromHours(2), TimeSpan.FromHours(4)]);

        var rate = statistics.CompletionRate;
        var average = statistics.AverageCompletionDuration;

        rate.Should().BeApproximately(0.4, 0.0001);
        average.Should().Be(TimeSpan.FromHours(3));
    }

    [Fact]
    public void Type_without_ended_goals_has_neither_a_completion_rate_nor_an_average_duration()
    {
        var statistics = new GoalTypeStatistics(GoalType.CollectXp, 0, []);

        var rate = statistics.CompletionRate;
        var average = statistics.AverageCompletionDuration;

        rate.Should().BeNull();
        average.Should().BeNull();
    }

    [Fact]
    public void Type_with_only_expired_goals_has_a_completion_rate_of_zero_and_no_average_duration()
    {
        var statistics = new GoalTypeStatistics(GoalType.SolveSocialChallenges, 2, []);

        var rate = statistics.CompletionRate;
        var average = statistics.AverageCompletionDuration;

        rate.Should().Be(0);
        average.Should().BeNull();
    }
}
