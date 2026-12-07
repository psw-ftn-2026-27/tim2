using Games.Domain.Locations;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

public sealed class TreasureHuntSolver
{
    // The player's attempts are all attempts of this treasure hunt, so the expired one is marked before the checks.
    public TreasureHuntAttempt Start(TreasureHunt treasureHunt, List<TreasureHuntAttempt> playerAttempts, Location position, Guid playerId, DateTime now)
    {
        playerAttempts.ForEach(attempt => attempt.AbandonIfExpired(now));
        treasureHunt.EnsureCanBeStartedFrom(position);
        if (playerAttempts.Any(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed))
        {
            throw new DomainException("You have already completed this treasure hunt.");
        }
        if (playerAttempts.Any(attempt => attempt.IsInProgress(now)))
        {
            throw new DomainException("You already have an attempt of this treasure hunt in progress.");
        }

        return new TreasureHuntAttempt(treasureHunt.Id, playerId, now);
    }

    // The treasure hunt state is not checked by the three methods below, so an attempt can be finished after the hunt is retired.
    public void AnswerQuestion(TreasureHunt treasureHunt, TreasureHuntAttempt attempt, int questionIndex, int optionIndex, DateTime now)
    {
        var questions = treasureHunt.Quiz.Questions.Items;
        if (questionIndex < 0 || questionIndex >= questions.Count)
        {
            throw new DomainException("The quiz has no question with this number.");
        }
        var options = questions[questionIndex].Options;
        if (optionIndex < 0 || optionIndex >= options.Count)
        {
            throw new DomainException("The question has no answer option with this number.");
        }

        attempt.AnswerQuizQuestion(questionIndex, options[optionIndex].IsCorrect, questions.Count, now);
    }

    // The extra radius is chosen by the caller, so the activation stays deterministic and testable.
    public void ActivateLocationChallenge(TreasureHunt treasureHunt, TreasureHuntAttempt attempt, Location position, int extraRadiusInMeters, DateTime now)
    {
        attempt.ActivateLocationChallenge(treasureHunt.LocationChallenges, position, extraRadiusInMeters, now);
    }

    public void SubmitPosition(TreasureHunt treasureHunt, TreasureHuntAttempt attempt, Location position, DateTime now)
    {
        attempt.DiscoverPoints(treasureHunt.LocationChallenges, position, treasureHunt.Xp, now);
    }
}
