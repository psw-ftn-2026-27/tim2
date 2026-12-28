using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Payment.Application.GiftCardExpiryNotifying;
using Payment.Infrastructure.PeriodicJobs;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.PeriodicJobs;

public class PaymentNotificationsJobTests : BaseIntegrationTest
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    public PaymentNotificationsJobTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task One_run_covers_price_alerts_discounts_and_gift_cards()
    {
        var job = CreateJob(Factory.Services);

        await job.RunChecksAsync(Today);

        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.PriceAlerts.Single(alert => alert.Id == PriceAlertSeed.FifthExplorerReachedMountain.Id).TriggeredAt.Should().NotBeNull();
        assertContext.Discounts.Single(discount => discount.Id == DiscountSeed.SecondExplorerActiveSynagogue.Id).StartNoticeSentAt.Should().NotBeNull();
        assertContext.GiftCards.Single(giftCard => giftCard.Id == GiftCardSeed.SecondExplorerToFifthExplorerExpiringSoon.Id).ExpiryNoticeSentAt.Should().NotBeNull();
    }

    // The first check of the day fails, because its service cannot be created.
    [Fact]
    public async Task Gift_cards_are_checked_again_on_the_same_day_after_a_check_that_failed()
    {
        var attempts = 0;
        using var scope = Factory.Services.CreateScope();
        using var services = new ServiceCollection()
            .AddScoped(_ => ++attempts == 1
                ? throw new InvalidOperationException()
                : scope.ServiceProvider.GetRequiredService<GiftCardExpiryNotifyingService>())
            .BuildServiceProvider();
        var job = CreateJob(services);
        await job.RunChecksAsync(Today);

        await job.RunChecksAsync(Today);

        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.GiftCards.Single(giftCard => giftCard.Id == GiftCardSeed.SecondExplorerToFifthExplorerExpiringSoon.Id).ExpiryNoticeSentAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    public async Task Gift_cards_checked_successfully_are_checked_again_only_on_the_next_day(int daysLater, int expectedChecks)
    {
        var checks = 0;
        using var scope = Factory.Services.CreateScope();
        using var services = new ServiceCollection()
            .AddScoped(_ =>
            {
                checks++;
                return scope.ServiceProvider.GetRequiredService<GiftCardExpiryNotifyingService>();
            })
            .BuildServiceProvider();
        var job = CreateJob(services);
        await job.RunChecksAsync(Today);

        await job.RunChecksAsync(Today.AddDays(daysLater));

        checks.Should().Be(expectedChecks);
    }

    private static PaymentNotificationsJob CreateJob(IServiceProvider services)
    {
        return new PaymentNotificationsJob(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<PaymentNotificationsJob>.Instance);
    }
}
