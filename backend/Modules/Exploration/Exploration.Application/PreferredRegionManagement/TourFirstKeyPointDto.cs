namespace Exploration.Application.PreferredRegionManagement;

// What the query needs to decide whether the tourist may see the location of the first key point.
// It always carries the location, so it never leaves the server; the tourist gets a TourInRegionDto.
public sealed record TourFirstKeyPointDto(
    Guid TourId,
    string TourName,
    Guid AuthorId,
    bool IsVisibleBeforePurchase,
    double Latitude,
    double Longitude);
