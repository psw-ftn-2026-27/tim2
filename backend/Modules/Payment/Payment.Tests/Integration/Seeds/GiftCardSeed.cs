using Payment.Domain.GiftCards;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class GiftCardSeed
{
    public static readonly GiftCard ExplorerToSecondExplorer;
    public static readonly GiftCard SecondExplorerToExplorer;
    public static readonly GiftCard SecondExplorerToThirdExplorer;
    public static readonly GiftCard SecondExplorerToExplorerUsed;
    public static readonly GiftCard SecondExplorerToExplorerExpired;
    public static readonly GiftCard SecondExplorerToWealthyBuyer;

    // Expires in ten days, and its recipient has not been told yet.
    public static readonly GiftCard SecondExplorerToFifthExplorerExpiringSoon;

    // Would expire in ten days too, but was used, so there is nothing to tell its recipient.
    public static readonly GiftCard SecondExplorerToExplorerUsedBeforeExpiringSoon;

    static GiftCardSeed()
    {
        ExplorerToSecondExplorer = new(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Za tvoju sledecu turu", DateTime.UtcNow);
        SecondExplorerToExplorer = new(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 20, "Hvala za savet", DateTime.UtcNow);
        SecondExplorerToThirdExplorer = new(WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, 30, "Srecan rodjendan", DateTime.UtcNow);

        SecondExplorerToExplorerUsed = new(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 40, "Za muzej", DateTime.UtcNow);
        SecondExplorerToExplorerUsed.Use(WellKnownUsers.Explorer, DateTime.UtcNow);

        SecondExplorerToExplorerExpired = new(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 60, "Stari poklon", DateTime.UtcNow.AddYears(-4));

        SecondExplorerToWealthyBuyer = new(WellKnownUsers.SecondExplorer, WalletSeed.WealthyBuyer, 300, "Za tvrdjavu", DateTime.UtcNow);

        SecondExplorerToFifthExplorerExpiringSoon = new(WellKnownUsers.SecondExplorer, WellKnownUsers.FifthExplorer, 70, "Iskoristi na vreme", DateTime.UtcNow.AddYears(-GiftCard.ValidityInYears).AddDays(10));

        SecondExplorerToExplorerUsedBeforeExpiringSoon = new(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 80, "Za pozoriste", DateTime.UtcNow.AddYears(-GiftCard.ValidityInYears).AddDays(10));
        SecondExplorerToExplorerUsedBeforeExpiringSoon.Use(WellKnownUsers.Explorer, DateTime.UtcNow);
    }

    public static GiftCard[] All => [ExplorerToSecondExplorer, SecondExplorerToExplorer, SecondExplorerToThirdExplorer, SecondExplorerToExplorerUsed, SecondExplorerToExplorerExpired, SecondExplorerToWealthyBuyer, SecondExplorerToFifthExplorerExpiringSoon, SecondExplorerToExplorerUsedBeforeExpiringSoon];
}
