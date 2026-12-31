using Exploration.Application.Regions;
using Exploration.Application.Tours;
using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.PreferredRegionManagement;

public sealed class PreferredRegionManagementQueries
{
    private readonly IPreferredRegionsReadRepository _regionsReadRepository;
    private readonly ITourReadRepository _tourReadRepository;
    private readonly IPaymentApi _paymentApi;

    public PreferredRegionManagementQueries(IPreferredRegionsReadRepository regionsReadRepository,
        ITourReadRepository tourReadRepository, IPaymentApi paymentApi)
    {
        _regionsReadRepository = regionsReadRepository;
        _tourReadRepository = tourReadRepository;
        _paymentApi = paymentApi;
    }

    public Task<List<PreferredRegionDto>> GetMineAsync(Guid touristId)
    {
        return _regionsReadRepository.GetByTouristIdAsync(touristId);
    }

    public async Task<PageResult<TourInRegionDto>> GetToursInRegionAsync(Guid touristId, Guid regionId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var region = await _regionsReadRepository.GetRegionAsync(touristId, regionId);
        if (region is null)
        {
            throw new NotFoundException($"Region {regionId} does not exist.");
        }

        var area = new RegionArea(new Location(region.Latitude, region.Longitude), region.RadiusKm);
        var tours = await _tourReadRepository.GetPublishedByFirstKeyPointAsync(area, page, pageSize);
        var items = new List<TourInRegionDto>();
        foreach (var tour in tours.Items)
        {
            var canSeeLocation = await CanSeeLocationAsync(touristId, tour);
            items.Add(new TourInRegionDto(
                tour.TourId,
                tour.TourName,
                canSeeLocation ? tour.Latitude : null,
                canSeeLocation ? tour.Longitude : null));
        }

        return new PageResult<TourInRegionDto>(items, tours.TotalCount);
    }

    // Payment is asked only about someone else's tour with a hidden first key point. The rule is the one in
    // Tour.IsStartHiddenFrom, repeated here because the page is projected without loading the tours.
    private async Task<bool> CanSeeLocationAsync(Guid touristId, TourFirstKeyPointDto tour)
    {
        return tour.IsVisibleBeforePurchase
            || tour.AuthorId == touristId
            || await _paymentApi.HasPurchasedAsync(touristId, tour.TourId);
    }
}
