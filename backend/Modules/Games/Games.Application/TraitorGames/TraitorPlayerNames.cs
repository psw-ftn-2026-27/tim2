using Identity.Contracts;

namespace Games.Application.TraitorGames;

// A player's name is the part of their email before the @, so a full email never leaves the server.
// Players who share that part get an ordinal number by their ID, for example "ana (1)" and "ana (2)".
// The numbers are given over every player of the offer, so a name does not change when the game starts.
public static class TraitorPlayerNames
{
    private const string UnknownPlayer = "Unknown player";

    // All players of the offer come from Identity in one call, which allows at most 100 IDs. An offer holds everyone
    // in the solved run, which may be a few more than its social challenge requires (at most 100), so an offer that
    // large is not expected. Identity returns the players in no particular order and leaves out a player who is no
    // longer an explorer, so they are matched by ID and such a player gets no email.
    public static async Task<Dictionary<Guid, string>> GetAsync(IIdentityApi identityApi, List<TraitorGamePlayerDto> players)
    {
        var playerIds = players.Select(player => player.PlayerId).ToList();
        var explorers = await identityApi.GetExplorersByIdsAsync(playerIds);
        var emailsById = explorers.ToDictionary(explorer => explorer.UserId, explorer => explorer.Email);
        var emails = playerIds.ToDictionary(playerId => playerId, playerId => emailsById.GetValueOrDefault(playerId));
        return FromEmails(emails);
    }

    public static Dictionary<Guid, string> FromEmails(IReadOnlyDictionary<Guid, string?> emailsByPlayerId)
    {
        var names = new Dictionary<Guid, string>();
        var playersByShortName = emailsByPlayerId.GroupBy(player => ShortName(player.Value), player => player.Key);
        foreach (var players in playersByShortName)
        {
            var orderedPlayers = players.Order().ToList();
            for (var index = 0; index < orderedPlayers.Count; index++)
            {
                names[orderedPlayers[index]] = orderedPlayers.Count == 1 ? players.Key : $"{players.Key} ({index + 1})";
            }
        }
        return names;
    }

    private static string ShortName(string? email)
    {
        var at = email?.IndexOf('@') ?? -1;
        return at < 1 ? UnknownPlayer : email![..at];
    }
}
