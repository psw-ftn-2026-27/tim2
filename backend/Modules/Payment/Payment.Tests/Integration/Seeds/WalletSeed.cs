using Exploration.Tests.Integration.Seeds;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class WalletSeed
{
    public static readonly Guid WealthyBuyer = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    public static readonly Guid BuyerOfArchivedTour = Guid.Parse("00000000-0000-0000-0000-0000000000a2");

    public static readonly Wallet ExplorersFundedWallet;
    public static readonly Wallet WealthyBuyersWalletWithKalemegdanAndSkadarlijaPurchasesAndGalleryRefund;
    public static readonly Wallet BuyerOfArchivedToursWalletWithAvalaPurchase;
    public static readonly Wallet ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund;

    static WalletSeed()
    {
        ExplorersFundedWallet = new(WellKnownUsers.Explorer);
        ExplorersFundedWallet.Deposit(WellKnownUsers.Administrator, 100);
        ExplorersFundedWallet.Deposit(WellKnownUsers.Administrator, 50);
        ExplorersFundedWallet.Deposit(WellKnownUsers.Administrator, 20);
        ExplorersFundedWallet.Deposit(WellKnownUsers.Administrator, 30);
        ExplorersFundedWallet.CancelDeposit(ExplorersFundedWallet.Transactions[3].Id, WellKnownUsers.Administrator, DateTime.UtcNow);

        WealthyBuyersWalletWithKalemegdanAndSkadarlijaPurchasesAndGalleryRefund = new(WealthyBuyer);
        WealthyBuyersWalletWithKalemegdanAndSkadarlijaPurchasesAndGalleryRefund.Deposit(WellKnownUsers.Administrator, 5000);
        WealthyBuyersWalletWithKalemegdanAndSkadarlijaPurchasesAndGalleryRefund.Purchase([
            new OrderItem(TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Name, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Price),
            new OrderItem(TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Name, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Price)], null);
        WealthyBuyersWalletWithKalemegdanAndSkadarlijaPurchasesAndGalleryRefund.Purchase([
            new OrderItem(TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, TourSeed.PublishedCheapGallery.Price)], null);
        WealthyBuyersWalletWithKalemegdanAndSkadarlijaPurchasesAndGalleryRefund.Refund(TourSeed.PublishedCheapGallery.Id, TourSeed.PublishedCheapGallery.Name, TourSeed.PublishedCheapGallery.Price);

        BuyerOfArchivedToursWalletWithAvalaPurchase = new(BuyerOfArchivedTour);
        BuyerOfArchivedToursWalletWithAvalaPurchase.Deposit(WellKnownUsers.Administrator, 5000);
        BuyerOfArchivedToursWalletWithAvalaPurchase.Purchase([
            new OrderItem(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Name, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Price)], null);

        ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund = new(WellKnownUsers.ThirdExplorer);
        ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund.Deposit(WellKnownUsers.Administrator, 5000);
        ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund.Purchase([
            new OrderItem(TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Name, TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Price)], null);
        ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund.Purchase([
            new OrderItem(TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.Name, TourSeed.PublishedExpensiveMountain.Price)], null);
        // Paid partly with the gift card the second explorer sent; the card itself stays valid in its
        // seed, because the gift card tests need a valid card of the third explorer.
        ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund.Purchase([
            new OrderItem(TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Name, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Price)],
            null, GiftCardSeed.SecondExplorerToThirdExplorer.Id, GiftCardSeed.SecondExplorerToThirdExplorer.Amount);
        ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund.Refund(TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.Name, TourSeed.PublishedExpensiveMountain.Price);
    }

    public static Wallet[] All => [ExplorersFundedWallet, WealthyBuyersWalletWithKalemegdanAndSkadarlijaPurchasesAndGalleryRefund, BuyerOfArchivedToursWalletWithAvalaPurchase, ThirdExplorersWalletWithKalemegdanAndSkadarlijaPurchasesAndMountainRefund];
}
