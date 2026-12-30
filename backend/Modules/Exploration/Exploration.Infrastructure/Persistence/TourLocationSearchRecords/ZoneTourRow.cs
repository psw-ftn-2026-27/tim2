namespace Exploration.Infrastructure.Persistence.TourLocationSearchRecords;

// A tour created from a zone and published in the period, with the locations of its current key points.
internal sealed record ZoneTourRow(int Row, int Column, DateTime PublishedAt, List<KeyPointLocationRow> KeyPoints);

internal sealed record KeyPointLocationRow(double Latitude, double Longitude);
