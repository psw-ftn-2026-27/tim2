using Exploration.Domain.Surveys;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Surveys;

public class SurveyRemoverTests
{
    private readonly SurveyRemover _remover = new();

    private static Survey CreateClosedSurvey()
    {
        var survey = new Survey(WellKnownUsers.Explorer, "Želje za sledeću turu", "Koje mesto biste voleli da obiđete?");
        survey.Publish();
        survey.Close();
        return survey;
    }

    [Fact]
    public void Survey_a_tour_was_created_from_cannot_be_deleted()
    {
        var survey = CreateClosedSurvey();
        List<Tour> toursFromSurvey = [new Tour(WellKnownUsers.Explorer, "Istorija tvrđave", "Opis ture.", TourDifficulty.Easy, ["tvrđava"], survey.Id)];

        var deletion = () => _remover.EnsureCanBeDeleted(survey, toursFromSurvey);

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Closed_survey_without_tours_can_be_deleted()
    {
        var survey = CreateClosedSurvey();

        var deletion = () => _remover.EnsureCanBeDeleted(survey, []);

        deletion.Should().NotThrow();
    }
}
