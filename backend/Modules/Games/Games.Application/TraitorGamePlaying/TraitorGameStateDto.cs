namespace Games.Application.TraitorGamePlaying;

// The game as the read repository finds it for one player who is in it: only that player's role and tasks,
// and every player of the offer, so the queries can number equal names the same way as in the offer.
public sealed record TraitorGameStateDto(
    Guid GameId,
    bool IsTraitor,
    DateTime TasksEndAt,
    List<TraitorGamePlayerDto> Players,
    List<TraitorTaskDto> Tasks);
