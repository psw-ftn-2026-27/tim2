using Shared.Domain;

namespace Exploration.Domain.SurveyAnswers;

public sealed class SurveyAnswer : AggregateRoot
{
    public Guid SurveyId { get; private set; }
    public Guid TouristId { get; private set; }
    public AnswerChoices Choices { get; private set; }

    private SurveyAnswer()
    {
        Choices = null!;
    }

    public SurveyAnswer(Guid surveyId, Guid touristId, AnswerChoices choices)
        : base(Guid.NewGuid())
    {
        SurveyId = surveyId;
        TouristId = touristId;
        Choices = choices;
    }

    public void Change(AnswerChoices choices)
    {
        Choices = choices;
    }
}
