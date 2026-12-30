using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Surveys;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Surveys;

public class SurveyTests
{
    private static Survey CreateDraftSurvey()
    {
        return new Survey(WellKnownUsers.Explorer, "Želje za sledeću turu", "Koje mesto biste voleli da obiđete?");
    }

    private static Survey CreatePublishedSurvey()
    {
        var survey = CreateDraftSurvey();
        survey.Publish();
        return survey;
    }

    private static Survey CreateClosedSurvey()
    {
        var survey = CreatePublishedSurvey();
        survey.Close();
        return survey;
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Survey_cannot_be_created_without_a_name(string name)
    {
        var creation = () => new Survey(WellKnownUsers.Explorer, name, "Koje mesto biste voleli da obiđete?");

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Survey_cannot_be_created_without_a_description(string description)
    {
        var creation = () => new Survey(WellKnownUsers.Explorer, "Želje za sledeću turu", description);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Draft_survey_can_be_published()
    {
        var survey = CreateDraftSurvey();

        survey.Publish();

        survey.Status.Should().Be(SurveyStatus.Published);
    }

    [Fact]
    public void Closed_survey_can_be_published_again()
    {
        var survey = CreateClosedSurvey();

        survey.Publish();

        survey.Status.Should().Be(SurveyStatus.Published);
    }

    [Fact]
    public void Published_survey_cannot_be_published_again()
    {
        var survey = CreatePublishedSurvey();

        var publishing = () => survey.Publish();

        publishing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_survey_can_be_closed()
    {
        var survey = CreatePublishedSurvey();

        survey.Close();

        survey.Status.Should().Be(SurveyStatus.Closed);
    }

    [Fact]
    public void Draft_survey_cannot_be_closed()
    {
        var survey = CreateDraftSurvey();

        var closing = () => survey.Close();

        closing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Closed_survey_cannot_be_closed_again()
    {
        var survey = CreateClosedSurvey();

        var closing = () => survey.Close();

        closing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Closed_survey_can_be_deleted()
    {
        var survey = CreateClosedSurvey();

        var deletion = () => survey.EnsureCanBeDeleted();

        deletion.Should().NotThrow();
    }

    [Fact]
    public void Draft_survey_cannot_be_deleted()
    {
        var survey = CreateDraftSurvey();

        var deletion = () => survey.EnsureCanBeDeleted();

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_survey_cannot_be_deleted()
    {
        var survey = CreatePublishedSurvey();

        var deletion = () => survey.EnsureCanBeDeleted();

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_survey_accepts_answers()
    {
        var survey = CreatePublishedSurvey();

        var accepting = () => survey.EnsureAcceptsAnswers();

        accepting.Should().NotThrow();
    }

    [Fact]
    public void Draft_survey_does_not_accept_answers()
    {
        var survey = CreateDraftSurvey();

        var accepting = () => survey.EnsureAcceptsAnswers();

        accepting.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(SurveyResults.MinimumAnswersForTourSuggestion - 1, false)]
    [InlineData(SurveyResults.MinimumAnswersForTourSuggestion, true)]
    [InlineData(SurveyResults.MinimumAnswersForTourSuggestion + 1, true)]
    public void Suggestion_is_announced_only_once_the_survey_has_enough_answers(int answerCount, bool expected)
    {
        var survey = CreatePublishedSurvey();

        var isAnnouncedNow = survey.AnnounceSuggestion(answerCount);

        isAnnouncedNow.Should().Be(expected);
        survey.IsSuggestionAnnounced.Should().Be(expected);
    }

    [Fact]
    public void Suggestion_is_not_announced_again_when_the_answer_count_falls_and_rises_back()
    {
        var survey = CreatePublishedSurvey();
        survey.AnnounceSuggestion(SurveyResults.MinimumAnswersForTourSuggestion);
        survey.AnnounceSuggestion(SurveyResults.MinimumAnswersForTourSuggestion - 1);

        var isAnnouncedAgain = survey.AnnounceSuggestion(SurveyResults.MinimumAnswersForTourSuggestion);

        isAnnouncedAgain.Should().BeFalse();
        survey.IsSuggestionAnnounced.Should().BeTrue();
    }

    [Fact]
    public void Closed_survey_does_not_accept_answers()
    {
        var survey = CreateClosedSurvey();

        var accepting = () => survey.EnsureAcceptsAnswers();

        accepting.Should().Throw<DomainException>();
    }
}
