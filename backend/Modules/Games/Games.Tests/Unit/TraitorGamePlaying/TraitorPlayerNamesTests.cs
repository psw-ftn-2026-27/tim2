using FluentAssertions;
using Games.Application.TraitorGamePlaying;
using Xunit;

namespace Games.Tests.Unit.TraitorGamePlaying;

public class TraitorPlayerNamesTests
{
    [Fact]
    public void Name_is_the_part_of_the_email_before_the_at_sign()
    {
        var playerId = Guid.NewGuid();

        var names = TraitorPlayerNames.FromEmails(new Dictionary<Guid, string?> { [playerId] = "marko@gmail.com" });

        names[playerId].Should().Be("marko");
    }

    [Fact]
    public void Players_who_share_the_part_before_the_at_sign_are_numbered_by_their_id()
    {
        var firstId = Guid.Parse("00000000-0000-0000-0000-00000000000a");
        var secondId = Guid.Parse("00000000-0000-0000-0000-00000000000b");
        var otherId = Guid.NewGuid();

        var names = TraitorPlayerNames.FromEmails(new Dictionary<Guid, string?>
        {
            [secondId] = "ana@yahoo.com",
            [otherId] = "marko@gmail.com",
            [firstId] = "ana@gmail.com"
        });

        names[firstId].Should().Be("ana (1)");
        names[secondId].Should().Be("ana (2)");
        names[otherId].Should().Be("marko");
    }
}
