namespace Exploration.Application.SurveyResults;

public sealed record MostWantedAreaDto(
    double Latitude,
    double Longitude,
    double RadiusInMeters,
    int AnswerCount);
