using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntSolving;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntSolving;

public class TreasureHuntSolvingQueryTests : BaseIntegrationTest
{
    public TreasureHuntSolvingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Progress_does_not_return_the_photos_of_locked_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedKalemegdanTrail;

        var progress = await client.GetFromJsonAsync<TreasureHuntProgressDto>($"/api/games/treasure-hunts/{treasureHunt.Id}/progress", JsonOptions);

        progress!.Phase.Should().Be(TreasureHuntProgressPhase.InProgress);
        var active = progress.Steps.Single(step => step.Index == 1);
        active.State.Should().Be(TreasureHuntStepState.Active);
        active.ImageUrls.Should().Equal(treasureHunt.LocationChallenges[0].Layout.HiddenPoints.Select(point => point.ImageUrl));
        var locked = progress.Steps.Single(step => step.Index == 2);
        locked.State.Should().Be(TreasureHuntStepState.Locked);
        locked.ImageUrls.Should().BeNull();
    }

    [Fact]
    public async Task Progress_of_a_completed_treasure_hunt_shows_the_duration_until_completion_and_the_awarded_xp()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.SecondExplorersCompletedFortress;

        var progress = await client.GetFromJsonAsync<TreasureHuntProgressDto>($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/progress", JsonOptions);

        progress!.Phase.Should().Be(TreasureHuntProgressPhase.Completed);
        progress.CompletedAt.Should().BeCloseTo(attempt.CompletedAt!.Value, TimeSpan.FromMilliseconds(1));
        progress.ElapsedMinutes.Should().Be((int)(progress.CompletedAt!.Value - progress.StartedAt!.Value).TotalMinutes);
        progress.AwardedXp.Should().Be(TreasureHuntSeed.PublishedFortress.Xp);
        progress.DeadlineAt.Should().BeNull();
        progress.ActiveLocationChallenge.Should().BeNull();
        progress.Steps.Should().OnlyContain(step => step.State == TreasureHuntStepState.Solved);
    }

    [Fact]
    public async Task Progress_after_the_deadline_has_passed_shows_the_treasure_hunt_as_expired_without_the_steps_of_the_old_attempt()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersSynagogueTrailPastItsDeadline;

        var progress = await client.GetFromJsonAsync<TreasureHuntProgressDto>($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/progress", JsonOptions);

        progress!.Phase.Should().Be(TreasureHuntProgressPhase.Expired);
        progress.StartedAt.Should().BeNull();
        progress.Steps.Should().BeEmpty();
        progress.Quiz.Should().BeNull();
    }

    [Fact]
    public async Task Progress_on_the_quiz_shows_the_current_question_with_its_options_and_no_result()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.ThirdExplorersRetiredCityParkAtQuiz;
        var question = TreasureHuntSeed.RetiredCityPark.Quiz.Questions.Items[0];

        var progress = await client.GetFromJsonAsync<TreasureHuntProgressDto>($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/progress", JsonOptions);

        progress!.Phase.Should().Be(TreasureHuntProgressPhase.InProgress);
        progress.DeadlineAt.Should().BeCloseTo(attempt.DeadlineAt, TimeSpan.FromMilliseconds(1));
        progress.Quiz!.CurrentQuestion!.Index.Should().Be(0);
        progress.Quiz.CurrentQuestion.Text.Should().Be(question.Text);
        progress.Quiz.CurrentQuestion.Options.Should().Equal(question.Options.Select(option => option.Text));
        progress.Quiz.IsSolved.Should().BeNull();
        progress.Quiz.Percentage.Should().BeNull();
    }

    [Fact]
    public async Task Progress_after_a_failed_quiz_shows_its_result_as_not_solved_and_no_current_question()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var attempt = TreasureHuntAttemptSeed.SecondExplorersSynagogueTrailWithFailedQuiz;

        var progress = await client.GetFromJsonAsync<TreasureHuntProgressDto>($"/api/games/treasure-hunts/{attempt.TreasureHuntId}/progress", JsonOptions);

        progress!.Phase.Should().Be(TreasureHuntProgressPhase.InProgress);
        progress.Quiz!.CurrentQuestion.Should().BeNull();
        progress.Quiz.CorrectCount.Should().Be(0);
        progress.Quiz.Percentage.Should().Be(0);
        progress.Quiz.IsSolved.Should().BeFalse();
    }
}
