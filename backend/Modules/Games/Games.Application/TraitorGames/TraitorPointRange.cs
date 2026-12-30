using Games.Application.QuizLocations;
using Games.Domain.Locations;

namespace Games.Application.TraitorGames;

public static class TraitorPointRange
{
    // How much closer the player must come to a point of the game, rounded up so that 0 means within its range. Empty
    // without a saved position or without the quiz of the point.
    public static int? MetersToRange(Location? playerLocation, QuizLocationDto? quizLocation)
    {
        if (playerLocation is null || quizLocation is null)
        {
            return null;
        }

        var distance = playerLocation.DistanceInMetersTo(new Location(quizLocation.Latitude, quizLocation.Longitude));
        return (int)Math.Ceiling(Math.Max(0, distance - quizLocation.RangeInMeters));
    }
}
