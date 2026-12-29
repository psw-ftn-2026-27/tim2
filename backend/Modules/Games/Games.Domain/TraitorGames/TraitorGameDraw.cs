namespace Games.Domain.TraitorGames;

// The random part of a game's start, shuffled by the caller before the answers are known: two independently shuffled
// lists of every player in the offer, and one point per quiz in a shuffled order, each with its questions shuffled.
public sealed record TraitorGameDraw(
    IReadOnlyList<Guid> PlayerOrder,
    IReadOnlyList<Guid> TraitorCandidates,
    IReadOnlyList<TraitorTaskPoint> Points);
