using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlerts;
using Payment.Domain.PriceHistories;
using Shared.Domain.Exceptions;

namespace Payment.Application.PriceHistoryViewing;

public sealed class PriceHistoryViewingQueries
{
    private readonly IPriceAlertRepository _alertRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly IExplorationApi _explorationApi;

    public PriceHistoryViewingQueries(
        IPriceAlertRepository alertRepository,
        IDiscountRepository discountRepository,
        IExplorationApi explorationApi)
    {
        _alertRepository = alertRepository;
        _discountRepository = discountRepository;
        _explorationApi = explorationApi;
    }

    public async Task<PriceHistoryDto> GetHistoryOfAlertAsync(Guid userId, Guid alertId)
    {
        var alert = await _alertRepository.GetByIdAsync(alertId);
        if (alert is null || alert.UserId != userId)
        {
            throw new NotFoundException($"Price alert {alertId} does not exist.");
        }

        var tour = await _explorationApi.GetPublishedTourAsync(alert.ProductEntityId);
        if (tour is null)
        {
            throw new NotFoundException($"Published tour {alert.ProductEntityId} does not exist.");
        }

        var discounts = await _discountRepository.GetByProductAsync(tour.TourId);
        var history = new PriceHistory(tour.Price, DateOnly.FromDateTime(tour.PublishedAt), discounts, DiscountCalendar.Today());

        return new PriceHistoryDto(
            alert.TargetPrice,
            history.Days.Select(day => new DailyPriceDto(day.Day, day.Price)).ToList(),
            history.DiscountedPeriods.Select(period => new DiscountedDaysDto(period.From, period.To, period.Percent)).ToList());
    }
}
