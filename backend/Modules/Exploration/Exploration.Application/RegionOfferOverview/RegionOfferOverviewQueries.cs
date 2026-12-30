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
        var region = regions?.Regions.FirstOrDefault(region => region.Id == regionId);
        if (region is null)
        {
            throw new NotFoundException($"Region {regionId} does not exist.");
        }

        var tours = await _tourRepository.GetAllPublishedByFirstKeyPointAsync(region.Area);
        var toursWithHiddenStart = await FindToursWithHiddenStartAsync(touristId, tours);
        var preference = await _preferenceRepository.GetByTouristIdAsync(touristId);

        var offer = _offerCalculator.Calculate(region.Area, tours, toursWithHiddenStart, preference, DateTime.UtcNow);
        return ToDto(offer);
    }

    // Payment is asked only about someone else's tour with a hidden first key point.
    private async Task<List<Tour>> FindToursWithHiddenStartAsync(Guid touristId, List<Tour> tours)
    {
        var hiddenBeforePurchase = tours.Where(tour => tour.AuthorId != touristId
            && tour.KeyPoints.Any(keyPoint => keyPoint.Order == 1 && !keyPoint.IsVisibleBeforePurchase));

        var toursWithHiddenStart = new List<Tour>();
        foreach (var tour in hiddenBeforePurchase)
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
