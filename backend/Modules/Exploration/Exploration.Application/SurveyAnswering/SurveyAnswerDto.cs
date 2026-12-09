using Exploration.Domain.Tours;

namespace Exploration.Application.SurveyAnswering;

public sealed record SurveyAnswerDto(
    List<TourDifficulty> Difficulties,
    List<string> Tags,
    double Latitude,
    double Longitude,
    TransportMode? Transport);
