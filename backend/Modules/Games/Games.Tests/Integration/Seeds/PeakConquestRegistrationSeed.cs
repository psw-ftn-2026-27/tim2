using Games.Domain.Locations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Shared.Tests;
using Social.Tests.Integration.Seeds;

namespace Games.Tests.Integration.Seeds;

// Every registration is of the photographers' club, which SecondExplorer owns, except the last two. Their club does not
// exist in module Social, as if it had been deleted, so nobody sees them.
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
    }

    public static PeakConquestRegistration[] All =>
    [
        PhotographersForPublished, PhotographersForRetiredWithOneFormerMember, PhotographersForArchived, WithdrawnPhotographersWithOneFormerMember,
        WithdrawnPhotographersWithoutOwner, PhotographersOnSecondChallenge, PhotographersAwaitingCheck, OtherClubAwaitingCheck,
        DeletedClubWithChallengeSolvedInNovember
    ];
}
