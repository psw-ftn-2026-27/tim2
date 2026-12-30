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
        TimeSpan.FromMinutes(2),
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

    // Four of the five players can still confirm the offer: one declined, and those who did not accept are pending.
    private static TraitorGame CreateOfferWithOneDeclined(int acceptedCount)
    {
        var players = CreatePlayers(5);
        var game = CreateOffer(players);
        game.Decline(players[4], Now.AddSeconds(5));
        players.Take(acceptedCount).ToList().ForEach(player => game.Accept(player, Now.AddSeconds(10)));
        return game;
    }

    [Theory]
    [InlineData(3, -1)]
    [InlineData(4, 0)]
    public void Offer_stays_open_before_its_end_without_four_confirmations_and_at_its_end_with_them(int acceptedCount, int secondsAfterEnd)
    {
        var game = CreateOfferWithOneDeclined(acceptedCount);

        game.FailIfCannotStart(game.OfferEndsAt.AddSeconds(secondsAfterEnd));

        game.Status.Should().Be(TraitorGameStatus.Offered);
        game.FailureReason.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(60)]
    [InlineData(61)]
    public void Ended_offer_without_four_confirmations_fails_for_lack_of_players_however_late_the_check_comes(int secondsAfterEnd)
    {
        var game = CreateOfferWithOneDeclined(3);

        game.FailIfCannotStart(game.OfferEndsAt.AddSeconds(secondsAfterEnd));

        game.Status.Should().Be(TraitorGameStatus.Failed);
        game.FailureReason.Should().Be(TraitorGameFailureReason.NotEnoughPlayers);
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

        game.Start(players, players[0], CreatePoints(3), Now.AddSeconds(20));

        game.Status.Should().Be(TraitorGameStatus.Failed);
        game.FailureReason.Should().Be(TraitorGameFailureReason.NotEnoughQuizzes);
    }

    [Fact]
    public void Second_start_of_the_same_game_changes_nothing()
    {
        var players = CreatePlayers(4);
        var game = CreateOfferAcceptedByAll(players);
        game.Start(players, players[0], CreatePoints(4), Now.AddSeconds(20));
        var tasksBefore = game.Players.SelectMany(player => player.Tasks).Select(task => task.Id).ToList();

        game.Start(players, players[1], CreatePoints(4), Now.AddSeconds(30));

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

        var isActive = game.IsActiveFor(players[0], game.OfferEndsAt.AddMinutes(1).AddSeconds(secondsAfterLimit));

        isActive.Should().Be(expected);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    public void Game_in_progress_is_active_until_its_voting_ends(int secondsAfterEnd, bool expected)
    {
        var players = CreatePlayers(4);
        var game = CreateOfferAcceptedByAll(players);
        game.Start(players, players[0], CreatePoints(4), Now.AddSeconds(20));
        game.RecordPresence(players[0], game.TasksEndAt!.Value + Settings.VotingDuration - TimeSpan.FromMinutes(1));

        var isActive = game.IsActiveFor(players[0], game.TasksEndAt!.Value + Settings.VotingDuration + TimeSpan.FromSeconds(secondsAfterEnd));

        isActive.Should().Be(expected);
    }

    [Fact]
    public void Failed_game_is_not_active()
    {
        var players = CreatePlayers(4);
        var game = CreateOffer(players);
        game.Decline(players[0], Now.AddSeconds(10));

        var isActive = game.IsActiveFor(players[1], Now.AddSeconds(20));

        isActive.Should().BeFalse();
    }

    // The first player of the order gets the points 0 and 1; point 2 belongs to the second and the third player.
    private static readonly IReadOnlyList<Guid> TaskPlayers = CreatePlayers(4);
    private static readonly IReadOnlyList<TraitorTaskPoint> TaskPoints = CreatePoints(4);
    private static readonly DateTime StartedAt = Now.AddSeconds(20);
    private static readonly DateTime DuringTasks = StartedAt.AddMinutes(1);

    private static TraitorGame CreateGameInTaskPhase()
    {
        var game = CreateOfferAcceptedByAll(TaskPlayers.ToList());
        game.Start(TaskPlayers, TaskPlayers[1], TaskPoints, StartedAt);
        return game;
    }

    private static void OpenOrAnswer(TraitorGame game, bool opening, Guid playerId, Guid quizId, DateTime now)
    {
        if (opening)
        {
            game.OpenTask(playerId, quizId, now);
        }
        else
        {
            game.AnswerTask(playerId, quizId, new TraitorTaskAnswer(0, true), now);
        }
    }

    [Fact]
    public void Answer_is_recorded_on_the_answering_players_task()
    {
        var game = CreateGameInTaskPhase();

        game.AnswerTask(TaskPlayers[0], TaskPoints[0].QuizId, new TraitorTaskAnswer(1, false), DuringTasks);

        var task = game.Players.Single(player => player.PlayerId == TaskPlayers[0]).Tasks.Single(task => task.QuizId == TaskPoints[0].QuizId);
        task.Answer.Should().Be(new TraitorTaskAnswer(1, false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Answered_task_can_be_neither_opened_nor_answered_again(bool opening)
    {
        var game = CreateGameInTaskPhase();
        game.AnswerTask(TaskPlayers[0], TaskPoints[0].QuizId, new TraitorTaskAnswer(1, false), DuringTasks);

        var again = () => OpenOrAnswer(game, opening, TaskPlayers[0], TaskPoints[0].QuizId, DuringTasks.AddSeconds(5));

        again.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Task_of_another_player_and_a_player_who_is_not_in_the_game_are_rejected(bool opening, bool playerIsInGame)
    {
        var game = CreateGameInTaskPhase();
        var playerId = playerIsInGame ? TaskPlayers[0] : Guid.NewGuid();

        var solving = () => OpenOrAnswer(game, opening, playerId, TaskPoints[2].QuizId, DuringTasks);

        solving.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Task_is_solved_a_second_before_the_task_phase_ends(bool opening)
    {
        var game = CreateGameInTaskPhase();

        var solving = () => OpenOrAnswer(game, opening, TaskPlayers[0], TaskPoints[0].QuizId, game.TasksEndAt!.Value.AddSeconds(-1));

        solving.Should().NotThrow();
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    public void Task_is_rejected_once_the_task_phase_has_ended(bool opening, int secondsAfterEnd)
    {
        var game = CreateGameInTaskPhase();

        var solving = () => OpenOrAnswer(game, opening, TaskPlayers[0], TaskPoints[0].QuizId, game.TasksEndAt!.Value.AddSeconds(secondsAfterEnd));

        solving.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Both_a_correct_and_an_incorrect_answer_change_when_the_game_was_last_answered(bool isCorrect)
    {
        var game = CreateGameInTaskPhase();

        game.AnswerTask(TaskPlayers[0], TaskPoints[0].QuizId, new TraitorTaskAnswer(0, isCorrect), DuringTasks);

        game.LastTaskAnsweredAt.Should().Be(DuringTasks);
    }

    // TaskPlayers[1] is the traitor.
    private static readonly DateTime PlannedTasksEnd = StartedAt + Settings.TaskPhaseDuration;

    private static TraitorGame CreateGameWithADeclinedPlayer(Guid declinedPlayer)
    {
        var game = CreateOffer([.. TaskPlayers, declinedPlayer]);
        game.Decline(declinedPlayer, Now.AddSeconds(5));
        foreach (var player in TaskPlayers)
        {
            game.Accept(player, Now.AddSeconds(10));
        }
        game.Start(TaskPlayers, TaskPlayers[1], TaskPoints, StartedAt);
        return game;
    }

    private static void AnswerAllTasks(TraitorGame game, IEnumerable<Guid> players, DateTime now)
    {
        foreach (var player in game.Players.Where(player => players.Contains(player.PlayerId)))
        {
            foreach (var task in player.Tasks)
            {
                game.AnswerTask(player.PlayerId, task.QuizId, new TraitorTaskAnswer(0, true), now);
            }
        }
    }

    private static TraitorGame CreateGameInVoting()
    {
        var game = CreateGameInTaskPhase();
        game.StartVotingIfDue(PlannedTasksEnd);
        return game;
    }

    // Everyone votes for the first player, who votes for the second one.
    private static void VoteAll(TraitorGame game, IEnumerable<Guid> voters, DateTime now)
    {
        foreach (var voter in voters)
        {
            game.CastVote(voter, voter == TaskPlayers[0] ? TaskPlayers[1] : TaskPlayers[0], now);
        }
    }

    [Theory]
    [InlineData(-1, TraitorGameStatus.InProgress)]
    [InlineData(0, TraitorGameStatus.Voting)]
    public void Voting_starts_only_once_the_task_phase_has_ended(int secondsAfterEnd, TraitorGameStatus expected)
    {
        var game = CreateGameInTaskPhase();

        game.StartVotingIfDue(PlannedTasksEnd.AddSeconds(secondsAfterEnd));

        game.Status.Should().Be(expected);
    }

    [Fact]
    public void Voting_starts_at_the_last_answer_when_everyone_answered_early_and_the_check_comes_later()
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, TaskPlayers, DuringTasks);

        game.StartVotingIfDue(DuringTasks.AddMinutes(2));

        game.Status.Should().Be(TraitorGameStatus.Voting);
        game.VotingStartedAt.Should().Be(DuringTasks);
        game.VotingEndsAt().Should().Be(DuringTasks + Settings.VotingDuration);
    }

    [Fact]
    public void Voting_does_not_start_early_while_the_traitor_has_not_answered()
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, TaskPlayers.Where(player => player != game.TraitorId), DuringTasks);

        game.StartVotingIfDue(DuringTasks.AddMinutes(2));

        game.Status.Should().Be(TraitorGameStatus.InProgress);
    }

    [Fact]
    public void Player_who_declined_the_offer_does_not_hold_back_an_early_start_of_the_voting()
    {
        var game = CreateGameWithADeclinedPlayer(Guid.NewGuid());
        AnswerAllTasks(game, TaskPlayers, DuringTasks);

        game.StartVotingIfDue(DuringTasks);

        game.Status.Should().Be(TraitorGameStatus.Voting);
    }

    // Some of the tasks are answered, so the last answer is not mistaken for the end of the phase.
    [Fact]
    public void Check_long_after_the_task_phase_starts_the_voting_at_the_planned_end_of_the_phase()
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, [TaskPlayers[0]], DuringTasks);

        game.StartVotingIfDue(PlannedTasksEnd.AddHours(5));

        game.VotingStartedAt.Should().Be(PlannedTasksEnd);
    }

    [Fact]
    public void Vote_before_the_voting_ends_is_recorded()
    {
        var game = CreateGameInVoting();
        var votedAt = game.VotingEndsAt()!.Value.AddSeconds(-1);

        game.CastVote(TaskPlayers[0], TaskPlayers[2], votedAt);

        game.Players.Single(player => player.PlayerId == TaskPlayers[0]).Vote.Should().Be(new TraitorVote(TaskPlayers[2]));
        game.LastVotedAt.Should().Be(votedAt);
    }

    [Fact]
    public void Vote_during_the_task_phase_is_rejected()
    {
        var game = CreateGameInTaskPhase();

        var vote = () => game.CastVote(TaskPlayers[0], TaskPlayers[2], DuringTasks);

        vote.Should().Throw<DomainException>();
    }

    [Fact]
    public void Vote_for_oneself_is_rejected()
    {
        var game = CreateGameInVoting();

        var vote = () => game.CastVote(TaskPlayers[0], TaskPlayers[0], PlannedTasksEnd.AddSeconds(10));

        vote.Should().Throw<DomainException>();
    }

    [Fact]
    public void Second_vote_of_the_same_player_is_rejected_and_the_first_one_stays()
    {
        var game = CreateGameInVoting();
        game.CastVote(TaskPlayers[0], TaskPlayers[2], PlannedTasksEnd.AddSeconds(10));

        var vote = () => game.CastVote(TaskPlayers[0], TaskPlayers[3], PlannedTasksEnd.AddSeconds(20));

        vote.Should().Throw<DomainException>();
        game.Players.Single(player => player.PlayerId == TaskPlayers[0]).Vote.Should().Be(new TraitorVote(TaskPlayers[2]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Vote_at_the_end_of_the_voting_or_later_is_rejected(int secondsAfterEnd)
    {
        var game = CreateGameInVoting();

        var vote = () => game.CastVote(TaskPlayers[0], TaskPlayers[2], game.VotingEndsAt()!.Value.AddSeconds(secondsAfterEnd));

        vote.Should().Throw<DomainException>();
    }

    [Fact]
    public void Vote_for_a_player_who_declined_the_offer_is_rejected()
    {
        var declinedPlayer = Guid.NewGuid();
        var game = CreateGameWithADeclinedPlayer(declinedPlayer);
        game.StartVotingIfDue(PlannedTasksEnd);

        var vote = () => game.CastVote(TaskPlayers[0], declinedPlayer, PlannedTasksEnd.AddSeconds(10));

        vote.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(3, TraitorGameStatus.Voting)]
    [InlineData(4, TraitorGameStatus.Finished)]
    public void Voting_finishes_early_only_when_everyone_who_plays_has_voted(int voterCount, TraitorGameStatus expected)
    {
        var game = CreateGameWithADeclinedPlayer(Guid.NewGuid());
        game.StartVotingIfDue(PlannedTasksEnd);
        VoteAll(game, TaskPlayers.Take(voterCount), PlannedTasksEnd.AddSeconds(10));

        game.FinishVotingIfDue(PlannedTasksEnd.AddSeconds(10));

        game.Status.Should().Be(expected);
    }

    [Theory]
    [InlineData(-1, TraitorGameStatus.Voting)]
    [InlineData(0, TraitorGameStatus.Finished)]
    public void Voting_without_all_votes_finishes_exactly_at_its_end(int secondsAfterEnd, TraitorGameStatus expected)
    {
        var game = CreateGameInVoting();

        game.FinishVotingIfDue(game.VotingEndsAt()!.Value.AddSeconds(secondsAfterEnd));

        game.Status.Should().Be(expected);
    }

    [Fact]
    public void Second_finish_of_the_voting_changes_nothing()
    {
        var game = CreateGameInVoting();
        VoteAll(game, TaskPlayers, PlannedTasksEnd.AddSeconds(10));
        game.FinishVotingIfDue(PlannedTasksEnd.AddSeconds(10));

        game.FinishVotingIfDue(PlannedTasksEnd.AddHours(5));

        game.Status.Should().Be(TraitorGameStatus.Finished);
        game.VotingStartedAt.Should().Be(PlannedTasksEnd);
        game.LastVotedAt.Should().Be(PlannedTasksEnd.AddSeconds(10));
    }

    [Fact]
    public void Check_of_the_voting_by_a_player_who_declined_the_offer_is_rejected()
    {
        var declinedPlayer = Guid.NewGuid();
        var game = CreateGameWithADeclinedPlayer(declinedPlayer);

        var check = () => game.EnsureIsPlaying(declinedPlayer);

        check.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    public void Game_in_voting_is_active_until_the_voting_ends_even_when_it_is_not_finished_yet(int secondsAfterEnd, bool expected)
    {
        var game = CreateGameInVoting();
        game.RecordPresence(TaskPlayers[1], game.VotingEndsAt()!.Value.AddMinutes(-1));

        var isActive = game.IsActiveFor(TaskPlayers[0], game.VotingEndsAt()!.Value.AddSeconds(secondsAfterEnd));

        isActive.Should().Be(expected);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    public void Game_where_everyone_answered_early_is_active_until_its_voting_would_end_without_any_check(int secondsAfterEnd, bool expected)
    {
        var game = CreateGameInTaskPhase();
        AnswerAllTasks(game, TaskPlayers, DuringTasks);
        game.RecordPresence(TaskPlayers[1], DuringTasks + Settings.VotingDuration - TimeSpan.FromMinutes(1));

        var isActive = game.IsActiveFor(TaskPlayers[0], DuringTasks + Settings.VotingDuration + TimeSpan.FromSeconds(secondsAfterEnd));

        isActive.Should().Be(expected);
    }
}
