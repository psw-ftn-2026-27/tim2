namespace Exploration.Application.PreferredRegionManagement;

public sealed record PreferredRegionDto(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    double RadiusKm);
