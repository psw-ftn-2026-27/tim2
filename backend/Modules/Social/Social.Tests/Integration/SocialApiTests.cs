using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Social.Contracts;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration;

public class SocialApiTests : BaseIntegrationTest
{
    public SocialApiTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Another_module_gets_a_club_with_its_owner_among_the_members()
    {
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();
        var seeded = ClubSeed.PhotographersWithTwoMembers;

        var club = await socialApi.GetClubAsync(seeded.Id);

        club!.ClubId.Should().Be(seeded.Id);
        club.Name.Should().Be(seeded.Name);
        club.OwnerId.Should().Be(seeded.OwnerId);
        club.MemberIds.Should().BeEquivalentTo([seeded.OwnerId, .. seeded.Members.Select(member => member.UserId)]);
    }

    [Fact]
    public async Task Another_module_gets_nothing_for_a_club_that_does_not_exist()
    {
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var club = await socialApi.GetClubAsync(Guid.NewGuid());

        club.Should().BeNull();
    }

    // The explorer is also a member of a club that someone else owns.
    [Fact]
    public async Task Another_module_gets_only_the_clubs_the_given_user_owns()
    {
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();
        var expected = ClubSeed.All.Where(club => club.OwnerId == WellKnownUsers.Explorer).Select(club => club.Id).ToList();

        var clubs = await socialApi.GetClubsByOwnerAsync(WellKnownUsers.Explorer);

        clubs.Select(club => club.ClubId).Should().BeEquivalentTo(expected);
        clubs.Should().OnlyContain(club => club.MemberIds.Contains(WellKnownUsers.Explorer));
    }

    [Fact]
    public async Task Another_module_gets_the_clubs_the_given_user_owns_or_is_a_member_of()
    {
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();
        var expected = ClubSeed.All
            .Where(club => club.OwnerId == WellKnownUsers.Explorer
                || club.Members.Any(member => member.UserId == WellKnownUsers.Explorer))
            .Select(club => club.Id)
            .ToList();

        var clubs = await socialApi.GetClubsByParticipantAsync(WellKnownUsers.Explorer);

        clubs.Select(club => club.ClubId).Should().BeEquivalentTo(expected);
        clubs.Should().OnlyContain(club => club.MemberIds.Contains(WellKnownUsers.Explorer));
    }
}
