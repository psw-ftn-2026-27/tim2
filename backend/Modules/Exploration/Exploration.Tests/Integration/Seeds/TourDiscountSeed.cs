using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// Discounts in the payment schema of the Exploration test database, so that the real IPaymentApi
/// reports a tour on discount. Seeded in the same reseed as <see cref="TourPurchaseSeed"/>, because
/// a second reseed of PaymentDbContext would truncate the other.
/// </summary>
internal static class TourDiscountSeed
{
    public static readonly Discount SecondExplorersActiveMountain;

    static TourDiscountSeed()
    {
        var today = DiscountCalendar.Today();

        SecondExplorersActiveMountain = new(WellKnownUsers.SecondExplorer, [new DiscountedProduct(TourSeed.PublishedExpensiveMountain.Id, TourSeed.PublishedExpensiveMountain.AuthorId)], 25, new DiscountPeriod(today, today.AddDays(3), today));
    }

    public static Discount[] All => [SecondExplorersActiveMountain];
}
