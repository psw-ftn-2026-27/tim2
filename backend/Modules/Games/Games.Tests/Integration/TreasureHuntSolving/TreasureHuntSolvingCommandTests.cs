using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Questions;
using Games.Domain.TreasureHuntAttempts;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntSolving;

public class TreasureHuntSolvingCommandTests : BaseIntegrationTest
{
    public TreasureHuntSolvingCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Player_whose_attempt_expired_starts_the_treasure_hunt_again_and_the_old_attempt_is_stored_as_expired_next_to_a_new_one_in_progress()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedSynagogueTrail;
        var expiredAttempt = TreasureHuntAttemptSeed.ThirdExplorersSynagogueTrailPastItsDeadline;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{treasureHunt.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(attempt =>
            attempt.TreasureHuntId == treasureHunt.Id
            && attempt.PlayerId == WellKnownUsers.ThirdExplorer
            && attempt.Status == TreasureHuntAttemptStatus.InProgress);
        stored.Id.Should().NotBe(expiredAttempt.Id);
        stored.CurrentChallengeIndex.Should().Be(0);
        stored.DeadlineAt.Should().Be(stored.StartedAt.AddHours(24));
        var expired = assertContext.TreasureHuntAttempts.Single(attempt => attempt.Id == expiredAttempt.Id);
        expired.Status.Should().Be(TreasureHuntAttemptStatus.Abandoned);
        expired.AbandonReason.Should().Be(TreasureHuntAbandonReason.Expired);
    }

    [Fact]
    public async Task Starting_from_outside_the_quiz_range_is_rejected_and_no_attempt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedSynagogueTrail;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHuntAttempts.Count();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{treasureHunt.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Count().Should().Be(countBefore);
        assertContext.TreasureHuntAttempts.Should().NotContain(attempt =>
            attempt.TreasureHuntId == treasureHunt.Id && attempt.PlayerId == WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task Starting_an_unknown_treasure_hunt_is_rejected_and_no_attempt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var unknownId = Guid.NewGuid();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var countBefore = arrangeContext.TreasureHuntAttempts.Count();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{unknownId}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Count().Should().Be(countBefore);
        assertContext.TreasureHuntAttempts.Should().NotContain(attempt => attempt.TreasureHuntId == unknownId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedSynagogueTrail.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedSynagogueTrail.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_answers_the_only_quiz_question_correctly_and_the_attempt_moves_to_the_first_location_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersRetiredCityParkAtQuiz;

        var response = await client.PostAsJsonAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/answers", new AnswerQuizDto(0, 0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.CurrentChallengeIndex.Should().Be(1);
        stored.SolvedChallenges.Should().ContainSingle(solved => solved.Index == 0);
    }

    [Fact]
    public async Task Answering_without_an_attempt_in_progress_is_rejected_and_no_attempt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var treasureHunt = TreasureHuntSeed.RetiredCityPark;

        var response = await client.PostAsJsonAsync($"/api/games/treasure-hunts/{treasureHunt.Id}/answers", new AnswerQuizDto(0, 0));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Should().NotContain(attempt =>
            attempt.TreasureHuntId == treasureHunt.Id && attempt.PlayerId == WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task Answering_after_the_deadline_has_passed_is_rejected_and_the_answer_is_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersSynagogueTrailPastItsDeadline;

        var response = await client.PostAsJsonAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/answers", new AnswerQuizDto(0, 0));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id).QuizProgress.AnsweredCount.Should().Be(0);
    }

    [Fact]
    public async Task Anonymous_user_cannot_answer_a_treasure_hunt_question()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredCityPark.Id}/answers", new AnswerQuizDto(0, 0));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_answer_a_treasure_hunt_question()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredCityPark.Id}/answers", new AnswerQuizDto(0, 0));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_retries_a_failed_quiz_and_its_answers_are_cleared()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.SecondExplorersSynagogueTrailWithFailedQuiz;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/quiz-retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.QuizProgress.AnsweredCount.Should().Be(0);
        stored.QuizProgress.Result.Should().BeNull();
    }

    [Fact]
    public async Task Retrying_the_quiz_without_an_attempt_in_progress_is_rejected_and_no_attempt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedSynagogueTrail;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{treasureHunt.Id}/quiz-retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Should().NotContain(attempt =>
            attempt.TreasureHuntId == treasureHunt.Id && attempt.PlayerId == WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task Retrying_a_solved_quiz_is_rejected_and_the_attempt_stays_on_the_location_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.SecondExplorersKalemegdanTrailAfterSolvedQuiz;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/quiz-retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.CurrentChallengeIndex.Should().Be(1);
        stored.QuizProgress.Result.Should().NotBeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_retry_a_treasure_hunt_quiz()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedSynagogueTrail.Id}/quiz-retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_retry_a_treasure_hunt_quiz()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedSynagogueTrail.Id}/quiz-retry", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_at_the_start_activates_the_current_location_challenge_and_its_search_radius_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.SecondExplorersKalemegdanTrailAfterSolvedQuiz;
        var layout = TreasureHuntSeed.PublishedKalemegdanTrail.LocationChallenges[0].Layout;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.LocationChallengeProgress.SearchRadiusInMeters.Should().BeInRange(layout.SearchRadiusInMeters(0), layout.SearchRadiusInMeters(100));
    }

    [Fact]
    public async Task Activating_a_location_challenge_without_an_attempt_in_progress_is_rejected_and_no_attempt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedKalemegdanTrail;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{treasureHunt.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Should().NotContain(attempt =>
            attempt.TreasureHuntId == treasureHunt.Id && attempt.PlayerId == WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task Activating_a_location_challenge_before_the_quiz_is_solved_is_rejected_and_no_search_radius_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersRetiredCityParkAtQuiz;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id).LocationChallengeProgress.SearchRadiusInMeters.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_activate_a_treasure_hunt_location_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedKalemegdanTrail.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_activate_a_treasure_hunt_location_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedKalemegdanTrail.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Check_that_discovers_the_last_hidden_point_completes_the_treasure_hunt_and_stores_its_xp()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ExplorersNorthTrailWithLastChallengeActivated;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.Status.Should().Be(TreasureHuntAttemptStatus.Completed);
        stored.CompletedAt.Should().NotBeNull();
        stored.AwardedXp.Should().Be(TreasureHuntSeed.PublishedNorthTrail.Xp);
    }

    [Fact]
    public async Task Checking_without_an_attempt_in_progress_is_rejected_and_no_attempt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedNorthTrail;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{treasureHunt.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Should().NotContain(attempt =>
            attempt.TreasureHuntId == treasureHunt.Id && attempt.PlayerId == WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task Checking_while_the_quiz_is_the_current_challenge_is_rejected_and_the_attempt_stays_on_the_quiz()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersRetiredCityParkAtQuiz;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.CurrentChallengeIndex.Should().Be(0);
        stored.LocationChallengeProgress.DiscoveredPointNumbers.Should().BeEmpty();
    }

    [Fact]
    public async Task Anonymous_user_cannot_check_a_treasure_hunt_position()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedNorthTrail.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_a_treasure_hunt_position()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.PublishedNorthTrail.Id}/checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_abandons_an_attempt_in_progress_and_it_is_stored_as_abandoned_by_the_player()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersRetiredCityParkAtQuiz;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.Status.Should().Be(TreasureHuntAttemptStatus.Abandoned);
        stored.AbandonReason.Should().Be(TreasureHuntAbandonReason.ByPlayer);
    }

    [Fact]
    public async Task Abandoning_without_an_attempt_in_progress_is_rejected_and_no_attempt_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var treasureHunt = TreasureHuntSeed.RetiredCityPark;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{treasureHunt.Id}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TreasureHuntAttempts.Should().NotContain(attempt =>
            attempt.TreasureHuntId == treasureHunt.Id && attempt.PlayerId == WellKnownUsers.Explorer);
    }

    [Fact]
    public async Task Abandoning_an_attempt_past_its_deadline_is_rejected_and_its_stored_status_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersSynagogueTrailPastItsDeadline;

        var response = await client.PostAsync($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TreasureHuntAttempts.Single(saved => saved.Id == attempt.Id);
        stored.Status.Should().Be(TreasureHuntAttemptStatus.InProgress);
        stored.AbandonReason.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_abandon_a_treasure_hunt()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredCityPark.Id}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_abandon_a_treasure_hunt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredCityPark.Id}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
