using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PeakConquestRegistrations;

public class PeakConquestRemoverTests
{
    private static readonly DateTime Now = new(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);

    private readonly PeakConquestRemover _remover = new();

    private static SocialChallengeContent CreateContent() =>
        new("Uspon", new TimeOnly(10, 0), TimeSpan.FromHours(2), 4, 150, 30, "Bravo!", new Location(45.1510, 19.7110));

    private static PeakConquest CreateArchivedConquest()
    {
        var conquest = new PeakConquest("Vrhovi Fruške gore", "Zajednički uspon u tri etape.", PeakConquestDifficulty.Easy, Now);
        conquest.AddChallenge(CreateContent(), Now);
        conquest.AddChallenge(CreateContent(), Now);
        conquest.AddChallenge(CreateContent(), Now);
        conquest.Publish(Now);
        conquest.Retire();
        conquest.Archive();
        return conquest;
    }

    [Fact]
    public void Archived_conquest_with_a_registration_cannot_be_deleted()
    {
        var conquest = CreateArchivedConquest();

        var deletion = () => _remover.EnsureCanBeDeleted(conquest, true);

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Archived_conquest_without_registrations_can_be_deleted()
    {
        var conquest = CreateArchivedConquest();

        var deletion = () => _remover.EnsureCanBeDeleted(conquest, false);

        deletion.Should().NotThrow();
    }
}
