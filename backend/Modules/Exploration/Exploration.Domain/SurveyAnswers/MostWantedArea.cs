using Exploration.Domain.Locations;

namespace Exploration.Domain.SurveyAnswers;

public sealed record MostWantedArea
{
    public const double RadiusInMeters = 2000;

    public Location Center { get; }
    public int AnswerCount { get; }

    public MostWantedArea(Location center, int answerCount)
    {
        Center = center;
        AnswerCount = answerCount;
    }
}
