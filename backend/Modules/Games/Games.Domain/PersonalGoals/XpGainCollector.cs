using Games.Domain.LocationChallengeAttempts;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.QuizAttempts;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.TreasureHuntAttempts;

namespace Games.Domain.PersonalGoals;

public sealed class XpGainCollector
{
    // Every solved round of a location challenge, every solved run and every completed treasure hunt attempt is a gain of
    // its own. A solution that brought 0 XP is not a gain, and a run brings XP only to the players who were in it.
    // A challenge solved in a peak conquest is a social challenge too, but only for a participant who earned its XP.
    public List<XpGain> Collect(
        Guid playerId,
        List<QuizAttempt> quizAttempts,
        List<LocationChallengeAttempt> locationChallengeAttempts,
        List<SocialChallengeRun> socialChallengeRuns,
        List<PeakConquestRegistration> peakConquestRegistrations,
        List<TreasureHuntAttempt> treasureHuntAttempts)
    {
        var quizGains = quizAttempts
            .Where(attempt => attempt.SolvedAt is not null && attempt.EarnedXp > 0)
            .Select(attempt => new XpGain(XpSource.Quiz, attempt.EarnedXp!.Value, attempt.SolvedAt!.Value));
        var locationChallengeGains = locationChallengeAttempts
            .Where(attempt => attempt.SolvedAt is not null && attempt.EarnedXp > 0)
            .Select(attempt => new XpGain(XpSource.LocationChallenge, attempt.EarnedXp!.Value, attempt.SolvedAt!.Value));
        var socialChallengeGains = socialChallengeRuns
            .Where(run => run.Status == SocialChallengeRunStatus.Solved && run.EarnedXp > 0 && run.HasParticipant(playerId))
            .Select(run => new XpGain(XpSource.SocialChallenge, run.EarnedXp!.Value, run.SolvedAt!.Value));
        var peakChallengeGains = peakConquestRegistrations
            .SelectMany(registration => registration.Attempts)
            .SelectMany(attempt => attempt.Participants
                .Where(participant => participant.PlayerId == playerId && participant.EarnedXp > 0)
                .Select(participant => new XpGain(XpSource.SocialChallenge, participant.EarnedXp!.Value, attempt.SolvedAt!.Value)));
        var treasureHuntGains = treasureHuntAttempts
            .Where(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed && attempt.AwardedXp > 0)
            .Select(attempt => new XpGain(XpSource.TreasureHunt, attempt.AwardedXp!.Value, attempt.CompletedAt!.Value));

        return [.. quizGains, .. locationChallengeGains, .. socialChallengeGains, .. peakChallengeGains, .. treasureHuntGains];
    }
}
