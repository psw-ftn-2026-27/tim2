using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Shared.Tests;
using Social.Tests.Integration.Seeds;

namespace Games.Tests.Integration.Seeds;

// Every registration is of the photographers' club, which SecondExplorer owns.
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

    static PeakConquestRegistrationSeed()
    {
        // FourthExplorer is not in the club any more, which leaves two of the three participants the conquest needs.
        WithdrawnPhotographersWithOneFormerMember = new(
            PeakConquestSeed.PublishedWithWithdrawnPhotographers.Id,
            SocialReseed.PhotographersClubId,
            [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer],
            RegisteredAt.AddDays(3));
        WithdrawnPhotographersWithOneFormerMember.Withdraw(PeakConquestStatus.Published, PeakConquestStatus.Published);

        // The owner was not chosen here. The club withdrew it before it registered again as PhotographersForPublished.
        WithdrawnPhotographersWithoutOwner = new(
            PeakConquestSeed.PublishedWithRegisteredPhotographers.Id,
            SocialReseed.PhotographersClubId,
            [WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer],
            RegisteredAt.AddDays(-1));
        WithdrawnPhotographersWithoutOwner.Withdraw(PeakConquestStatus.Published, PeakConquestStatus.Published);
    }

    public static PeakConquestRegistration[] All =>
    [
        PhotographersForPublished, PhotographersForRetiredWithOneFormerMember, PhotographersForArchived, WithdrawnPhotographersWithOneFormerMember,
        WithdrawnPhotographersWithoutOwner
    ];
}
