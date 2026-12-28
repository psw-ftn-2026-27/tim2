using Exploration.Contracts;
using Payment.Application.Discounts;
using Payment.Application.PriceAlerts;
using Payment.Domain.PriceAlerts;
using Shared.Domain.Exceptions;

namespace Payment.Application.PriceAlertManagement;

public sealed class PriceAlertManagementService
{
    private readonly IPriceAlertRepository _alertRepository;
    private readonly IDiscountRepository _discountRepository;
    private readonly PriceAlertLimit _alertLimit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IExplorationApi _explorationApi;

    public PriceAlertManagementService(
        IPriceAlertRepository alertRepository,
        IDiscountRepository discountRepository,
        PriceAlertLimit alertLimit,
        IUnitOfWork unitOfWork,
        IExplorationApi explorationApi)
    {
        _alertRepository = alertRepository;
        _discountRepository = discountRepository;
        _alertLimit = alertLimit;
        _unitOfWork = unitOfWork;
        _explorationApi = explorationApi;
    }

    // Known limitation: the limit is checked against the count read here, so two requests of one
    // user sent at the same moment can both pass it and leave one alert too many.
    public async Task<Guid> CreateAlertAsync(Guid userId, CreatePriceAlertDto dto)
    {
        var tour = await GetPublishedTourAsync(dto.ProductId);
        _alertLimit.EnsureRoomForAnother(await _alertRepository.CountActiveByUserAsync(userId));

        var alert = new PriceAlert(userId, tour.TourId, tour.Name, dto.TargetPrice, await GetPriceTodayAsync(tour));
        _alertRepository.Add(alert);
        await _unitOfWork.SaveChangesAsync();

        return alert.Id;
    }

    public async Task UpdateAlertAsync(Guid userId, Guid alertId, UpdatePriceAlertDto dto)
    {
        var alert = await GetOwnAlertAsync(userId, alertId);
        var tour = await GetPublishedTourAsync(alert.ProductEntityId);
        alert.ChangeTargetPrice(dto.TargetPrice, await GetPriceTodayAsync(tour));

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAlertAsync(Guid userId, Guid alertId)
    {
        var alert = await GetOwnAlertAsync(userId, alertId);

        _alertRepository.Remove(alert);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<PriceAlert> GetOwnAlertAsync(Guid userId, Guid alertId)
    {
        var alert = await _alertRepository.GetByIdAsync(alertId);
        if (alert is null || alert.UserId != userId)
        {
            throw new NotFoundException($"Price alert {alertId} does not exist.");
        }

        return alert;
    }

    private async Task<PublishedTourSummary> GetPublishedTourAsync(Guid tourId)
    {
        var tour = await _explorationApi.GetPublishedTourAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Published tour {tourId} does not exist.");
        }

        return tour;
    }

    private async Task<int> GetPriceTodayAsync(PublishedTourSummary tour)
    {
        var activeDiscounts = await _discountRepository.GetActiveAsync(DiscountCalendar.Today());
        var discount = activeDiscounts.FirstOrDefault(discount => discount.Includes(tour.TourId));

        return discount is null ? tour.Price : discount.Apply(tour.Price);
    }
}
