using Games.Application.HiddenPoints;
using Games.Application.Locations;

namespace Games.Application.TreasureHuntManagement;

public sealed record HuntLocationChallengeDto(
    string Name,
    LocationDto StartLocation,
    List<HiddenPointDto> HiddenPoints);
