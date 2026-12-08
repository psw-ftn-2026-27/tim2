using Payment.Infrastructure.Persistence;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

/// <summary>
/// Lets another module's integration tests put the Payment seeds into the payment schema,
/// so that a Payment endpoint called from those tests finds the seeded wallets. The seeds
/// and the context stay internal; only this entry point is public. Notifications.Tests uses
/// it to buy a gift card and observe the notification it leaves.
/// </summary>
public static class PaymentReseed
{
    public static void Apply(ExplorerApiFactory factory)
    {
        factory.Reseed<PaymentDbContext>(PaymentSeed.All);
    }
}
