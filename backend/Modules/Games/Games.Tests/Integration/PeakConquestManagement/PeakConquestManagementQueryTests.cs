using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Locations;
using Games.Application.PeakConquestManagement;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PeakConquestManagement;

public class PeakConquestManagementQueryTests : BaseIntegrationTest
{
    public PeakConquestManagementQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Conquest_list_counts_the_challenges_of_each_conquest_and_those_without_a_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var conquests = await client.GetFromJsonAsync<PageResult<PeakConquestSummaryDto>>("/api/games/peak-conquests?pageSize=100", JsonOptions);

        conquests!.TotalCount.Should().Be(PeakConquestSeed.All.Length);
        conquests.Items.Should().BeEquivalentTo(PeakConquestSeed.All.Select(seeded => new PeakConquestSummaryDto(
            seeded.Id,
            seeded.Name,
            seeded.Difficulty,
            seeded.Status,
            seeded.Challenges.Count,
            seeded.Challenges.Count(challenge => challenge.Content.Location is null))));
    }

    [Fact]
    public async Task Conquest_details_show_the_challenges_by_their_numbers_and_not_in_the_order_they_were_added()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = PeakConquestSeed.DraftReorderedWithOneMissingLocation;

        var conquest = await client.GetFromJsonAsync<PeakConquestDto>($"/api/games/peak-conquests/{seeded.Id}", JsonOptions);

        conquest.Should().BeEquivalentTo(
            new PeakConquestDto(
                seeded.Id,
                seeded.Name,
                seeded.Description,
                seeded.Difficulty,
                seeded.Status,
                seeded.LastChangedAt,
                seeded.Challenges
                    .Select(challenge => new PeakChallengeDto(
                        challenge.Id,
                        challenge.Number,
                        challenge.Content.Name,
                        challenge.Content.Window.Start,
                        challenge.Content.Window.Duration,
                        challenge.Content.Window.End(),
                        challenge.Content.RequiredParticipants,
                        challenge.Content.RangeInMeters,
                        challenge.Content.Xp,
                        challenge.Content.CompletionMessage,
                        challenge.Content.Location is null
                            ? null
                            : new LocationDto(challenge.Content.Location.Latitude, challenge.Content.Location.Longitude)))
                    .ToList()),
            options => options.ComparingRecordsByMembers().WithStrictOrdering());
    }
}
