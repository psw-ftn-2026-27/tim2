using Games.Application.Locations;

namespace Games.Application.TreasureHuntSolving;

// SearchRadiusInMeters stays null until the player activates the challenge; the search area is centered on StartLocation.
// The discovered numbers count from 1, in the order of the step's photos.
public sealed record ActiveLocationChallengeDto(
    int Index,
    LocationDto StartLocation,
    int? SearchRadiusInMeters,
    List<int> DiscoveredPointNumbers);
