namespace Exploration.Domain.SurveyAnswers;

public sealed record SurveyResults(
    List<DifficultyVote> DifficultyVotes,
    List<TagVote> TagVotes,
    List<TransportCount> TransportCounts,
    int WithoutTransportCount,
    MostWantedArea? MostWantedArea);
