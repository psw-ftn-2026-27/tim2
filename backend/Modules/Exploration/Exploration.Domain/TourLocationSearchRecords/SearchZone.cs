using Exploration.Domain.Locations;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourLocationSearchRecords;

// One zone of a fixed grid that starts at (0°, 0°), so the same point always falls into the same zone,
// whatever area it is looked at from. A row is 0.009° of latitude high, about 1 km. The width of a zone
// is 0.009° divided by the cosine of the latitude in the middle of its row, so that it is about 1 km as well.
// Because the Earth is curved, a zone is only approximately 1 km², which is accepted.
public sealed record SearchZone
{
    private const double SizeInDegrees = 0.009;
    // The rows whose middle lies between the poles: 90° / 0.009° = 10000 rows on each side of the equator.
    private const int MinRow = -10000;
    private const int MaxRow = 9999;

    public int Row { get; private init; }
    public int Column { get; private init; }

    // A zone outside the grid, beyond a pole or beyond the 180° meridian, does not exist.
    public SearchZone(int row, int column)
    {
        if (row < MinRow || row > MaxRow)
        {
            throw new DomainException("A search zone requires a row between the poles.");
        }
        if (column < MinColumn(row) || column > MaxColumn(row))
        {
            throw new DomainException("A search zone requires a column between -180° and 180° of longitude.");
        }

        Row = row;
        Column = column;
    }

    // Every point belongs to exactly one zone (P2).
    public SearchZone(Location point)
    {
        // A point exactly on a pole or on the 180° meridian, or one that rounding pushes past it,
        // belongs to the nearest zone of the grid.
        Row = Math.Clamp((int)Math.Floor(point.Latitude / SizeInDegrees), MinRow, MaxRow);
        Column = Math.Clamp((int)Math.Floor(point.Longitude / WidthInDegrees(Row)), MinColumn(Row), MaxColumn(Row));
    }

    public double SouthLatitude => Row * SizeInDegrees;
    public double NorthLatitude => (Row + 1) * SizeInDegrees;
    public double WestLongitude => Column * WidthInDegrees(Row);
    public double EastLongitude => (Column + 1) * WidthInDegrees(Row);

    private static int MinColumn(int row) => (int)Math.Floor(-180 / WidthInDegrees(row));

    // The last column whose western border is still west of the 180° meridian.
    private static int MaxColumn(int row) => (int)Math.Ceiling(180 / WidthInDegrees(row)) - 1;

    private static double WidthInDegrees(int row)
    {
        var middleLatitude = (row + 0.5) * SizeInDegrees;
        return SizeInDegrees / Math.Cos(middleLatitude * Math.PI / 180);
    }
}
