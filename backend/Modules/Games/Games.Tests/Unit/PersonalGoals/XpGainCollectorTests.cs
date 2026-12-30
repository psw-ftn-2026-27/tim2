using FluentAssertions;
using Games.Domain.HiddenPoints;
using Games.Domain.LocationChallengeAttempts;
using Games.Domain.Locations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Domain.PersonalGoals;
using Games.Domain.QuizAttempts;
using Games.Domain.SocialChallengeContents;
using Games.Domain.SocialChallengeRuns;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Xunit;

namespace Games.Tests.Unit.PersonalGoals;

public class XpGainCollectorTests
{
    private static readonly Guid PlayerId = Guid.NewGuid();
    private static readonly DateTime StartedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    // One thousandth of a degree of latitude is about 111 m, so the hidden point is about 100 m north of its start.
    private static readonly Location HuntStart = new(45.2550, 19.8600);
    private static readonly Location HuntPoint = new(45.2559, 19.8600);

    private static readonly List<HuntLocationChallenge> HuntLocationChallenges =
    [
        new("Jedini izazov", new HiddenPointLayout(HuntStart, [new HiddenPoint("/uploads/jedina.jpg", HuntPoint)]))
    ];

    private readonly XpGainCollector _collector = new();

    private static QuizAttempt CreateSolvedQuizAttempt(bool isCorrect, DateTime solvedAt)
    {
        var attempt = new QuizAttempt(Guid.NewGuid(), PlayerId, 1, StartedAt);
        attempt.RecordAnswer(new QuizAnswer(0, isCorrect, solvedAt), 40);
        return attempt;
    }

    private static LocationChallengeAttempt CreateSolvedLocationChallengeAttempt(int xp, DateTime solvedAt)
    {
        var attempt = new LocationChallengeAttempt(Guid.NewGuid(), PlayerId, 1, 50, StartedAt);
        attempt.RecordDiscovery([1], 1, xp, solvedAt);
        return attempt;
    }

    private static SocialChallengeRun CreateSolvedRun(Guid firstPlayerId, DateTime solvedAt)
    {
        var run = new SocialChallengeRun(Guid.NewGuid(), firstPlayerId, StartedAt, StartedAt.AddDays(1));
        run.Solve(80, 1, solvedAt);
        return run;
    }

    private static TreasureHuntAttempt CreateTreasureHuntAttemptAfterSolvedQuiz()
    {
        var attempt = new TreasureHuntAttempt(Guid.NewGuid(), PlayerId, StartedAt);
        attempt.AnswerQuizQuestion(0, true, 1, StartedAt.AddMinutes(1));
        return attempt;
    }

    private static TreasureHuntAttempt CreateCompletedTreasureHuntAttempt(DateTime completedAt)
    {
        var attempt = CreateTreasureHuntAttemptAfterSolvedQuiz();
        attempt.ActivateLocationChallenge(HuntLocationChallenges, HuntStart, 20, StartedAt.AddMinutes(10));
        attempt.DiscoverPoints(HuntLocationChallenges, HuntPoint, 200, completedAt);
        return attempt;
    }

    [Fact]
    public void Every_solution_that_brought_xp_is_a_gain_with_the_source_of_its_challenge()
    {
        var quizAttempt = CreateSolvedQuizAttempt(true, StartedAt.AddHours(1));
        var firstRound = CreateSolvedLocationChallengeAttempt(110, StartedAt.AddHours(2));
        var secondRound = CreateSolvedLocationChallengeAttempt(110, StartedAt.AddHours(3));
        var run = CreateSolvedRun(PlayerId, StartedAt.AddHours(4));
        var treasureHuntAttempt = CreateCompletedTreasureHuntAttempt(StartedAt.AddHours(5));

        var gains = _collector.Collect(PlayerId, [quizAttempt], [firstRound, secondRound], [run], [], [treasureHuntAttempt]);

        gains.Should().BeEquivalentTo(new List<XpGain>
        {
            new(XpSource.Quiz, quizAttempt.EarnedXp!.Value, quizAttempt.SolvedAt!.Value),
            new(XpSource.LocationChallenge, firstRound.EarnedXp!.Value, firstRound.SolvedAt!.Value),
            new(XpSource.LocationChallenge, secondRound.EarnedXp!.Value, secondRound.SolvedAt!.Value),
            new(XpSource.SocialChallenge, run.EarnedXp!.Value, run.SolvedAt!.Value),
            new(XpSource.TreasureHunt, treasureHuntAttempt.AwardedXp!.Value, treasureHuntAttempt.CompletedAt!.Value)
        });
    }

    // The player and a teammate solve the first challenge of a conquest; awardedPlayerIds already had its XP.
    private static PeakConquestRegistration CreateRegistrationWithSolvedChallenge(int xp, IReadOnlyList<Guid> awardedPlayerIds, DateTime solvedAt)
    {
        var conquest = new PeakConquest("Vrhovi Tare", "Uspon u tri etape.", PeakConquestDifficulty.Easy, StartedAt);
        var content = new SocialChallengeContent("Uspon", new TimeOnly(8, 0), TimeSpan.FromHours(10), 2, 100, xp, "Bravo!", HuntStart);
        conquest.AddChallenge(content, StartedAt);
        conquest.AddChallenge(content with { }, StartedAt);
        conquest.AddChallenge(content with { }, StartedAt);
        conquest.Publish(StartedAt);
        var teammateId = Guid.NewGuid();
        var roster = new ClubRoster(Guid.NewGuid(), PlayerId, [PlayerId, teammateId]);
        var registration = new PeakConquestRegistration(conquest.Id, roster.ClubId, [PlayerId, teammateId], StartedAt);
        var solver = new PeakChallengeSolver();
        var challengeId = conquest.Challenges[0].Id;
        solver.Join(conquest, registration, challengeId, roster, PlayerId, HuntStart, solvedAt);
        solver.Join(conquest, registration, challengeId, roster, teammateId, HuntStart, solvedAt);
        solver.Check(conquest, registration, challengeId, roster, awardedPlayerIds, PlayerId, HuntStart, solvedAt);
        return registration;
    }

    [Fact]
    public void Challenge_solved_in_a_peak_conquest_is_a_gain_only_for_a_player_who_earned_its_xp()
    {
        var solvedAt = StartedAt.AddHours(1);
        var earned = CreateRegistrationWithSolvedChallenge(55, [], solvedAt);
        var alreadyAwarded = CreateRegistrationWithSolvedChallenge(70, [PlayerId], solvedAt);

        var gains = _collector.Collect(PlayerId, [], [], [], [earned, alreadyAwarded], []);

        gains.Should().Equal(new XpGain(XpSource.SocialChallenge, 55, solvedAt));
    }

    [Fact]
    public void Solutions_with_zero_xp_runs_without_the_player_and_unfinished_treasure_hunts_are_not_gains()
    {
        var quizWithoutXp = CreateSolvedQuizAttempt(false, StartedAt.AddHours(1));
        var locationChallengeWithoutXp = CreateSolvedLocationChallengeAttempt(0, StartedAt.AddHours(2));
        var runWithoutPlayer = CreateSolvedRun(Guid.NewGuid(), StartedAt.AddHours(3));
        var unfinishedTreasureHunt = CreateTreasureHuntAttemptAfterSolvedQuiz();

        var gains = _collector.Collect(PlayerId, [quizWithoutXp], [locationChallengeWithoutXp], [runWithoutPlayer], [], [unfinishedTreasureHunt]);

        gains.Should().BeEmpty();
    }
}
