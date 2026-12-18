using Payment.Domain.Wallets;

namespace Payment.Domain.TourPurchaseTokens;

// A refund changes two aggregates, the purchase and the buyer's wallet, so this domain service
// changes them together. The purchase decides first: if it refuses, the wallet stays as it was.
public sealed class PurchaseRefund
{
    public void Refund(TourPurchaseToken token, Wallet wallet, bool isTourStarted, DateTime now)
    {
        token.Refund(isTourStarted, now);
        wallet.Refund(token.TourId, token.Name, token.PaidPrice());
    }
}
