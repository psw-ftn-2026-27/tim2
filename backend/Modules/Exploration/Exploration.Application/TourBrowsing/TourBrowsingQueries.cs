using Exploration.Application.Tours;
using Exploration.Domain.Locations;
using Exploration.Domain.TourLocationSearchRecords;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourBrowsing;

public sealed class TourBrowsingQueries
{
    private const int FeaturedTourCount = 3;

    private readonly ITourReadRepository _tourReadRepository;
    private readonly IPaymentApi _paymentApi;

    public TourBrowsingQueries(ITourReadRepository tourReadRepository, IPaymentApi paymentApi)
    {
        _tourReadRepository = tourReadRepository;
        _paymentApi = paymentApi;
    }

    public async Task<PageResult<TourDto>> GetPublishedAsync(TourSearchDto search, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var tours = await _tourReadRepository.GetPublishedAsync(search, page, pageSize);
        var discounts = await GetDiscountsAsync(tours.Items.Select(tour => new ProductPrice(tour.Id, tour.Price)));
        var items = tours.Items
            .Select(tour => discounts.TryGetValue(tour.Id, out var discount)
                ? tour with { DiscountPercent = discount.Percent, DiscountedPrice = discount.DiscountedPrice }
                : tour)
            .ToList();

        return new PageResult<TourDto>(items, tours.TotalCount);
    }

    public async Task<PageResult<LocatedTourDto>> GetPublishedByLocationAsync(TourLocationSearchDto search, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var area = new SearchArea(new Location(search.Latitude, search.Longitude), search.RadiusKm);
        var criteria = new TourSearchDto(search.Name, search.Difficulties, search.Tags, search.TransportModes, search.MinPrice, search.MaxPrice, search.MinLengthKm, search.MaxLengthKm);

        var tours = await _tourReadRepository.GetPublishedByLocationAsync(area, criteria, page, pageSize);
        var discounts = await GetDiscountsAsync(tours.Items.Select(tour => new ProductPrice(tour.Id, tour.Price)));
        var items = tours.Items
            .Select(tour => discounts.TryGetValue(tour.Id, out var discount)
                ? tour with { DiscountPercent = discount.Percent, DiscountedPrice = discount.DiscountedPrice }
                : tour)
            .ToList();

        return new PageResult<LocatedTourDto>(items, tours.TotalCount);
    }

    public Task<List<FeaturedTourDto>> GetFeaturedAsync()
    {
        return _tourReadRepository.GetFeaturedAsync(FeaturedTourCount);
    }

    // A draft is never open. The author opens their published tour without asking Payment; everyone else
    // opens a published tour, and an archived one only after purchasing it.
    public async Task<TourDetailsDto> GetTourDetailsAsync(Guid tourId, Guid userId)
    {
        var access = await _tourReadRepository.GetAccessAsync(tourId);
        if (access is null || access.Status == TourStatus.Draft)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var isOwnTour = access.AuthorId == userId;
        var isPurchased = false;
        if (!isOwnTour || access.Status != TourStatus.Published)
        {
            isPurchased = await _paymentApi.HasPurchasedAsync(userId, tourId);
        }

        if (access.Status == TourStatus.Archived && !isPurchased)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var details = await _tourReadRepository.GetDetailsAsync(tourId, isPurchased, isOwnTour);
        if (details is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var discounts = await GetDiscountsAsync([new ProductPrice(details.Id, details.Price)]);
        return discounts.TryGetValue(details.Id, out var discount)
            ? details with { DiscountPercent = discount.Percent, DiscountedPrice = discount.DiscountedPrice }
            : details;
    }

    // Payment knows which tours are on discount today and what they cost after it; one call covers a
    // whole page, and the result is keyed by tour so each DTO finds its own discount.
    private async Task<Dictionary<Guid, ProductDiscount>> GetDiscountsAsync(IEnumerable<ProductPrice> tours)
    {
        var discounts = await _paymentApi.GetActiveDiscountsAsync(tours.ToList());

        return discounts.ToDictionary(discount => discount.ProductId);
    }
}
