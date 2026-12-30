using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Payment.Tests.Integration;

public class DiscountLastDayTests : BaseIntegrationTest
{
    private static readonly DateOnly StartsOn = DiscountCalendar.Today().AddDays(100);
    private readonly ITestOutputHelper _output;

    public DiscountLastDayTests(PaymentApiFactory factory, ITestOutputHelper output) : base(factory)
    {
        _output = output;
    }

    // The database filter repeats the rule of Discount.Status, so both must agree on every day of the period.
    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public async Task Active_discounts_from_the_database_follow_the_same_rule_as_the_discount_status(int daysFromStart, bool isActive)
    {
        var discount = new Discount(WellKnownUsers.Explorer, [new DiscountedProduct(Guid.NewGuid(), WellKnownUsers.Explorer)], 20,
            new DiscountPeriod(StartsOn, StartsOn.AddDays(3), StartsOn));
        using (var context = Factory.CreateContext<PaymentDbContext>())
        {
            context.Add(discount);
            await context.SaveChangesAsync();
        }
        var day = StartsOn.AddDays(daysFromStart);

        using var scope = Factory.Services.CreateScope();
        var active = await scope.ServiceProvider.GetRequiredService<IDiscountRepository>().GetActiveAsync(day);

        (discount.Status(day) == DiscountStatus.Active).Should().Be(isActive);
        active.Any(found => found.Id == discount.Id).Should().Be(isActive);
    }

    // Shows what a buyer sees in the cart on the last day of a discount.
    [Fact]
    public async Task Probe_cart_on_the_last_day_of_a_discount()
    {
        var today = DiscountCalendar.Today();
        var tour = ProductSeed.ModeratelyPricedFortress;
        using (var context = Factory.CreateContext<PaymentDbContext>())
        {
            context.Add(new Discount(tour.OwnerId, [new DiscountedProduct(tour.EntityId, tour.OwnerId)], 20,
                new DiscountPeriod(today.AddDays(-3), today, today.AddDays(-3))));
            await context.SaveChangesAsync();
        }

        var cart = await Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer").GetFromJsonAsync<JsonElement>("/api/payment/shopping/cart");

        _output.WriteLine($"CART {cart}");
    }
}
