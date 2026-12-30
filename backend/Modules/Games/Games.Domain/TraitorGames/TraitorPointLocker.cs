using Games.Domain.Locations;
using Games.Domain.Quizzes;

namespace Games.Domain.TraitorGames;

// The rule that spans the game, the quiz and the positions of all players: who is in range of the point when the
// traitor locks it and when the lock starts. A player without a saved position is not in range, and for the others their
// last saved position counts, since Positions does not keep when it was set. The game records only those who are still
// playing.
public sealed class TraitorPointLocker
{
    // positions holds the saved position of the players of the game, empty for a player without one.
    public void Lock(TraitorGame game, Quiz quiz, IReadOnlyDictionary<Guid, Location?> positions, Guid playerId, DateTime now)
    {
        game.LockPoint(playerId, quiz.Id, PlayersInRange(quiz, positions), now);
    }

    public void RecordStart(TraitorGame game, Quiz quiz, IReadOnlyDictionary<Guid, Location?> positions, DateTime now)
    {
        game.RecordPlayersAtLockStart(quiz.Id, PlayersInRange(quiz, positions), now);
    }

    private static List<Guid> PlayersInRange(Quiz quiz, IReadOnlyDictionary<Guid, Location?> positions)
    {
        return positions
            .Where(position => position.Value is not null
                && quiz.IsWithinRange(position.Value.Latitude, position.Value.Longitude))
            .Select(position => position.Key)
            .ToList();
    }
}
