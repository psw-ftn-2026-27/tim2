using FluentAssertions;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.TraitorGames;

public class TraitorGameOrganizerTests
{
    private const double ChallengeLatitude = 45;
    private const double ChallengeLongitude = 19;
    private const int ChallengeRangeInMeters = 100;
    // About 111 m of latitude per 0.001 degree.
    private const double NearbyLatitudeStep = 0.001;
    private const double FarLatitude = 45.01;
    private static readonly Location ChallengePosition = new(ChallengeLatitude, ChallengeLongitude);
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private readonly TraitorGameOrganizer _organizer = new();

    private static SocialChallenge CreateChallenge(bool offersTraitor)
    {
        var challenge = new SocialChallenge(
            "Okupljanje na trgu",
            new TimeOnly(10, 0),
            TimeSpan.FromHours(4),
            4,
            offersTraitor,
            ChallengeRangeInMeters,
            50,
            "Uspeli ste zajedno!",
            ChallengePosition);
        challenge.Publish();
        return challenge;
    }

    private static SocialChallengeRun CreateSolvedRun(SocialChallenge challenge, List<Guid> players)
    {
        var run = new SocialChallengeRun(challenge.Id, players[0], Now.AddMinutes(-10), Now.AddHours(1));
        players.Skip(1).ToList().ForEach(player => run.Join(player, Now.AddMinutes(-5)));
        run.Solve(challenge.Xp, challenge.RequiredParticipants, Now);
        return run;
    }

    private static Quiz CreatePublishedQuiz(double latitude)
    {
        var quiz = new Quiz(
            "Kviz na trgu",
            "Odgovorite na pitanje.",
            20,
            [new Question("Koje godine?", [new AnswerOption("1909", true), new AnswerOption("1850", false)])],
            new QuizLocation(new Location(latitude, ChallengeLongitude), 30));
        quiz.Publish();
        return quiz;
    }

    private static List<Quiz> CreateNearbyQuizzes(int count)
    {
        return Enumerable.Range(1, count).Select(step => CreatePublishedQuiz(ChallengeLatitude + step * NearbyLatitudeStep)).ToList();
    }

    // A draw in the given order, so a test knows who comes first in both player lists.
    private static TraitorGameDraw CreateDraw(List<Guid> players, List<Quiz> quizzes)
    {
        return new TraitorGameDraw(players, players, quizzes.Select(quiz => new TraitorTaskPoint(quiz.Id, [0])).ToList());
    }

    private static List<Guid> CreatePlayers(int count)
    {
        return Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();
    }

    private static TraitorGame CreateOffer(SocialChallenge challenge, List<Guid> players)
    {
        return new TraitorGame(challenge.Id, Guid.NewGuid(), players, TraitorGameSettings.Default, Now);
    }

    [Fact]
    public void Offer_is_not_made_when_the_challenge_does_not_offer_a_traitor_game()
    {
        var challenge = CreateChallenge(false);
        var run = CreateSolvedRun(challenge, CreatePlayers(4));

        var offer = _organizer.Offer(challenge, run, CreateNearbyQuizzes(4), TraitorGameSettings.Default, Now);

        offer.Should().BeNull();
    }

    [Fact]
    public void Offer_is_not_made_with_three_quizzes_around_the_challenge()
    {
        var challenge = CreateChallenge(true);
        var run = CreateSolvedRun(challenge, CreatePlayers(4));

        var offer = _organizer.Offer(challenge, run, CreateNearbyQuizzes(3), TraitorGameSettings.Default, Now);

        offer.Should().BeNull();
    }

    [Fact]
    public void Offer_is_made_with_four_quizzes_around_the_challenge_for_every_player_of_the_run()
    {
        var challenge = CreateChallenge(true);
        var players = CreatePlayers(4);
        var run = CreateSolvedRun(challenge, players);

        var offer = _organizer.Offer(challenge, run, CreateNearbyQuizzes(4), TraitorGameSettings.Default, Now);

        offer.Should().NotBeNull();
        offer!.ChallengeId.Should().Be(challenge.Id);
        offer.RunId.Should().Be(run.Id);
        offer.Players.Select(player => player.PlayerId).Should().BeEquivalentTo(players);
    }

    [Fact]
    public void Quiz_outside_the_neighborhood_is_not_counted()
    {
        var challenge = CreateChallenge(true);
        var run = CreateSolvedRun(challenge, CreatePlayers(4));
        var quizzes = CreateNearbyQuizzes(3);
        quizzes.Add(CreatePublishedQuiz(FarLatitude));

        var offer = _organizer.Offer(challenge, run, quizzes, TraitorGameSettings.Default, Now);

        offer.Should().BeNull();
    }

    [Fact]
    public void Only_published_quizzes_within_the_neighborhood_radius_are_nearby()
    {
        var nearby = CreatePublishedQuiz(ChallengeLatitude + NearbyLatitudeStep);
        var far = CreatePublishedQuiz(FarLatitude);
        var draft = new Quiz(
            "Kviz u nacrtu",
            "Odgovorite na pitanje.",
            20,
            [new Question("Koje godine?", [new AnswerOption("1909", true), new AnswerOption("1850", false)])],
            new QuizLocation(new Location(ChallengeLatitude + NearbyLatitudeStep, ChallengeLongitude), 30));

        var quizzes = _organizer.NearbyQuizzes(ChallengePosition, [nearby, far, draft], TraitorGameSettings.Default);

        quizzes.Should().BeEquivalentTo([nearby]);
    }

    [Fact]
    public void Accepting_from_outside_the_challenge_range_is_rejected()
    {
        var challenge = CreateChallenge(true);
        var players = CreatePlayers(5);
        var game = CreateOffer(challenge, players);

        var accept = () => _organizer.Accept(game, challenge, [], players[0], new Location(FarLatitude, ChallengeLongitude), Now.AddSeconds(10));

        accept.Should().Throw<DomainException>();
    }

    [Fact]
    public void Accepting_while_in_another_active_game_is_rejected()
    {
        var challenge = CreateChallenge(true);
        var players = CreatePlayers(5);
        var game = CreateOffer(challenge, players);
        var otherGame = CreateOffer(challenge, players);
        otherGame.Accept(players[0], Now.AddSeconds(5));

        var accept = () => _organizer.Accept(game, challenge, [otherGame], players[0], ChallengePosition, Now.AddSeconds(10));

        accept.Should().Throw<DomainException>();
    }

    [Fact]
    public void Another_game_whose_active_time_has_passed_does_not_prevent_accepting()
    {
        var challenge = CreateChallenge(true);
        var players = CreatePlayers(5);
        var otherGame = new TraitorGame(challenge.Id, Guid.NewGuid(), players, TraitorGameSettings.Default, Now.AddHours(-2));
        otherGame.Accept(players[0], Now.AddHours(-2).AddSeconds(5));
        var game = CreateOffer(challenge, players);

        _organizer.Accept(game, challenge, [otherGame], players[0], ChallengePosition, Now.AddSeconds(10));

        game.HasAccepted(players[0]).Should().BeTrue();
    }

    [Fact]
    public void Player_who_did_not_accept_is_not_in_the_game_and_cannot_be_the_traitor_even_when_first_in_both_lists()
    {
        var challenge = CreateChallenge(true);
        var players = CreatePlayers(5);
        var game = CreateOffer(challenge, players);
        game.Decline(players[0], Now.AddSeconds(5));
        players.Skip(1).ToList().ForEach(player => game.Accept(player, Now.AddSeconds(10)));
        var quizzes = CreateNearbyQuizzes(4);

        _organizer.StartIfReady(game, challenge, quizzes, CreateDraw(players, quizzes), Now.AddSeconds(20));

        game.Status.Should().Be(TraitorGameStatus.InProgress);
        game.TraitorId.Should().Be(players[1]);
        game.Players.Single(player => player.PlayerId == players[0]).Tasks.Should().BeEmpty();
        game.Players.Where(player => player.PlayerId != players[0]).Should().OnlyContain(player => player.Tasks.Count == 2);
    }

    [Fact]
    public void First_check_within_a_minute_after_the_offer_ends_starts_the_game()
    {
        var challenge = CreateChallenge(true);
        var players = CreatePlayers(5);
        var game = CreateOffer(challenge, players);
        players.Take(4).ToList().ForEach(player => game.Accept(player, Now.AddSeconds(10)));
        var quizzes = CreateNearbyQuizzes(4);

        _organizer.StartIfReady(game, challenge, quizzes, CreateDraw(players, quizzes), game.OfferEndsAt.AddMinutes(1));

        game.Status.Should().Be(TraitorGameStatus.InProgress);
    }

    [Fact]
    public void First_check_more_than_a_minute_after_an_offer_with_four_confirmations_ends_fails_it_as_started_too_late()
    {
        var challenge = CreateChallenge(true);
        var players = CreatePlayers(5);
        var game = CreateOffer(challenge, players);
        players.Take(4).ToList().ForEach(player => game.Accept(player, Now.AddSeconds(10)));
        var quizzes = CreateNearbyQuizzes(4);

        _organizer.StartIfReady(game, challenge, quizzes, CreateDraw(players, quizzes), game.OfferEndsAt.AddMinutes(1).AddSeconds(1));

        game.Status.Should().Be(TraitorGameStatus.Failed);
        game.FailureReason.Should().Be(TraitorGameFailureReason.StartedTooLate);
    }
}
