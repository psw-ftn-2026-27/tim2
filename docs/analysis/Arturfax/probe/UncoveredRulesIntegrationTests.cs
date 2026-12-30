using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration;

public class UncoveredRulesIntegrationTests : BaseIntegrationTest
{
    public UncoveredRulesIntegrationTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task M37_Discount_still_applies_on_its_last_day()
    {
        var today = DiscountCalendar.Today();
        var discount = new Discount(WellKnownUsers.Explorer, [new DiscountedProduct(Guid.NewGuid(), WellKnownUsers.Explorer)], 20,
            new DiscountPeriod(today.AddDays(-3), today, today.AddDays(-3)));
        using (var context = Factory.CreateContext<PaymentDbContext>())
        {
            context.Add(discount);
            await context.SaveChangesAsync();
        }

        using var scope = Factory.Services.CreateScope();
        var active = await scope.ServiceProvider.GetRequiredService<IDiscountRepository>().GetActiveAsync(today);

        active.Should().Contain(found => found.Id == discount.Id);
    }

    [Fact]
    public async Task M50_Explorer_does_not_see_a_new_total_for_an_expired_coupon()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/payment/shopping/cart/coupons/{CouponSeed.SecondExplorerExpiredAllToursCoupon.Code}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
