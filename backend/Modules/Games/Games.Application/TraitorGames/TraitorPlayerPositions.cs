using Games.Domain.Locations;
using Games.Domain.TraitorGames;
using Positions.Contracts;

namespace Games.Application.TraitorGames;

// The saved position of every player of the game, empty for a player without one.
public static class TraitorPlayerPositions
{
    // Positions returns one user at a time. A game has few players and the traitor at most a few locks, so they are
    // asked one after another.
    public static async Task<Dictionary<Guid, Location?>> GetAsync(IPositionsApi positionsApi, TraitorGame game)
    {
        var positions = new Dictionary<Guid, Location?>();
        foreach (var player in game.Players)
        {
            var position = await positionsApi.GetPositionAsync(player.PlayerId);
            positions[player.PlayerId] = position is null ? null : new Location(position.Latitude, position.Longitude);
        }
        return positions;
    }
}
