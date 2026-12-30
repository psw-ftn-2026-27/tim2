using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Application.PeakConquestBrowsing;
using Games.Application.PeakConquestRegistrations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration.PeakConquestBrowsing;

public class PeakConquestBrowsingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/published-peak-conquests";

    public PeakConquestBrowsingQueryTests(GamesApiFactory factory) : base(factory) { }

    private static string BadgesUrl(Guid clubId) => $"{Url}/clubs/{clubId}/badges";

    private static List<PeakConquest> PublishedConquests()
    {
        return PeakConquestSeed.All.Where(seeded => seeded.Status == PeakConquestStatus.Published).ToList();
    }

    private static int SolvedByClubCount(PeakConquest conquest)
    {
        return PeakConquestRegistrationSeed.All.Count(registration =>
            registration.ConquestId == conquest.Id && registration.Status == PeakConquestRegistrationStatus.Completed);
    }

    [Fact]
    public async Task Explorer_who_asks_for_no_club_sees_only_the_published_conquests_with_how_many_clubs_solved_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = PublishedConquests();

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>($"{Url}?pageSize=100", JsonOptions);

        conquests!.TotalCount.Should().Be(expected.Count);
        conquests.Items.Should().BeEquivalentTo(expected.Select(seeded =>
            new PublishedPeakConquestSummaryDto(
                seeded.Id, seeded.Name, seeded.Difficulty, seeded.Challenges.Count, SolvedByClubCount(seeded), null, null)));
    }

    // The photographers have one easy badge, and a medium conquest needs three.
    [Fact]
    public async Task Owner_sees_which_conquests_the_club_is_registered_for_which_need_more_badges_and_which_are_available()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        Guid[] registeredIds =
        [
            PeakConquestSeed.PublishedWithRegisteredPhotographers.Id,
            PeakConquestSeed.PublishedOpenNow.Id,
            PeakConquestSeed.PublishedOpenNowForTwoClubs.Id
        ];
        Guid[] mediumIds = [PeakConquestSeed.PublishedMedium.Id, PeakConquestSeed.PublishedMediumForTeamOfTwo.Id];
        Guid[] availableIds =
        [
            PeakConquestSeed.Published.Id,
            PeakConquestSeed.PublishedForTeamOfThree.Id,
            PeakConquestSeed.PublishedWithWithdrawnPhotographers.Id,
            PeakConquestSeed.PublishedCompletedBySailors.Id
        ];

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>(
            $"{Url}?pageSize=100&clubId={SocialReseed.PhotographersClubId}", JsonOptions);

        conquests!.Items.Where(conquest => registeredIds.Contains(conquest.Id)).Should().HaveSameCount(registeredIds)
            .And.OnlyContain(conquest => conquest.ClubState == ClubConquestState.Registered && conquest.MissingBadges == null);
        conquests.Items.Where(conquest => mediumIds.Contains(conquest.Id)).Should().HaveSameCount(mediumIds)
            .And.OnlyContain(conquest => conquest.ClubState == ClubConquestState.MissingBadges
                && conquest.MissingBadges == new MissingBadgesDto(2, PeakConquestDifficulty.Easy));
        conquests.Items.Where(conquest => availableIds.Contains(conquest.Id)).Should().HaveSameCount(availableIds)
            .And.OnlyContain(conquest => conquest.ClubState == ClubConquestState.Available && conquest.MissingBadges == null);
    }

    [Fact]
    public async Task Owner_sees_that_the_club_has_completed_a_published_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>(
            $"{Url}?pageSize=100&clubId={SocialReseed.SailorsClubId}", JsonOptions);

        conquests!.Items.Should().ContainSingle(conquest => conquest.Id == PeakConquestSeed.PublishedCompletedBySailors.Id)
            .Which.ClubState.Should().Be(ClubConquestState.Completed);
    }

    [Fact]
    public async Task Available_conquests_have_the_one_the_club_withdrew_from_but_none_it_is_registered_for_or_lacks_badges_for()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>(
            $"{Url}?pageSize=100&clubId={SocialReseed.PhotographersClubId}&onlyAvailable=true", JsonOptions);

        var ids = conquests!.Items.Select(conquest => conquest.Id).ToList();
        ids.Should().Contain(PeakConquestSeed.PublishedWithWithdrawnPhotographers.Id);
        ids.Should().NotContain(
        [
            PeakConquestSeed.PublishedWithRegisteredPhotographers.Id,
            PeakConquestSeed.PublishedOpenNow.Id,
            PeakConquestSeed.PublishedOpenNowForTwoClubs.Id,
            PeakConquestSeed.PublishedMedium.Id,
            PeakConquestSeed.PublishedMediumForTeamOfTwo.Id
        ]);
    }

    // The sailors have exactly the three easy badges a medium conquest needs.
    [Fact]
    public async Task Available_conquests_of_a_club_with_three_easy_badges_have_the_medium_ones_but_not_the_completed_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>(
            $"{Url}?pageSize=100&clubId={SocialReseed.SailorsClubId}&onlyAvailable=true", JsonOptions);

        var ids = conquests!.Items.Select(conquest => conquest.Id).ToList();
        ids.Should().Contain([PeakConquestSeed.PublishedMedium.Id, PeakConquestSeed.PublishedMediumForTeamOfTwo.Id]);
        ids.Should().NotContain(PeakConquestSeed.PublishedCompletedBySailors.Id);
    }

    [Fact]
    public async Task Second_page_of_the_available_conquests_continues_them_and_counts_all_of_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var expected = new[]
            {
                PeakConquestSeed.Published,
                PeakConquestSeed.PublishedForTeamOfThree,
                PeakConquestSeed.PublishedWithWithdrawnPhotographers,
                PeakConquestSeed.PublishedCompletedBySailors
            }
            .OrderBy(seeded => seeded.Name, StringComparer.Ordinal)
            .ToList();

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>(
            $"{Url}?page=2&pageSize=1&clubId={SocialReseed.PhotographersClubId}&onlyAvailable=true", JsonOptions);

        conquests!.Items.Select(conquest => conquest.Id).Should().Equal(expected[1].Id);
        conquests.TotalCount.Should().Be(expected.Count);
    }

    // Only one published conquest was solved, so the others have the same count and are ordered by name.
    [Theory]
    [InlineData(PeakConquestOrder.MostSolved)]
    [InlineData(PeakConquestOrder.LeastSolved)]
    public async Task Conquests_are_ordered_by_how_many_clubs_solved_them_and_then_by_name(PeakConquestOrder order)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var sign = order == PeakConquestOrder.MostSolved ? -1 : 1;
        var expectedIds = PublishedConquests()
            .OrderBy(seeded => sign * SolvedByClubCount(seeded))
            .ThenBy(seeded => seeded.Name, StringComparer.Ordinal)
            .Select(seeded => seeded.Id);

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>(
            $"{Url}?pageSize=100&order={order}", JsonOptions);

        conquests!.Items.Select(conquest => conquest.Id).Should().Equal(expectedIds);
    }

    [Fact]
    public async Task Explorer_who_does_not_own_the_club_does_not_get_the_conquests_with_its_state()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}?clubId={SocialReseed.PhotographersClubId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Conquests_with_the_state_of_a_club_that_does_not_exist_are_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}?clubId={Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // The photographers completed one of these conquests too, but their badge is not here.
    [Fact]
    public async Task Owner_sees_the_badges_of_the_club_from_the_newest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var expected = PeakConquestRegistrationSeed.All
            .Where(registration => registration.ClubId == SocialReseed.SailorsClubId && registration.CompletedAt is not null)
            .OrderByDescending(registration => registration.CompletedAt)
            .Select(registration =>
            {
                var conquest = PeakConquestSeed.All.Single(seeded => seeded.Id == registration.ConquestId);
                return new ClubBadgeDto(conquest.Name, conquest.Difficulty, registration.CompletedAt!.Value);
            });

        var badges = await client.GetFromJsonAsync<List<ClubBadgeDto>>(BadgesUrl(SocialReseed.SailorsClubId), JsonOptions);

        badges.Should().Equal(expected);
    }

    [Fact]
    public async Task Explorer_who_does_not_own_the_club_does_not_get_its_badges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(BadgesUrl(SocialReseed.PhotographersClubId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Badges_of_a_club_that_does_not_exist_are_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(BadgesUrl(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_does_not_get_the_badges_of_a_club()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(BadgesUrl(SocialReseed.SailorsClubId));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_does_not_get_the_badges_of_a_club()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(BadgesUrl(SocialReseed.SailorsClubId));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // The messages of this conquest have only ASCII letters, so they would appear in the body as they are written.
    [Fact]
    public async Task Conquest_details_show_the_challenges_and_the_minimum_team_size_without_the_completion_messages()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = PeakConquestSeed.PublishedForTeamOfThree;

        var body = await client.GetStringAsync($"{Url}/{seeded.Id}");

        var conquest = JsonSerializer.Deserialize<PublishedPeakConquestDto>(body, JsonOptions)!;
        conquest.Description.Should().Be(seeded.Description);
        conquest.MinimumTeamSize.Should().Be(seeded.Challenges.Max(challenge => challenge.Content.RequiredParticipants));
        conquest.Challenges.Select(challenge => challenge.Name).Should().Equal(seeded.Challenges.Select(challenge => challenge.Content.Name));
        body.Should().NotContainAny(seeded.Challenges.Select(challenge => challenge.Content.CompletionMessage));
    }

    [Fact]
    public async Task Conquest_that_is_not_published_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{PeakConquestSeed.Retired.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_browse_conquests()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_browse_conquests_as_an_explorer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
