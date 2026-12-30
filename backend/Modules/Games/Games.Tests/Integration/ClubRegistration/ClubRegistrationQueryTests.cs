using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Application.ClubRegistration;
using Games.Application.Locations;
using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration.ClubRegistration;

public class ClubRegistrationQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/peak-conquest-registrations";

    public ClubRegistrationQueryTests(GamesApiFactory factory) : base(factory) { }

    private static string ClubUrl(PeakConquest conquest) => $"{Url}/clubs/{SocialReseed.PhotographersClubId}?conquestId={conquest.Id}";

    // The emails are the ones IdentityReseed puts into the identity schema.
    [Fact]
    public async Task Owner_sees_all_members_of_the_club_with_themselves_and_its_active_registration()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var registration = PeakConquestRegistrationSeed.PhotographersForPublished;

        var club = await client.GetFromJsonAsync<ClubForRegistrationDto>(ClubUrl(PeakConquestSeed.PublishedWithRegisteredPhotographers), JsonOptions);

        club!.Members.Should().BeEquivalentTo(
        [
            new ClubMemberDto(WellKnownUsers.SecondExplorer, "second-explorer@test.com"),
            new ClubMemberDto(WellKnownUsers.Explorer, "explorer@test.com"),
            new ClubMemberDto(WellKnownUsers.ThirdExplorer, "third-explorer@test.com")
        ]);
        club.ActiveRegistrationId.Should().Be(registration.Id);
        club.MissingBadges.Should().BeNull();
    }

    [Fact]
    public async Task Owner_sees_which_badges_the_club_still_needs_for_a_medium_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var club = await client.GetFromJsonAsync<ClubForRegistrationDto>(ClubUrl(PeakConquestSeed.PublishedMedium), JsonOptions);

        club!.MissingBadges.Should().Be(new MissingBadgesDto(3, PeakConquestDifficulty.Easy));
    }

    [Fact]
    public async Task Member_who_does_not_own_the_club_does_not_get_its_members()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(ClubUrl(PeakConquestSeed.PublishedWithRegisteredPhotographers));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // The explorer is a member of the club, but was not chosen for this registration.
    [Fact]
    public async Task Member_who_was_not_chosen_does_not_get_the_registration()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // The messages of this conquest have only ASCII letters, so they would appear in the body as they are written.
    [Fact]
    public async Task Participant_sees_the_challenges_of_an_archived_conquest_in_order_without_the_completion_messages()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var challenges = PeakConquestSeed.ArchivedWithRegisteredPhotographers.Challenges;

        var body = await client.GetStringAsync($"{Url}/{PeakConquestRegistrationSeed.PhotographersForArchived.Id}");

        var registration = JsonSerializer.Deserialize<RegistrationDto>(body, JsonOptions)!;
        registration.IsOwner.Should().BeFalse();
        registration.Challenges.Should().Equal(challenges.Select(challenge => new PlayerPeakChallengeDto(
            challenge.Id,
            challenge.Number,
            challenge.Content.Name,
            challenge.Content.Window.Start,
            challenge.Content.Window.Duration,
            challenge.Content.Window.End(),
            challenge.Content.RequiredParticipants,
            challenge.Content.RangeInMeters,
            challenge.Content.Xp,
            new LocationDto(challenge.Content.Location!.Latitude, challenge.Content.Location.Longitude))));
        body.Should().NotContainAny(challenges.Select(challenge => challenge.Content.CompletionMessage));
    }

    [Fact]
    public async Task Registration_list_of_a_participant_has_only_the_registrations_they_were_chosen_for()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = PeakConquestRegistrationSeed.All.Where(seeded => seeded.ParticipantIds.Contains(WellKnownUsers.Explorer)).ToList();

        var registrations = await client.GetFromJsonAsync<PageResult<RegistrationSummaryDto>>($"{Url}?pageSize=100", JsonOptions);

        registrations!.TotalCount.Should().Be(expected.Count);
        registrations.Items.Select(registration => registration.Id).Should().BeEquivalentTo(expected.Select(seeded => seeded.Id));
    }

    // The fourth explorer was chosen for this registration, but has left the club since.
    [Fact]
    public async Task Registration_list_of_a_former_member_does_not_have_the_registration_they_were_chosen_for()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var seeded = PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember;

        var registrations = await client.GetFromJsonAsync<PageResult<RegistrationSummaryDto>>($"{Url}?pageSize=100", JsonOptions);

        registrations!.Items.Should().NotContain(registration => registration.Id == seeded.Id);
    }

    // The owner was not chosen for one of the seeded registrations.
    [Fact]
    public async Task Registration_list_shows_when_each_registration_was_made_and_what_ended_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var registrations = await client.GetFromJsonAsync<PageResult<RegistrationSummaryDto>>($"{Url}?pageSize=100", JsonOptions);

        registrations!.TotalCount.Should().Be(PeakConquestRegistrationSeed.All.Length);
        registrations.Items.Select(registration => (registration.Id, registration.RegisteredAt))
            .Should().BeEquivalentTo(PeakConquestRegistrationSeed.All.Select(seeded => (seeded.Id, seeded.RegisteredAt)));
        var archived = registrations.Items.Single(registration => registration.Id == PeakConquestRegistrationSeed.PhotographersForArchived.Id);
        archived.ConquestName.Should().Be(PeakConquestSeed.ArchivedWithRegisteredPhotographers.Name);
        archived.State.Should().Be(PeakConquestRegistrationState.Archived);
        registrations.Items.Where(registration => registration.State == PeakConquestRegistrationState.Withdrawn).Select(registration => registration.Id)
            .Should().BeEquivalentTo(
            [
                PeakConquestRegistrationSeed.WithdrawnPhotographersWithOneFormerMember.Id,
                PeakConquestRegistrationSeed.WithdrawnPhotographersWithoutOwner.Id
            ]);
        registrations.Items.Where(registration => registration.State == PeakConquestRegistrationState.Active).Select(registration => registration.Id)
            .Should().BeEquivalentTo(
            [
                PeakConquestRegistrationSeed.PhotographersForPublished.Id,
                PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember.Id
            ]);
    }

    [Fact]
    public async Task Registration_tells_the_owner_that_they_own_the_club_who_left_it_and_that_too_few_members_remain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember;

        var registration = await client.GetFromJsonAsync<RegistrationDto>($"{Url}/{seeded.Id}", JsonOptions);

        registration!.State.Should().Be(PeakConquestRegistrationState.Active);
        registration.IsOwner.Should().BeTrue();
        registration.HasTooFewMembers.Should().BeTrue();
        registration.Participants.Select(participant => participant.UserId).Should().BeEquivalentTo(seeded.ParticipantIds);
        registration.Participants.Where(participant => !participant.IsMember)
            .Should().ContainSingle().Which.UserId.Should().Be(WellKnownUsers.FourthExplorer);
    }

    [Fact]
    public async Task Withdrawn_registration_marks_the_participant_who_left_the_club_but_does_not_tell_that_too_few_members_remain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = PeakConquestRegistrationSeed.WithdrawnPhotographersWithOneFormerMember;

        var registration = await client.GetFromJsonAsync<RegistrationDto>($"{Url}/{seeded.Id}", JsonOptions);

        registration!.State.Should().Be(PeakConquestRegistrationState.Withdrawn);
        registration.RegisteredAt.Should().Be(seeded.RegisteredAt);
        registration.ConquestId.Should().Be(seeded.ConquestId);
        registration.ConquestStatus.Should().Be(PeakConquestStatus.Published);
        registration.HasTooFewMembers.Should().BeFalse();
        registration.Participants.Where(participant => !participant.IsMember)
            .Should().ContainSingle().Which.UserId.Should().Be(WellKnownUsers.FourthExplorer);
    }

    [Fact]
    public async Task Anonymous_user_cannot_read_registrations()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_read_registrations()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
