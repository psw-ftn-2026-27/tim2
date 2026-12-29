using Exploration.Domain.Tours;

namespace Exploration.Infrastructure.Persistence.TourLocationSearchRecords;

// A plain row read from a location search record, so the analytics are calculated without loading aggregates.
internal sealed record LocationSearchRow(
    double Latitude,
    double Longitude,
    int ResultCount,
    List<TourDifficulty> Difficulties,
    List<string> Tags,
    int? MinPrice,
    int? MaxPrice,
    DateTime SearchedAt);
