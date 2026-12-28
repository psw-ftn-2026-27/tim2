using FluentAssertions;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorGameTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly TraitorGameSettings Settings = new(
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(1),
        1,
        TimeSpan.FromMinutes(3),
        300);

    private static List<Guid> CreatePlayers(int count)
    {
        return Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();
    }

    private static TraitorGame CreateOffer(List<Guid> players)
    {
        return new TraitorGame(Guid.NewGuid(), Guid.NewGuid(), players, Settings, Now);
    }

    private static TraitorGame CreateOfferAcceptedByAll(List<Guid> players)
    {
        var game = CreateOffer(players);
        foreach (var player in players)
        {
            game.Accept(player, Now.AddSeconds(10));
        }
        return game;
    }

    private static List<TraitorTaskPoint> CreatePoints(int count)
    {
        return Enumerable.Range(0, count).Select(_ => new TraitorTaskPoint(Guid.NewGuid(), [0, 1, 2])).ToList();
    }

    [Fact]
    public void Offer_is_created_with_every_player_pending_and_remembers_its_end_and_settings()
    {
        var players = CreatePlayers(4);

        var game = CreateOffer(players);

        game.Status.Should().Be(TraitorGameStatus.Offered);
        game.Players.Select(player => player.PlayerId).Should().BeEquivalentTo(players);
        game.Players.Should().OnlyContain(player => player.Response == TraitorGameResponse.Pending);
        game.OfferEndsAt.Should().Be(Now + Settings.OfferDuration);
        game.Settings.Should().Be(Settings);
    }

    [Fact]
    public void Offer_with_fewer_than_four_players_is_rejected()
    {
        var creation = () => CreateOffer(CreatePlayers(3));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Offer_with_a_repeated_player_is_rejected()
    {
        var players = CreatePlayers(3);
        players.Add(players[0]);

        var creation = () => CreateOffer(players);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Second_answer_of_the_same_player_is_rejected()
    {
        var players = CreatePlayers(5);
        var game = CreateOffer(players);
        game.Accept(players[0], Now.AddSeconds(10));

        var answer = () => game.Decline(players[0], Now.AddSeconds(20));

        answer.Should().Throw<DomainException>();
    }

    [Fact]
    public void Accepting_remembers_when_the_offer_was_last_answered()
    {
        var players = CreatePlayers(5);
        var game = CreateOffer(players);

        game.Accept(players[0], Now.AddSeconds(10));

        game.LastAnsweredAt.Should().Be(Now.AddSeconds(10));
    }

    [Fact]
    public void Declining_remembers_when_the_offer_was_last_answered()
    {
        var players = CreatePlayers(5);
        var game = CreateOffer(players);

        game.Decline(players[0], Now.AddSeconds(10));

        game.LastAnsweredAt.Should().Be(Now.AddSeconds(10));
    }

    [Fact]
    public void Answer_after_the_offer_ends_is_rejected()
    {
        var players = CreatePlayers(4);
        var game = CreateOffer(players);

        var answer = () => game.Accept(players[0], game.OfferEndsAt);

        answer.Should().Throw<DomainException>();
    }

    [Fact]
    public void Answer_of_a_player_who_is_not_in_the_offer_is_rejected()
    {
        var game = CreateOffer(CreatePlayers(4));

        var answer = () => game.Decline(Guid.NewGuid(), Now.AddSeconds(10));

        answer.Should().Throw<DomainException>();
    }

    [Fact]
    public void Decline_that_still_leaves_four_possible_confirmations_keeps_the_offer()
    {
        var players = CreatePlayers(6);
        var game = CreateOffer(players);
        game.Decline(players[0], Now.AddSeconds(10));

        game.Decline(players[1], Now.AddSeconds(20));

        game.Status.Should().Be(TraitorGameStatus.Offered);
    }

    [Fact]
    public void Decline_after_which_four_confirmations_are_no_longer_possible_fails_the_offer()
    {
        var players = CreatePlayers(6);
        var game = CreateOffer(players);
        game.Decline(players[0], Now.AddSeconds(10));
        game.Decline(players[1], Now.AddSeconds(20));

        game.Decline(players[2], Now.AddSeconds(30));

        game.Status.Should().Be(TraitorGameStatus.Failed);
        game.FailureReason.Should().Be(TraitorGameFailureReason.NotEnoughPlayers);
    }

    [Fact]
    public void Game_is_ready_to_start_once_everyone_answered_with_four_confirmations()
    {
        var players = CreatePlayers(5);
        var game = CreateOffer(players);
        game.Decline(players[4], Now.AddSeconds(5));
        players.Take(4).ToList().ForEach(player => game.Accept(player, Now.AddSeconds(10)));

        var isReady = game.IsReadyToStart(Now.AddSeconds(20));

        isReady.Should().BeTrue();
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(3, false)]
    public void Ended_offer_is_ready_to_start_only_with_four_confirmations(int acceptedCount, bool expected)
    {
        var players = CreatePlayers(6);
        var game = CreateOffer(players);
        players.Take(acceptedCount).ToList().ForEach(player => game.Accept(player, Now.AddSeconds(10)));

        var isReady = game.IsReadyToStart(game.OfferEndsAt);

        isReady.Should().Be(expected);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(4, 7)]
    [InlineData(5, 4)]
    [InlineData(6, 4)]
    public void Each_player_gets_two_different_points_and_each_of_the_min_of_players_and_quizzes_points_gets_two_players(int playerCount, int quizCount)
    {
        var players = CreatePlayers(playerCount);
        var game = CreateOfferAcceptedByAll(players);

        game.Start(players, players[0], CreatePoints(quizCount), Now.AddSeconds(20));

        var tasks = game.Players.SelectMany(player => player.Tasks.Select(task => new { player.PlayerId, task.QuizId })).ToList();
        game.Players.Should().OnlyContain(player => player.Tasks.Count == 2 && player.Tasks[0].QuizId != player.Tasks[1].QuizId);
        var playersPerPoint = tasks.GroupBy(task => task.QuizId).Select(point => point.Select(task => task.PlayerId).Distinct().Count()).ToList();
        playersPerPoint.Should().HaveCount(Math.Min(playerCount, quizCount)).And.OnlyContain(count => count >= 2);
    }

    [Fact]
    public void Same_order_and_points_with_another_traitor_give_the_same_tasks()
    {
        var players = CreatePlayers(5);
        var points = CreatePoints(4);
        var first = CreateOfferAcceptedByAll(players);
        var second = CreateOfferAcceptedByAll(players);
        first.Start(players, players[0], points, Now.AddSeconds(20));

        second.Start(players, players[3], points, Now.AddSeconds(20));

        second.Players.Select(player => player.Tasks.Select(task => (task.QuizId, task.QuestionIndex)))
            .Should().BeEquivalentTo(first.Players.Select(player => player.Tasks.Select(task => (task.QuizId, task.QuestionIndex))), options => options.WithStrictOrdering());
    }

    [Fact]
    public void Traitor_who_did_not_accept_the_offer_is_rejected()
    {
        var players = CreatePlayers(5);
        var game = CreateOffer(players);
        game.Decline(players[4], Now.AddSeconds(5));
        players.Take(4).ToList().ForEach(player => game.Accept(player, Now.AddSeconds(10)));

        var start = () => game.Start(players.Take(4).ToList(), players[4], CreatePoints(4), Now.AddSeconds(20));

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Task_phase_ends_its_duration_after_the_actual_start_of_the_game()
    {
        var players = CreatePlayers(4);
        var game = CreateOffer(players);
        players.ForEach(player => game.Accept(player, Now.AddSeconds(10)));
        var startedAt = game.OfferEndsAt.AddSeconds(40);

        game.Start(players, players[0], CreatePoints(4), startedAt);

        game.StartedAt.Should().Be(startedAt);
        game.TasksEndAt.Should().Be(startedAt + Settings.TaskPhaseDuration);
    }

    [Fact]
    public void Players_on_the_same_point_take_the_questions_of_its_shuffled_list_in_turn_round_and_round()
    {
        var players = CreatePlayers(6);
        var game = CreateOfferAcceptedByAll(players);
        var points = CreatePoints(4);
        points[0] = new TraitorTaskPoint(points[0].QuizId, [2, 0]);

        game.Start(players, players[0], points, Now.AddSeconds(20));

        var questionsOnFirstPoint = players
            .SelectMany(playerId => game.Players.Single(player => player.PlayerId == playerId).Tasks)
            .Where(task => task.QuizId == points[0].QuizId)
            .Select(task => task.QuestionIndex);
        questionsOnFirstPoint.Should().Equal(2, 0, 2);
    }

    [Fact]
    public void Start_with_fewer_than_four_points_fails_the_offer_for_lack_of_quizzes()
    {
        var players = CreatePlayers(4);
        var game = CreateOfferAcceptedByAll(players);

        var started = game.Start(players, players[0], CreatePoints(3), Now.AddSeconds(20));

        started.Should().BeFalse();
        game.Status.Should().Be(TraitorGameStatus.Failed);
        game.FailureReason.Should().Be(TraitorGameFailureReason.NotEnoughQuizzes);
    }

    [Fact]
    public void Second_start_of_the_same_game_returns_false_and_changes_nothing()
    {
        var players = CreatePlayers(4);
        var game = CreateOfferAcceptedByAll(players);
        game.Start(players, players[0], CreatePoints(4), Now.AddSeconds(20));
        var tasksBefore = game.Players.SelectMany(player => player.Tasks).Select(task => task.Id).ToList();

        var started = game.Start(players, players[1], CreatePoints(4), Now.AddSeconds(30));

        started.Should().BeFalse();
        game.TraitorId.Should().Be(players[0]);
        game.StartedAt.Should().Be(Now.AddSeconds(20));
        game.Players.SelectMany(player => player.Tasks).Select(task => task.Id).Should().Equal(tasksBefore);
    }

    [Fact]
    public void Failed_offer_cannot_start()
    {
        var players = CreatePlayers(4);
        var game = CreateOffer(players);
        game.Decline(players[0], Now.AddSeconds(10));

        var start = () => game.Start(players.Skip(1).ToList(), players[1], CreatePoints(4), Now.AddSeconds(20));

        start.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Accepted_offer_is_active_until_a_minute_after_its_end(int secondsAfterLimit, bool expected)
    {
        var players = CreatePlayers(4);
        var game = CreateOffer(players);
        game.Accept(players[0], Now.AddSeconds(10));

        var isActive = game.IsActiveAt(game.OfferEndsAt.AddMinutes(1).AddSeconds(secondsAfterLimit));

        isActive.Should().Be(expected);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Game_in_progress_is_active_until_its_voting_ends(int secondsAfterLimit, bool expected)
    {
        var players = CreatePlayers(4);
        var game = CreateOfferAcceptedByAll(players);
        game.Start(players, players[0], CreatePoints(4), Now.AddSeconds(20));

        var isActive = game.IsActiveAt(game.TasksEndAt!.Value + Settings.VotingDuration + TimeSpan.FromSeconds(secondsAfterLimit));

        isActive.Should().Be(expected);
    }

    [Fact]
    public void Failed_game_is_not_active()
    {
        var players = CreatePlayers(4);
        var game = CreateOffer(players);
        game.Decline(players[0], Now.AddSeconds(10));

        var isActive = game.IsActiveAt(Now.AddSeconds(20));

        isActive.Should().BeFalse();
    }
}
