using Exploration.Application.Regions;
using Exploration.Application.TourPreferences;
using Exploration.Application.Tours;
using Exploration.Domain.Regions;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.RegionOfferOverview;

// The offer is derived from all tours of the region at once, so the tours are loaded as aggregates for the calculator.
public sealed class RegionOfferOverviewQueries
{
    private readonly IPreferredRegionsRepository _regionsRepository;
    private readonly ITourRepository _tourRepository;
    private readonly ITourPreferenceRepository _preferenceRepository;
    private readonly IPaymentApi _paymentApi;
    private readonly RegionOfferCalculator _offerCalculator;

    public RegionOfferOverviewQueries(
        IPreferredRegionsRepository regionsRepository,
        ITourRepository tourRepository,
        ITourPreferenceRepository preferenceRepository,
        IPaymentApi paymentApi,
        RegionOfferCalculator offerCalculator)
    {
        _regionsRepository = regionsRepository;
        _tourRepository = tourRepository;
        _preferenceRepository = preferenceRepository;
        _paymentApi = paymentApi;
        _offerCalculator = offerCalculator;
    }

    // Another tourist's region is reported as missing, so its existence is not revealed.
    public async Task<RegionOfferDto> GetAsync(Guid touristId, Guid regionId)
    {
        var regions = await _regionsRepository.GetByTouristIdAsync(touristId);
        var area = regions?.FindArea(regionId);
        if (area is null)
        {
            throw new NotFoundException($"Region {regionId} does not exist.");
        }

        var tours = await _tourRepository.GetAllPublishedByFirstKeyPointAsync(area);
        var toursWithHiddenStart = await FindToursWithHiddenStartAsync(touristId, tours);
        var preference = await _preferenceRepository.GetByTouristIdAsync(touristId);

        var offer = _offerCalculator.Calculate(area, tours, toursWithHiddenStart, preference, DateTime.UtcNow);
        return ToDto(offer);
    }

    // Payment is asked only about a tour whose start the tourist sees after a purchase.
    private async Task<List<Tour>> FindToursWithHiddenStartAsync(Guid touristId, List<Tour> tours)
    {
        var toursWithHiddenStart = new List<Tour>();
        foreach (var tour in tours.Where(tour => _offerCalculator.IsStartHiddenBeforePurchase(tour, touristId)))
        {
            if (!await _paymentApi.HasPurchasedAsync(touristId, tour.Id))
            {
                toursWithHiddenStart.Add(tour);
            }
        }
        return toursWithHiddenStart;
    }

    private static RegionOfferDto ToDto(RegionOffer offer)
    {
        return new RegionOfferDto(
            offer.TourCount,
            offer.LowestPrice,
            offer.HighestPrice,
            offer.AverageLengthKm,
            offer.RecentTourCount,
            offer.MatchingTourCount,
            offer.MissingCriteria,
            offer.AverageTimes.Select(time => new AverageTransportTimeDto(time.Transport, time.Minutes)).ToList(),
            offer.NearestTour is null
                ? null
                : new NearestTourDto(offer.NearestTour.TourId, offer.NearestTour.TourName, offer.NearestTour.DistanceKm));
    }
}
