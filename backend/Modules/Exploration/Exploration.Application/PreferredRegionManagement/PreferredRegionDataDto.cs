namespace Exploration.Application.PreferredRegionManagement;

public sealed record PreferredRegionDataDto(
    string Name,
    double Latitude,
    double Longitude,
    double RadiusKm);
