using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ClubRegistration;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration.ClubRegistration;

public class ClubRegistrationCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/peak-conquest-registrations";

    public ClubRegistrationCommandTests(GamesApiFactory factory) : base(factory) { }

    // All members of the photographers' club, including its owner SecondExplorer.
    private static RegisterClubDto PhotographersRequest(PeakConquest conquest) => new(
        conquest.Id,
        SocialReseed.PhotographersClubId,
        [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer]);

    private static string WithdrawUrl(PeakConquestRegistration registration) => $"{Url}/{registration.Id}/withdraw";

    private PeakConquestRegistration LoadStored(PeakConquestRegistration seeded)
    {
        using var context = Factory.CreateContext<GamesDbContext>();
        return context.PeakConquestRegistrations.Single(registration => registration.Id == seeded.Id);
    }

    [Fact]
    public async Task Owner_registers_their_club_and_the_registration_is_stored_as_active()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var request = PhotographersRequest(PeakConquestSeed.PublishedForTeamOfThree);
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquestRegistrations.Count();

        var response = await client.PostAsJsonAsync(Url, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquestRegistrations.Count().Should().Be(countBefore + 1);
        var stored = assertContext.PeakConquestRegistrations.Single(registration => registration.Id == createdId);
        stored.ConquestId.Should().Be(request.ConquestId);
        stored.ClubId.Should().Be(request.ClubId);
        stored.ParticipantIds.Should().Equal(request.ParticipantIds);
        stored.Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    // The sailors have three easy badges: one for a published conquest, one for a retired and one for an archived conquest.
    [Fact]
    public async Task Club_with_enough_easy_badges_registers_for_a_medium_conquest_and_the_registration_is_stored_as_active()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var request = new RegisterClubDto(
            PeakConquestSeed.PublishedMediumForTeamOfTwo.Id,
            SocialReseed.SailorsClubId,
            [WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer]);

        var response = await client.PostAsJsonAsync(Url, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PeakConquestRegistrations.Single(registration => registration.Id == createdId);
        stored.ConquestId.Should().Be(request.ConquestId);
        stored.ClubId.Should().Be(request.ClubId);
        stored.Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    [Fact]
    public async Task Registering_a_club_that_is_already_registered_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquestRegistrations.Count();

        var response = await client.PostAsJsonAsync(Url, PhotographersRequest(PeakConquestSeed.PublishedWithRegisteredPhotographers), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquestRegistrations.Count().Should().Be(countBefore);
    }

    // The explorer is a member of the club, but does not own it.
    [Fact]
    public async Task Registering_someone_elses_club_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.PeakConquestRegistrations.Count();

        var response = await client.PostAsJsonAsync(Url, PhotographersRequest(PeakConquestSeed.PublishedForTeamOfThree), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquestRegistrations.Count().Should().Be(countBefore);
    }

    // The second request either finds the first registration (400) or is refused by the unique index when it saves
    // (500). Which of the two happens depends on timing, so this test guards the outcome and can pass without the index.
    [Fact]
    public async Task Of_two_simultaneous_registrations_of_a_club_for_the_same_conquest_exactly_one_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var request = PhotographersRequest(PeakConquestSeed.PublishedForTeamOfThree);

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync(Url, request, JsonOptions),
            client.PostAsJsonAsync(Url, request, JsonOptions));

        responses.Should().ContainSingle(response => response.StatusCode == HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquestRegistrations
            .Where(registration => registration.ConquestId == request.ConquestId && registration.ClubId == request.ClubId)
            .ToList()
            .Should().ContainSingle().Which.Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    [Fact]
    public async Task Anonymous_user_cannot_register_a_club()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, PhotographersRequest(PeakConquestSeed.PublishedForTeamOfThree), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_register_a_club()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(Url, PhotographersRequest(PeakConquestSeed.PublishedForTeamOfThree), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Club_that_withdrew_registers_again_for_the_same_conquest_and_the_withdrawn_registration_stays_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var withdrawn = PeakConquestRegistrationSeed.WithdrawnPhotographersWithOneFormerMember;

        var response = await client.PostAsJsonAsync(Url, PhotographersRequest(PeakConquestSeed.PublishedWithWithdrawnPhotographers), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PeakConquestRegistrations
            .Where(registration => registration.ConquestId == withdrawn.ConquestId && registration.ClubId == withdrawn.ClubId)
            .ToList()
            .Select(registration => (registration.Id, registration.Status))
            .Should().BeEquivalentTo(
            [
                (withdrawn.Id, PeakConquestRegistrationStatus.Withdrawn),
                (createdId, PeakConquestRegistrationStatus.Active)
            ]);
    }

    [Fact]
    public async Task Owner_withdraws_their_club_and_the_registration_is_stored_as_withdrawn()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var registration = PeakConquestRegistrationSeed.PhotographersForPublished;

        var response = await client.PostAsJsonAsync(WithdrawUrl(registration), new WithdrawRegistrationDto(PeakConquestStatus.Published, 0), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        LoadStored(registration).Status.Should().Be(PeakConquestRegistrationStatus.Withdrawn);
    }

    // The conquest is retired, while the owner's page still showed it as published.
    [Fact]
    public async Task Withdrawing_from_a_stale_page_is_rejected_and_the_registration_stays_active()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var registration = PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember;

        var response = await client.PostAsJsonAsync(WithdrawUrl(registration), new WithdrawRegistrationDto(PeakConquestStatus.Published, 0), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        LoadStored(registration).Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    // The team has solved one challenge, while the owner's page still showed none.
    [Fact]
    public async Task Withdrawing_with_an_old_number_of_solved_challenges_is_rejected_and_the_registration_stays_active()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var registration = PeakConquestRegistrationSeed.PhotographersOnSecondChallenge;

        var response = await client.PostAsJsonAsync(WithdrawUrl(registration), new WithdrawRegistrationDto(PeakConquestStatus.Published, 0), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        LoadStored(registration).Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    // The explorer is a member of the club, but does not own it.
    [Fact]
    public async Task Withdrawing_someone_elses_club_is_rejected_and_the_registration_stays_active()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var registration = PeakConquestRegistrationSeed.PhotographersForPublished;

        var response = await client.PostAsJsonAsync(WithdrawUrl(registration), new WithdrawRegistrationDto(PeakConquestStatus.Published, 0), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        LoadStored(registration).Status.Should().Be(PeakConquestRegistrationStatus.Active);
    }

    [Fact]
    public async Task Anonymous_user_cannot_withdraw_a_club()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            WithdrawUrl(PeakConquestRegistrationSeed.PhotographersForPublished), new WithdrawRegistrationDto(PeakConquestStatus.Published, 0), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_withdraw_a_club()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(
            WithdrawUrl(PeakConquestRegistrationSeed.PhotographersForPublished), new WithdrawRegistrationDto(PeakConquestStatus.Published, 0), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
