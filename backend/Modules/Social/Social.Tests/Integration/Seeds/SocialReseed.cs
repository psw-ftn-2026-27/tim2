using Shared.Tests;
using Social.Infrastructure.Persistence;

namespace Social.Tests.Integration.Seeds;

/// <summary>
/// Lets another module's integration tests put the Social seeds into the social schema, so that
/// ISocialApi finds them. The seeds and the context stay internal; the clubs those tests refer to
/// are public here by their ID, so a test never prepares a club through an endpoint of this module.
/// </summary>
public static class SocialReseed
{
    // Owned by SecondExplorer, with Explorer and ThirdExplorer as its other members.
    public static Guid PhotographersClubId => ClubSeed.PhotographersWithTwoMembers.Id;

    // Owned by ThirdExplorer, with SecondExplorer as its other member.
    public static Guid SailorsClubId => ClubSeed.ThirdExplorersSailingClub.Id;

    // Owned by Explorer, nobody has joined it.
    public static Guid ClubWithoutMembersId => ClubSeed.HikingClub.Id;

    public static void Apply(ExplorerApiFactory factory)
    {
        factory.Reseed<SocialDbContext>(SocialSeed.All);
    }
}
