using FluentAssertions;
using Games.Domain.PeakConquestRegistrations;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PeakConquestRegistrations;

public class ClubRosterTests
{
    [Fact]
    public void Club_is_not_found_for_a_member_who_does_not_own_it()
    {
        var owner = Guid.NewGuid();
        var member = Guid.NewGuid();
        var roster = new ClubRoster(Guid.NewGuid(), owner, [owner, member]);

        var check = () => roster.EnsureOwnedBy(member);

        check.Should().Throw<NotFoundException>();
    }
}
