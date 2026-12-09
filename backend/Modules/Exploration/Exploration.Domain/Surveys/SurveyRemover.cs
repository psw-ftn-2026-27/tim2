using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Surveys;

public sealed class SurveyRemover
{
    // A tour keeps the survey it was created from, so that survey has to stay.
    public void EnsureCanBeDeleted(Survey survey, List<Tour> toursFromSurvey)
    {
        survey.EnsureCanBeDeleted();
        if (toursFromSurvey.Any(tour => tour.SourceSurveyId == survey.Id))
        {
            throw new DomainException("A tour was created from this survey, so it cannot be deleted.");
        }
    }
}
