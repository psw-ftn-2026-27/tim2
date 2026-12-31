using System.Linq.Expressions;
using Exploration.Application.KeyPointAuthoring;
using Exploration.Application.PreferredRegionManagement;
using Exploration.Application.TourAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.Tours;
using Exploration.Contracts;
using Exploration.Domain.Regions;
using Exploration.Domain.SearchZones;
using Exploration.Domain.TourLocationSearchRecords;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Exploration.Infrastructure.Persistence.Tours;

internal sealed class TourReadRepository : ITourReadRepository
{
    // Difficulty is stored as text, so the order is spelled out instead of sorting alphabetically.
    private static readonly Expression<Func<Tour, int>> DifficultyRank =
        tour => tour.Difficulty == TourDifficulty.Easy ? 0 : tour.Difficulty == TourDifficulty.Moderate ? 1 : 2;

    private readonly ExplorationDbContext _dbContext;

    public TourReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Reading the tours with their session counts lives in its own class, next to this one.
    public Task<List<AuthoredTourDto>> GetByAuthorAsync(Guid authorId)
    {
        return AuthoredTourReader.ReadAsync(_dbContext, authorId);
    }

    public async Task<PageResult<TourDto>> GetPublishedAsync(TourSearchDto search, int page, int pageSize)
    {
        var published = TourSearchFilters.ByCriteria(_dbContext.Tours.Where(tour => tour.Status == TourStatus.Published), search);

        var totalCount = await published.CountAsync();
        var items = await ProjectToDtos(Sort(published, search))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<TourDto>(items, totalCount);
    }

    // Only key points visible before purchase count, both for the area (in TourSearchFilters) and for the map marker.
    public async Task<PageResult<LocatedTourDto>> GetPublishedByLocationAsync(SearchArea area, TourSearchDto search, int page, int pageSize)
    {
        var inArea = TourSearchFilters.ByArea(_dbContext.Tours.Where(tour => tour.Status == TourStatus.Published), area);
        var published = TourSearchFilters.ByCriteria(inArea, search);

        var totalCount = await published.CountAsync();
        var sorted = published.OrderByDescending(tour => tour.PublishedAt).ThenBy(tour => tour.Id);
        var items = await ProjectToLocatedDtos(sorted)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<LocatedTourDto>(items, totalCount);
    }

    // Hidden first key points count too, so the caller decides who may see the location.
    public async Task<PageResult<TourFirstKeyPointDto>> GetPublishedByFirstKeyPointAsync(RegionArea area, int page, int pageSize)
    {
        var inArea = TourSearchFilters.ByFirstKeyPoint(_dbContext.Tours.Where(tour => tour.Status == TourStatus.Published), area);

        var totalCount = await inArea.CountAsync();
        var items = await inArea
            .OrderByDescending(tour => tour.PublishedAt)
            .ThenBy(tour => tour.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .SelectMany(
                tour => tour.KeyPoints.Where(keyPoint => keyPoint.Order == 1),
                (tour, keyPoint) => new { Tour = tour, FirstKeyPoint = keyPoint })
            .OrderByDescending(row => row.Tour.PublishedAt)
            .ThenBy(row => row.Tour.Id)
            .Select(row => new TourFirstKeyPointDto(
                row.Tour.Id,
                row.Tour.Name,
                row.Tour.AuthorId,
                row.FirstKeyPoint.IsVisibleBeforePurchase,
                row.FirstKeyPoint.Location.Latitude,
                row.FirstKeyPoint.Location.Longitude))
            .ToListAsync();

        return new PageResult<TourFirstKeyPointDto>(items, totalCount);
    }

    public Task<PublishedTourSummary?> GetPublishedSummaryAsync(Guid id)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == id && tour.Status == TourStatus.Published)
            .Select(tour => new PublishedTourSummary(tour.Id, tour.Name, tour.AuthorId, tour.Price, tour.PublishedAt!.Value))
            .FirstOrDefaultAsync();
    }

    public Task<List<PublishedTourSummary>> GetPublishedSummariesByAuthorAsync(Guid authorId)
    {
        return _dbContext.Tours
            .Where(tour => tour.AuthorId == authorId && tour.Status == TourStatus.Published)
            .OrderBy(tour => tour.Name)
            .Select(tour => new PublishedTourSummary(tour.Id, tour.Name, tour.AuthorId, tour.Price, tour.PublishedAt!.Value))
            .ToListAsync();
    }

    public Task<List<PublishedTourSummary>> GetPublishedSummariesAsync()
    {
        return _dbContext.Tours
            .Where(tour => tour.Status == TourStatus.Published)
            .OrderBy(tour => tour.Name)
            .Select(tour => new PublishedTourSummary(tour.Id, tour.Name, tour.AuthorId, tour.Price, tour.PublishedAt!.Value))
            .ToListAsync();
    }

    // Transport times are stored as JSON, so the shortest one is picked after loading them. They
    // are owned by the tour, and EF tracks them only together with it, hence no tracking.
    public async Task<List<TourDuration>> GetDurationsByAuthorAsync(Guid authorId)
    {
        var tours = await _dbContext.Tours
            .AsNoTracking()
            .Where(tour => tour.AuthorId == authorId)
            .Select(tour => new { tour.Id, tour.TransportTimes })
            .ToListAsync();

        return tours
            .Select(tour => new TourDuration(tour.Id, tour.TransportTimes.Count == 0 ? null : tour.TransportTimes.Min(time => time.Minutes)))
            .ToList();
    }

    // For now the newest tours are featured; reactivating an archived tour keeps its first publishing time.
    public Task<List<FeaturedTourDto>> GetFeaturedAsync(int count)
    {
        return _dbContext.Tours
            .Where(tour => tour.Status == TourStatus.Published)
            .OrderByDescending(tour => tour.PublishedAt)
            .ThenBy(tour => tour.Id)
            .Take(count)
            .Select(tour => new FeaturedTourDto(tour.Name, tour.Description, tour.Price))
            .ToListAsync();
    }

    public Task<TourKeyPointsDto?> GetKeyPointsAsync(Guid tourId, Guid authorId)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => new TourKeyPointsDto(
                tour.Name,
                tour.Status,
                tour.KeyPoints
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => new KeyPointDto(
                        keyPoint.Id,
                        keyPoint.Order,
                        keyPoint.Name,
                        keyPoint.Description,
                        keyPoint.ImageUrl,
                        keyPoint.Location.Latitude,
                        keyPoint.Location.Longitude,
                        keyPoint.Secret,
                        keyPoint.IsVisibleBeforePurchase))
                    .ToList(),
                tour.LengthKm,
                tour.SourceZone == null ? null : ToSourceZoneDto(tour.SourceZone.Row, tour.SourceZone.Column)))
            .FirstOrDefaultAsync();
    }

    // The bounds of a zone are computed by SearchZone and are not stored, so only the row and column are read
    // from the database and the bounds are added after the query.
    private static TourSourceZoneDto ToSourceZoneDto(int row, int column)
    {
        var zone = new SearchZone(row, column);
        return new TourSourceZoneDto(zone.Row, zone.Column, zone.SouthLatitude, zone.NorthLatitude,
            zone.WestLongitude, zone.EastLongitude);
    }

    public Task<TourAccessDto?> GetAccessAsync(Guid tourId)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == tourId)
            .Select(tour => new TourAccessDto(tour.AuthorId, tour.Status))
            .FirstOrDefaultAsync();
    }

    // The query has already decided that the user may open the tour. Hidden key points are read only for
    // its buyer or author, and the secret is left out of the projection, so it is never read for this view.
    public Task<TourDetailsDto?> GetDetailsAsync(Guid tourId, bool isPurchased, bool isOwnTour)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == tourId)
            .Select(tour => new TourDetailsDto(
                tour.Id,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.Price,
                tour.LengthKm,
                tour.RecommendedGroupSize == null
                    ? null
                    : new RecommendedGroupSizeDto(tour.RecommendedGroupSize.Min, tour.RecommendedGroupSize.Max),
                tour.TransportTimes
                    .Select(time => new TransportTimeDto(time.Transport, time.Minutes))
                    .ToList(),
                tour.KeyPoints
                    .Where(keyPoint => isPurchased || isOwnTour || keyPoint.IsVisibleBeforePurchase)
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => new TourDetailsKeyPointDto(
                        keyPoint.Order,
                        keyPoint.Name,
                        keyPoint.Description,
                        keyPoint.ImageUrl,
                        keyPoint.Location.Latitude,
                        keyPoint.Location.Longitude))
                    .ToList(),
                isPurchased,
                isOwnTour,
                null,
                null,
                null))
            .FirstOrDefaultAsync();
    }

    // Difficulty comes first and price decides within the same difficulty; the newest tour wins every remaining tie.
    private static IQueryable<Tour> Sort(IQueryable<Tour> tours, TourSearchDto search)
    {
        var sorted = search.DifficultySort switch
        {
            SortDirection.Ascending => tours.OrderBy(DifficultyRank),
            SortDirection.Descending => tours.OrderByDescending(DifficultyRank),
            _ => tours.OrderBy(tour => 0)
        };
        sorted = search.PriceSort switch
        {
            SortDirection.Ascending => sorted.ThenBy(tour => tour.Price),
            SortDirection.Descending => sorted.ThenByDescending(tour => tour.Price),
            _ => sorted
        };
        return sorted.ThenByDescending(tour => tour.PublishedAt);
    }

    // The marker stands on the first visible key point, even when that point lies outside the search area.
    private static IQueryable<LocatedTourDto> ProjectToLocatedDtos(IQueryable<Tour> tours)
    {
        return tours
            .Select(tour => new LocatedTourDto(
                tour.Id,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.Price,
                tour.KeyPoints
                    .Where(keyPoint => keyPoint.IsVisibleBeforePurchase)
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => keyPoint.Location.Latitude)
                    .First(),
                tour.KeyPoints
                    .Where(keyPoint => keyPoint.IsVisibleBeforePurchase)
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => keyPoint.Location.Longitude)
                    .First(),
                tour.LengthKm,
                null,
                null));
    }

    private static IQueryable<TourDto> ProjectToDtos(IQueryable<Tour> tours)
    {
        return tours
            .Select(tour => new TourDto(
                tour.Id,
                tour.AuthorId,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.Status,
                tour.PublishedAt,
                tour.TransportTimes
                    .Select(time => new TransportTimeDto(time.Transport, time.Minutes))
                    .ToList(),
                tour.RecommendedGroupSize == null
                    ? null
                    : new RecommendedGroupSizeDto(tour.RecommendedGroupSize.Min, tour.RecommendedGroupSize.Max),
                tour.Price,
                tour.ArchivedAt,
                tour.LengthKm,
                null,
                null));
    }
}
