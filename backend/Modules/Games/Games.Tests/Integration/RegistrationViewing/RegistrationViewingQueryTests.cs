using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Application.Locations;
using Games.Application.PeakConquestRegistrations;
using Games.Application.PeakConquests;
using Games.Application.RegistrationViewing;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration.RegistrationViewing;

public class RegistrationViewingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/peak-conquest-registrations";

    public RegistrationViewingQueryTests(GamesApiFactory factory) : base(factory) { }

    // The explorer is a member of the club, but was not chosen for this registration.
    [Fact]
    public async Task Member_who_was_not_chosen_does_not_get_the_registration()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // The fourth explorer was chosen for this registration, but has left the club since.
    [Fact]
    public async Task Former_member_does_not_get_the_registration_they_were_chosen_for()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.GetAsync($"{Url}/{PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Participant_sees_the_progress_and_the_attempt_at_the_current_challenge_and_the_message_of_the_one_they_solved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = PeakConquestRegistrationSeed.PhotographersOnSecondChallenge;
        var solvedContent = PeakConquestSeed.PublishedOpenNow.Challenges[0].Content;

        var registration = await client.GetFromJsonAsync<RegistrationDto>($"{Url}/{seeded.Id}", JsonOptions);

        registration!.IsParticipant.Should().BeTrue();
        registration.SolvedChallengeCount.Should().Be(1);
        registration.CompletedAt.Should().BeNull();
        registration.Badge.Should().BeNull();
        registration.CurrentAttempt!.JoinedUserIds.Should().Equal(WellKnownUsers.SecondExplorer);
        registration.CurrentAttempt.EndsAt.Should().Be(seeded.Attempts.Single(attempt => attempt.SolvedAt is null).EndsAt);
        registration.Challenges
            .Select(challenge => (challenge.State, challenge.HasTakenPart, challenge.EarnedXp, challenge.IsAlreadyAwarded, challenge.CompletionMessage))
            .Should().Equal(
                (RegistrationChallengeState.Solved, true, solvedContent.Xp, true, solvedContent.CompletionMessage),
                (RegistrationChallengeState.Current, false, null, false, null),
                (RegistrationChallengeState.Upcoming, false, null, false, null));
    }

    [Fact]
    public async Task Participant_sees_the_badge_of_a_completed_registration_after_the_conquest_was_archived()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = PeakConquestRegistrationSeed.SailorsCompletedArchived;
        var conquest = PeakConquestSeed.ArchivedCompletedBySailors;

        var registration = await client.GetFromJsonAsync<RegistrationDto>($"{Url}/{seeded.Id}", JsonOptions);

        registration!.ConquestStatus.Should().Be(PeakConquestStatus.Archived);
        registration.State.Should().Be(PeakConquestRegistrationState.Completed);
        registration.Badge.Should().Be(new ClubBadgeDto(conquest.Name, conquest.Difficulty, seeded.CompletedAt!.Value));
    }

    // The messages of this conquest have only ASCII letters, so they would appear in the body as they are written.
    [Fact]
    public async Task Participant_who_was_not_in_the_solved_attempt_does_not_get_its_completion_message()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var body = await client.GetStringAsync($"{Url}/{PeakConquestRegistrationSeed.PhotographersOnSecondChallenge.Id}");

        var registration = JsonSerializer.Deserialize<RegistrationDto>(body, JsonOptions)!;
        registration.Challenges[0].State.Should().Be(RegistrationChallengeState.Solved);
        registration.Challenges[0].HasTakenPart.Should().BeFalse();
        body.Should().NotContainAny(PeakConquestSeed.PublishedOpenNow.Challenges.Select(challenge => challenge.Content.CompletionMessage));
    }

    // The messages of the archived conquest have only ASCII letters, so they would appear in the body as they are written.
    [Fact]
    public async Task Participant_sees_the_challenges_of_an_archived_conquest_in_order_without_the_completion_messages()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var challenges = PeakConquestSeed.ArchivedWithRegisteredPhotographers.Challenges;

        var body = await client.GetStringAsync($"{Url}/{PeakConquestRegistrationSeed.PhotographersForArchived.Id}");

        var registration = JsonSerializer.Deserialize<RegistrationDto>(body, JsonOptions)!;
        registration.IsOwner.Should().BeFalse();
        registration.Challenges.Select(challenge => challenge.Challenge).Should().Equal(challenges.Select(challenge => new PlayerPeakChallengeDto(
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

    // The user owns the photographers' club and sees all of its registrations, although they were not chosen for one of
    // them. In the sailors' club they are only a member, but were chosen for all of its registrations.
    [Fact]
    public async Task Registration_list_shows_when_each_registration_was_made_and_what_ended_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var expected = PeakConquestRegistrationSeed.All
            .Where(seeded => seeded.ClubId == SocialReseed.PhotographersClubId || seeded.ClubId == SocialReseed.SailorsClubId)
            .ToList();

        var registrations = await client.GetFromJsonAsync<PageResult<RegistrationSummaryDto>>($"{Url}?pageSize=100", JsonOptions);

        registrations!.TotalCount.Should().Be(expected.Count);
        registrations.Items.Select(registration => (registration.Id, registration.RegisteredAt))
            .Should().BeEquivalentTo(expected.Select(seeded => (seeded.Id, seeded.RegisteredAt)));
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
                PeakConquestRegistrationSeed.PhotographersForRetiredWithOneFormerMember.Id,
                PeakConquestRegistrationSeed.PhotographersOnSecondChallenge.Id,
                PeakConquestRegistrationSeed.PhotographersAwaitingCheck.Id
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
