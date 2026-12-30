namespace Exploration.Application.PreferredRegionManagement;

// The location of the first key point is null when that key point is hidden for the tourist.
public sealed record TourInRegionDto(
    Guid Id,
    string Name,
    double? FirstKeyPointLatitude,
    double? FirstKeyPointLongitude);
