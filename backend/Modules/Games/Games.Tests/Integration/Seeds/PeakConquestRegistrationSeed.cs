using Games.Domain.Locations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Shared.Tests;
using Social.Tests.Integration.Seeds;

namespace Games.Tests.Integration.Seeds;

// Every registration is of the photographers' club, which SecondExplorer owns, except those named after the sailors' club,
// which ThirdExplorer owns, and after another or a deleted club. The clubs of these last two do not exist in module Social,
// as if they had been deleted, so nobody sees them.
internal static class PeakConquestRegistrationSeed
{
    private static readonly DateTime RegisteredAt = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    public static readonly PeakConquestRegistration PhotographersForPublished = new(
        PeakConquestSeed.PublishedWithRegisteredPhotographers.Id,
        SocialReseed.PhotographersClubId,
        [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer],
        RegisteredAt);

    // FourthExplorer is not in the club any more, which leaves two of the three participants the conquest needs.
    public static readonly PeakConquestRegistration PhotographersForRetiredWithOneFormerMember = new(
        PeakConquestSeed.RetiredWithRegisteredPhotographers.Id,
        SocialReseed.PhotographersClubId,
        [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer],
        RegisteredAt.AddDays(1));

    public static readonly PeakConquestRegistration PhotographersForArchived = new(
        PeakConquestSeed.ArchivedWithRegisteredPhotographers.Id,
        SocialReseed.PhotographersClubId,
        [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer],
        RegisteredAt.AddDays(2));

    public static readonly PeakConquestRegistration WithdrawnPhotographersWithOneFormerMember;
    public static readonly PeakConquestRegistration WithdrawnPhotographersWithoutOwner;
    public static readonly PeakConquestRegistration PhotographersOnSecondChallenge;
    public static readonly PeakConquestRegistration PhotographersAwaitingCheck;
    public static readonly PeakConquestRegistration OtherClubAwaitingCheck;
    public static readonly PeakConquestRegistration DeletedClubWithChallengeSolvedInNovember;
    public static readonly PeakConquestRegistration SailorsCompletedPublished;
    public static readonly PeakConquestRegistration SailorsCompletedRetired;
    public static readonly PeakConquestRegistration PhotographersCompletedRetired;
    public static readonly PeakConquestRegistration SailorsCompletedArchived;

    static PeakConquestRegistrationSeed()
    {
        // FourthExplorer is not in the club any more, which leaves two of the three participants the conquest needs.
        WithdrawnPhotographersWithOneFormerMember = new(
            PeakConquestSeed.PublishedWithWithdrawnPhotographers.Id,
            SocialReseed.PhotographersClubId,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer],
            RegisteredAt.AddDays(3));
        WithdrawnPhotographersWithOneFormerMember.Withdraw(PeakConquestStatus.Published, PeakConquestStatus.Published, 0);

        // The owner was not chosen here. The club withdrew it before it registered again as PhotographersForPublished.
        WithdrawnPhotographersWithoutOwner = new(
            PeakConquestSeed.PublishedWithRegisteredPhotographers.Id,
            SocialReseed.PhotographersClubId,
            [WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer],
            RegisteredAt.AddDays(-1));
        WithdrawnPhotographersWithoutOwner.Withdraw(PeakConquestStatus.Published, PeakConquestStatus.Published, 0);

        var solver = new PeakChallengeSolver();
        var now = DateTime.UtcNow;
        var synagogue = new Location(45.2559, 19.8413);
        var photographers = new ClubRoster(
            SocialReseed.PhotographersClubId,
            WellKnownUsers.SecondExplorer,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer]);

        // Explorer and SecondExplorer solved the first challenge without ThirdExplorer. SecondExplorer has joined the second
        // one; that player's last check lies an hour ahead, so the 20 s rule does not remove them while the tests run.
        var openNow = PeakConquestSeed.PublishedOpenNow;
        PhotographersOnSecondChallenge = new(
            openNow.Id,
            SocialReseed.PhotographersClubId,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer],
            RegisteredAt.AddDays(4));
        solver.Join(openNow, PhotographersOnSecondChallenge, openNow.Challenges[0].Id, photographers, WellKnownUsers.Explorer, synagogue, now.AddMinutes(-30));
        solver.Join(openNow, PhotographersOnSecondChallenge, openNow.Challenges[0].Id, photographers, WellKnownUsers.SecondExplorer, synagogue, now.AddMinutes(-30));
        solver.Check(openNow, PhotographersOnSecondChallenge, openNow.Challenges[0].Id, photographers, [], WellKnownUsers.Explorer, synagogue, now.AddMinutes(-30));
        solver.Join(openNow, PhotographersOnSecondChallenge, openNow.Challenges[1].Id, photographers, WellKnownUsers.SecondExplorer, synagogue, now.AddHours(1));

        // The next check of ThirdExplorer solves the first challenge. Explorer's last check lies an hour ahead, as above.
        var forTwoClubs = PeakConquestSeed.PublishedOpenNowForTwoClubs;
        PhotographersAwaitingCheck = new(
            forTwoClubs.Id,
            SocialReseed.PhotographersClubId,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer],
            RegisteredAt.AddDays(5));
        solver.Join(forTwoClubs, PhotographersAwaitingCheck, forTwoClubs.Challenges[0].Id, photographers, WellKnownUsers.Explorer, synagogue, now.AddHours(1));
        solver.Join(forTwoClubs, PhotographersAwaitingCheck, forTwoClubs.Challenges[0].Id, photographers, WellKnownUsers.ThirdExplorer, synagogue, now);

        // ThirdExplorer is at the same challenge with this club too.
        var otherClub = new ClubRoster(Guid.NewGuid(), WellKnownUsers.FourthExplorer, [WellKnownUsers.FourthExplorer, WellKnownUsers.ThirdExplorer]);
        OtherClubAwaitingCheck = new(
            forTwoClubs.Id,
            otherClub.ClubId,
            [WellKnownUsers.FourthExplorer, WellKnownUsers.ThirdExplorer],
            RegisteredAt.AddDays(5));
        solver.Join(forTwoClubs, OtherClubAwaitingCheck, forTwoClubs.Challenges[0].Id, otherClub, WellKnownUsers.FourthExplorer, synagogue, now.AddHours(1));
        solver.Join(forTwoClubs, OtherClubAwaitingCheck, forTwoClubs.Challenges[0].Id, otherClub, WellKnownUsers.ThirdExplorer, synagogue, now);

        // Solved by the XP history player and SeventhExplorer at 9:30 in Belgrade.
        var solvedInNovember = PeakConquestSeed.RetiredWithChallengeSolvedInNovember;
        var solvedAt = new DateTime(2026, 11, 22, 8, 30, 0, DateTimeKind.Utc);
        var startLocation = solvedInNovember.Challenges[0].Content.Location!;
        var deletedClub = new ClubRoster(Guid.NewGuid(), WellKnownUsers.FourthExplorer, [WellKnownUsers.FourthExplorer, WellKnownUsers.SeventhExplorer]);
        DeletedClubWithChallengeSolvedInNovember = new(
            solvedInNovember.Id,
            deletedClub.ClubId,
            [WellKnownUsers.FourthExplorer, WellKnownUsers.SeventhExplorer],
            new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc));
        solver.Join(solvedInNovember, DeletedClubWithChallengeSolvedInNovember, solvedInNovember.Challenges[0].Id, deletedClub, WellKnownUsers.FourthExplorer, startLocation, solvedAt);
        solver.Join(solvedInNovember, DeletedClubWithChallengeSolvedInNovember, solvedInNovember.Challenges[0].Id, deletedClub, WellKnownUsers.SeventhExplorer, startLocation, solvedAt);
        solver.Check(solvedInNovember, DeletedClubWithChallengeSolvedInNovember, solvedInNovember.Challenges[0].Id, deletedClub, [], WellKnownUsers.FourthExplorer, startLocation, solvedAt);

        // The conquests completed below have the same time windows. The first challenge is solved at 9:30 in Belgrade, the
        // second at 11:30 and the third at 13:30.
        var sailors = new ClubRoster(SocialReseed.SailorsClubId, WellKnownUsers.ThirdExplorer, [WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer]);
        var firstSolvedAt = new DateTime(2026, 12, 12, 8, 30, 0, DateTimeKind.Utc);

        var publishedCompleted = PeakConquestSeed.PublishedCompletedBySailors;
        SailorsCompletedPublished = new(
            publishedCompleted.Id,
            SocialReseed.SailorsClubId,
            [WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer],
            RegisteredAt);
        solver.Join(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[0].Id, sailors, WellKnownUsers.ThirdExplorer, publishedCompleted.Challenges[0].Content.Location!, firstSolvedAt);
        solver.Join(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[0].Id, sailors, WellKnownUsers.SecondExplorer, publishedCompleted.Challenges[0].Content.Location!, firstSolvedAt);
        solver.Check(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[0].Id, sailors, [], WellKnownUsers.ThirdExplorer, publishedCompleted.Challenges[0].Content.Location!, firstSolvedAt);
        solver.Join(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[1].Id, sailors, WellKnownUsers.ThirdExplorer, publishedCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddHours(2));
        solver.Join(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[1].Id, sailors, WellKnownUsers.SecondExplorer, publishedCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddHours(2));
        solver.Check(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[1].Id, sailors, [], WellKnownUsers.ThirdExplorer, publishedCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddHours(2));
        solver.Join(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[2].Id, sailors, WellKnownUsers.ThirdExplorer, publishedCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddHours(4));
        solver.Join(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[2].Id, sailors, WellKnownUsers.SecondExplorer, publishedCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddHours(4));
        solver.Check(publishedCompleted, SailorsCompletedPublished, publishedCompleted.Challenges[2].Id, sailors, [], WellKnownUsers.ThirdExplorer, publishedCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddHours(4));

        var retiredCompleted = PeakConquestSeed.RetiredCompletedBySailorsAndPhotographers;
        SailorsCompletedRetired = new(
            retiredCompleted.Id,
            SocialReseed.SailorsClubId,
            [WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer],
            RegisteredAt.AddDays(1));
        solver.Join(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[0].Id, sailors, WellKnownUsers.ThirdExplorer, retiredCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(1));
        solver.Join(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[0].Id, sailors, WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(1));
        solver.Check(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[0].Id, sailors, [], WellKnownUsers.ThirdExplorer, retiredCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(1));
        solver.Join(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[1].Id, sailors, WellKnownUsers.ThirdExplorer, retiredCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(1).AddHours(2));
        solver.Join(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[1].Id, sailors, WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(1).AddHours(2));
        solver.Check(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[1].Id, sailors, [], WellKnownUsers.ThirdExplorer, retiredCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(1).AddHours(2));
        solver.Join(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[2].Id, sailors, WellKnownUsers.ThirdExplorer, retiredCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(1).AddHours(4));
        solver.Join(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[2].Id, sailors, WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(1).AddHours(4));
        solver.Check(retiredCompleted, SailorsCompletedRetired, retiredCompleted.Challenges[2].Id, sailors, [], WellKnownUsers.ThirdExplorer, retiredCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(1).AddHours(4));

        // SecondExplorer already got the XP of these challenges with the sailors.
        PhotographersCompletedRetired = new(
            retiredCompleted.Id,
            SocialReseed.PhotographersClubId,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer],
            RegisteredAt.AddDays(2));
        solver.Join(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[0].Id, photographers, WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(2));
        solver.Join(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[0].Id, photographers, WellKnownUsers.Explorer, retiredCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(2));
        solver.Check(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[0].Id, photographers, [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer], WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(2));
        solver.Join(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[1].Id, photographers, WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(2).AddHours(2));
        solver.Join(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[1].Id, photographers, WellKnownUsers.Explorer, retiredCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(2).AddHours(2));
        solver.Check(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[1].Id, photographers, [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer], WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(2).AddHours(2));
        solver.Join(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[2].Id, photographers, WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(2).AddHours(4));
        solver.Join(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[2].Id, photographers, WellKnownUsers.Explorer, retiredCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(2).AddHours(4));
        solver.Check(retiredCompleted, PhotographersCompletedRetired, retiredCompleted.Challenges[2].Id, photographers, [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer], WellKnownUsers.SecondExplorer, retiredCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(2).AddHours(4));

        // Archived only after the club completed it, because nobody can solve the challenges of an archived conquest.
        var archivedCompleted = PeakConquestSeed.ArchivedCompletedBySailors;
        SailorsCompletedArchived = new(
            archivedCompleted.Id,
            SocialReseed.SailorsClubId,
            [WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer],
            RegisteredAt.AddDays(3));
        solver.Join(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[0].Id, sailors, WellKnownUsers.ThirdExplorer, archivedCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(3));
        solver.Join(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[0].Id, sailors, WellKnownUsers.SecondExplorer, archivedCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(3));
        solver.Check(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[0].Id, sailors, [], WellKnownUsers.ThirdExplorer, archivedCompleted.Challenges[0].Content.Location!, firstSolvedAt.AddDays(3));
        solver.Join(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[1].Id, sailors, WellKnownUsers.ThirdExplorer, archivedCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(3).AddHours(2));
        solver.Join(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[1].Id, sailors, WellKnownUsers.SecondExplorer, archivedCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(3).AddHours(2));
        solver.Check(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[1].Id, sailors, [], WellKnownUsers.ThirdExplorer, archivedCompleted.Challenges[1].Content.Location!, firstSolvedAt.AddDays(3).AddHours(2));
        solver.Join(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[2].Id, sailors, WellKnownUsers.ThirdExplorer, archivedCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(3).AddHours(4));
        solver.Join(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[2].Id, sailors, WellKnownUsers.SecondExplorer, archivedCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(3).AddHours(4));
        solver.Check(archivedCompleted, SailorsCompletedArchived, archivedCompleted.Challenges[2].Id, sailors, [], WellKnownUsers.ThirdExplorer, archivedCompleted.Challenges[2].Content.Location!, firstSolvedAt.AddDays(3).AddHours(4));
        archivedCompleted.Archive();
    }

    public static PeakConquestRegistration[] All =>
    [
        PhotographersForPublished, PhotographersForRetiredWithOneFormerMember, PhotographersForArchived, WithdrawnPhotographersWithOneFormerMember,
        WithdrawnPhotographersWithoutOwner, PhotographersOnSecondChallenge, PhotographersAwaitingCheck, OtherClubAwaitingCheck,
        DeletedClubWithChallengeSolvedInNovember, SailorsCompletedPublished, SailorsCompletedRetired, PhotographersCompletedRetired,
        SailorsCompletedArchived
    ];
}
