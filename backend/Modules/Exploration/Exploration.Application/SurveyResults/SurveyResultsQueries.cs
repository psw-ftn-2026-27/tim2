using Exploration.Application.SurveyAnswers;
using Exploration.Application.Surveys;
using Exploration.Domain.SurveyAnswers;
using Shared.Domain.Exceptions;

namespace Exploration.Application.SurveyResults;

// The votes and the most wanted area are derived from all answers at once, so the answers are loaded as aggregates for
// the calculator; the answers shown one by one are projected through the read repository.
public sealed class SurveyResultsQueries
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly ISurveyAnswerRepository _answerRepository;
    private readonly ISurveyAnswerReadRepository _answerReadRepository;
    private readonly SurveyResultsCalculator _resultsCalculator;

    public SurveyResultsQueries(
        ISurveyRepository surveyRepository,
        ISurveyAnswerRepository answerRepository,
        ISurveyAnswerReadRepository answerReadRepository,
        SurveyResultsCalculator resultsCalculator)
    {
        _surveyRepository = surveyRepository;
        _answerRepository = answerRepository;
        _answerReadRepository = answerReadRepository;
        _resultsCalculator = resultsCalculator;
    }

    // Another author's survey is reported as missing, so its existence is not revealed.
    public async Task<SurveyResultsDto> GetAsync(Guid authorId, Guid surveyId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null || survey.AuthorId != authorId)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }

        var answers = await _answerRepository.GetAllBySurveyAsync(surveyId);
        var results = _resultsCalculator.Calculate(answers);
        var shownAnswers = await _answerReadRepository.GetAllBySurveyAsync(surveyId);

        var suggestion = results.SuggestTour();
        return new SurveyResultsDto(
            survey.Name,
            results.AnswerCount,
            results.DifficultyVotes.Select(vote => new DifficultyVoteDto(vote.Difficulty, vote.VoteCount)).ToList(),
            results.TagVotes.Select(vote => new TagVoteDto(vote.Tag, vote.VoteCount)).ToList(),
            results.TransportCounts.Select(count => new TransportCountDto(count.Transport, count.AnswerCount)).ToList(),
            results.WithoutTransportCount,
            results.MostWantedArea is null ? null : ToAreaDto(results.MostWantedArea),
            shownAnswers,
            suggestion is null
                ? null
                : new TourSuggestionDto(suggestion.Difficulty, suggestion.TiedDifficulties, suggestion.Tags, ToAreaDto(suggestion.Area)));
    }

    private static MostWantedAreaDto ToAreaDto(MostWantedArea area)
    {
        return new MostWantedAreaDto(area.Center.Latitude, area.Center.Longitude, MostWantedArea.RadiusInMeters, area.AnswerCount);
    }
}
