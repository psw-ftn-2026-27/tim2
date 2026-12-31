using FluentAssertions;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorGameSettingsTests
{
    private static TraitorGameSettings Create(int offerSeconds, int taskPhaseSeconds, int lockDelaySeconds, int lockSeconds, int lockCount, int votingSeconds, int absenceSeconds, int radiusInMeters)
    {
        return new TraitorGameSettings(
            offerDuration: TimeSpan.FromSeconds(offerSeconds),
            taskPhaseDuration: TimeSpan.FromSeconds(taskPhaseSeconds),
            lockDelay: TimeSpan.FromSeconds(lockDelaySeconds),
            lockDuration: TimeSpan.FromSeconds(lockSeconds),
            lockCount: lockCount,
            votingDuration: TimeSpan.FromSeconds(votingSeconds),
            traitorAbsenceLimit: TimeSpan.FromSeconds(absenceSeconds),
            neighborhoodRadiusInMeters: radiusInMeters);
    }

    [Fact]
    public void Settings_at_their_lowest_allowed_values_are_accepted()
    {
        var creating = () => Create(1, 1, 0, 1, 0, 1, 1, 1);

        creating.Should().NotThrow();
    }

    // Each row is the lowest allowed settings with exactly one value just below its bound, in the order:
    // offer, task phase, lock delay, lock, lock count, voting, traitor's absence, radius.
    [Theory]
    [InlineData(0, 1, 0, 1, 0, 1, 1, 1)]
    [InlineData(1, 0, 0, 1, 0, 1, 1, 1)]
    [InlineData(1, 1, -1, 1, 0, 1, 1, 1)]
    [InlineData(1, 1, 0, 0, 0, 1, 1, 1)]
    [InlineData(1, 1, 0, 1, -1, 1, 1, 1)]
    [InlineData(1, 1, 0, 1, 0, 0, 1, 1)]
    [InlineData(1, 1, 0, 1, 0, 1, 0, 1)]
    [InlineData(1, 1, 0, 1, 0, 1, 1, 0)]
    public void Settings_with_one_value_below_its_bound_are_rejected(int offerSeconds, int taskPhaseSeconds, int lockDelaySeconds, int lockSeconds, int lockCount, int votingSeconds, int absenceSeconds, int radiusInMeters)
    {
        var creating = () => Create(offerSeconds, taskPhaseSeconds, lockDelaySeconds, lockSeconds, lockCount, votingSeconds, absenceSeconds, radiusInMeters);

        creating.Should().Throw<DomainException>();
    }
}
