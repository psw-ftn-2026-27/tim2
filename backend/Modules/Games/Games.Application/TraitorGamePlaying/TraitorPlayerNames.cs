namespace Games.Application.TraitorGamePlaying;

// A player's name is the part of their email before the @, so a full email never leaves the server.
// Players who share that part get an ordinal number by their ID, for example "ana (1)" and "ana (2)".
// The numbers are given over every player of the offer, so a name does not change when the game starts.
public static class TraitorPlayerNames
{
    private const string UnknownPlayer = "Unknown player";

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
