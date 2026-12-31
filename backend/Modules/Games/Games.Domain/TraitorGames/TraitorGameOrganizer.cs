using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// The rules of a Traitor game that need the social challenge, its run, the quizzes or the player's other games.
// A command first records the player's answer or check, and then asks StartIfReady to start or fail the game.
public sealed class TraitorGameOrganizer
{
    // Returns the offer, or null when the challenge does not offer a game or there are too few quizzes around it.
    // A missing offer is not an error, so the solved run and its XP do not depend on it.
    public TraitorGame? Offer(
        SocialChallenge challenge,
        SocialChallengeRun run,
        IReadOnlyList<Quiz> quizzes,
        TraitorGameSettings settings,
        DateTime now)
    {
        if (!challenge.OffersTraitor || run.Status != SocialChallengeRunStatus.Solved)
        {
            return null;
        }
        var playerIds = run.Participants.Select(participant => participant.PlayerId).ToList();
        if (playerIds.Count < TraitorGame.MinimumPlayers || NearbyQuizIds(challenge, quizzes, settings).Count < TraitorGame.MinimumPoints)
        {
            return null;
        }

        return new TraitorGame(challenge.Id, run.Id, playerIds, settings, now);
    }

    public void Accept(
        TraitorGame game,
        SocialChallenge challenge,
        IReadOnlyList<TraitorGame> otherGames,
        Guid playerId,
        Location position,
        DateTime now)
    {
        if (!challenge.IsWithinRange(position))
        {
            throw new DomainException("You are outside the social challenge range. Come closer to accept the offer.");
        }
        if (otherGames.Any(otherGame => otherGame.IsActiveFor(playerId, now)))
        {
            throw new DomainException("You are already in another Traitor game.");
        }

        game.Accept(playerId, now);
    }

    // Only after the answers are known, the players who accepted are kept from the draw: its player order gives the
    // order of the tasks and the first one left among its traitor candidates is the traitor, so the tasks do not give
    // the traitor away. The quizzes around the challenge are counted again here; the game fails when fewer than four are left.
    public void StartIfReady(TraitorGame game, SocialChallenge challenge, IReadOnlyList<Quiz> quizzes, TraitorGameDraw draw, DateTime now)
    {
        game.FailIfCannotStart(now);
        if (!game.IsReadyToStart(now))
        {
            return;
        }

        var order = draw.PlayerOrder.Where(game.HasAccepted).ToList();
        var traitorId = draw.TraitorCandidates.FirstOrDefault(game.HasAccepted);
        var nearbyQuizIds = NearbyQuizIds(challenge, quizzes, game.Settings);
        var nearbyPoints = draw.Points.Where(point => nearbyQuizIds.Contains(point.QuizId)).ToList();
        game.Start(order, traitorId, nearbyPoints, now);
    }

    // Published quizzes with a location within the neighborhood radius of the given center. The offer, the start of a
    // game and the administrator's preview on the challenge form all count the quizzes through this one method.
    public IReadOnlyList<Quiz> NearbyQuizzes(Location center, IReadOnlyList<Quiz> quizzes, TraitorGameSettings settings)
    {
        return quizzes
            .Where(quiz => quiz.Status == QuizStatus.Published
                && quiz.Location is not null
                && center.DistanceInMetersTo(quiz.Location.Location) <= settings.NeighborhoodRadiusInMeters)
            .ToList();
    }

    private HashSet<Guid> NearbyQuizIds(SocialChallenge challenge, IReadOnlyList<Quiz> quizzes, TraitorGameSettings settings)
    {
        if (challenge.Location is null)
        {
            return [];
        }

        return NearbyQuizzes(challenge.Location, quizzes, settings).Select(quiz => quiz.Id).ToHashSet();
    }
}
