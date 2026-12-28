using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.TraitorGames;

// The rules of a Traitor game that need the social challenge, its run, the quizzes or the player's other games.
// The random order of the players, the traitor, the points and the questions comes from the caller: playerOrder and
// traitorCandidates are two independently shuffled lists of every player in the offer, points holds one point per
// quiz in a shuffled order, each with its questions shuffled. Only after the answers are known, the players who
// accepted are kept: the first list gives the order of the tasks and the first one left in the second list is the
// traitor, so the tasks do not give the traitor away.
public sealed class TraitorGameOrganizer
{
    private const int MinimumNearbyQuizzes = 4;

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
        if (playerIds.Count < TraitorGame.MinimumPlayers || NearbyQuizIds(challenge, quizzes, settings).Count < MinimumNearbyQuizzes)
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
        IReadOnlyList<Guid> playerOrder,
        IReadOnlyList<Guid> traitorCandidates,
        IReadOnlyList<Quiz> quizzes,
        IReadOnlyList<TraitorTaskPoint> points,
        DateTime now)
    {
        if (!challenge.IsWithinRange(position))
        {
            throw new DomainException("You are outside the social challenge range. Come closer to accept the offer.");
        }
        if (otherGames.Any(otherGame => otherGame.IsActiveAt(now)))
        {
            throw new DomainException("You are already in another Traitor game.");
        }

        game.Accept(playerId, now);
        StartOrFail(game, challenge, playerOrder, traitorCandidates, quizzes, points, now);
    }

    public void Decline(
        TraitorGame game,
        SocialChallenge challenge,
        Guid playerId,
        IReadOnlyList<Guid> playerOrder,
        IReadOnlyList<Guid> traitorCandidates,
        IReadOnlyList<Quiz> quizzes,
        IReadOnlyList<TraitorTaskPoint> points,
        DateTime now)
    {
        game.Decline(playerId, now);
        StartOrFail(game, challenge, playerOrder, traitorCandidates, quizzes, points, now);
    }

    public void Check(
        TraitorGame game,
        SocialChallenge challenge,
        Guid playerId,
        IReadOnlyList<Guid> playerOrder,
        IReadOnlyList<Guid> traitorCandidates,
        IReadOnlyList<Quiz> quizzes,
        IReadOnlyList<TraitorTaskPoint> points,
        DateTime now)
    {
        if (!game.HasPlayer(playerId))
        {
            throw new DomainException("You are not in this Traitor game offer.");
        }

        StartOrFail(game, challenge, playerOrder, traitorCandidates, quizzes, points, now);
    }

    // The quizzes around the challenge are counted again at the start; the game fails when fewer than four are left.
    private static void StartOrFail(
        TraitorGame game,
        SocialChallenge challenge,
        IReadOnlyList<Guid> playerOrder,
        IReadOnlyList<Guid> traitorCandidates,
        IReadOnlyList<Quiz> quizzes,
        IReadOnlyList<TraitorTaskPoint> points,
        DateTime now)
    {
        game.FailIfCannotStart(now);
        if (!game.IsReadyToStart(now))
        {
            return;
        }

        var order = playerOrder.Where(game.HasAccepted).ToList();
        var traitorId = traitorCandidates.FirstOrDefault(game.HasAccepted);
        var nearbyQuizIds = NearbyQuizIds(challenge, quizzes, game.Settings);
        var nearbyPoints = points.Where(point => nearbyQuizIds.Contains(point.QuizId)).ToList();
        game.Start(order, traitorId, nearbyPoints, now);
    }

    // Published quizzes with a location within the neighborhood radius of the challenge's location.
    private static HashSet<Guid> NearbyQuizIds(SocialChallenge challenge, IReadOnlyList<Quiz> quizzes, TraitorGameSettings settings)
    {
        if (challenge.Location is null)
        {
            return [];
        }

        return quizzes
            .Where(quiz => quiz.Status == QuizStatus.Published
                && quiz.Location is not null
                && challenge.Location.DistanceInMetersTo(quiz.Location.Location) <= settings.NeighborhoodRadiusInMeters)
            .Select(quiz => quiz.Id)
            .ToHashSet();
    }
}
