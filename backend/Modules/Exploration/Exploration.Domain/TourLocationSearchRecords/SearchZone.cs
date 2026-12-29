using Exploration.Domain.Locations;

namespace Exploration.Domain.TourLocationSearchRecords;

// One zone of a fixed grid that starts at (0°, 0°), so the same point always falls into the same zone,
// whatever area it is looked at from. A row is 0.009° of latitude high, about 1 km. The width of a zone
// is 0.009° divided by the cosine of the latitude in the middle of its row, so that it is about 1 km as well.
// Because the Earth is curved, a zone is only approximately 1 km², which is accepted.
public sealed record SearchZone
{
    private const double SizeInDegrees = 0.009;

    public int Row { get; private init; }
    public int Column { get; private init; }

    public SearchZone(int row, int column)
    {
        Row = row;
        Column = column;
    }

    // Every point belongs to exactly one zone (P2).
    public SearchZone(Location point)
    {
        Row = (int)Math.Floor(point.Latitude / SizeInDegrees);
        Column = (int)Math.Floor(point.Longitude / WidthInDegrees(Row));
    }

    public double SouthLatitude => Row * SizeInDegrees;
    public double NorthLatitude => (Row + 1) * SizeInDegrees;
    public double WestLongitude => Column * WidthInDegrees(Row);
    public double EastLongitude => (Column + 1) * WidthInDegrees(Row);

    private static double WidthInDegrees(int row)
    {
        var middleLatitude = (row + 0.5) * SizeInDegrees;
        return SizeInDegrees / Math.Cos(middleLatitude * Math.PI / 180);
    }
}
