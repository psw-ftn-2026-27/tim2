using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Payment.Application.DiscountStartNotifying;
using Payment.Application.GiftCardExpiryNotifying;
using Payment.Application.PriceAlertNotifying;

namespace Payment.Infrastructure.PeriodicJobs;

// Runs the notifications nobody's request causes. Prices are checked every ten minutes, because a
// discount can be made and start on the same day; gift cards once a day. The first check comes ten
// minutes after the start, once every module has applied its migrations.
internal sealed class PaymentNotificationsJob : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PaymentNotificationsJob> _logger;
    // Forgotten on a restart, which only repeats a check that finds nothing new.
    private DateOnly? _giftCardsCheckedOn;

    public PaymentNotificationsJob(IServiceScopeFactory scopeFactory, ILogger<PaymentNotificationsJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Period);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunChecksAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }
    }

    // What one tick does; internal so that the tests need not wait for the timer.
    internal async Task RunChecksAsync(DateOnly today)
    {
        await RunAsync<PriceAlertNotifyingService>(service => service.NotifyAboutReachedAlertsAsync());
        await RunAsync<DiscountStartNotifyingService>(service => service.NotifyAboutStartedDiscountsAsync());

        if (_giftCardsCheckedOn != today
            && await RunAsync<GiftCardExpiryNotifyingService>(service => service.NotifyAboutExpiringCardsAsync()))
        {
            _giftCardsCheckedOn = today;
        }
    }

    // There is no request to answer with an error, and an exception that leaves the job would stop the
    // whole server, so a failure is logged and the next tick tries again. Answers whether the command succeeded.
    private async Task<bool> RunAsync<TService>(Func<TService, Task> command) where TService : notnull
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            await command(scope.ServiceProvider.GetRequiredService<TService>());
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A periodic check of {Service} failed.", typeof(TService).Name);
            return false;
        }
    }
}
