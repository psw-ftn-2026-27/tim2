using AutoMapper;
using Exploration.Application.SurveyAnswers;
using Exploration.Application.Surveys;
using Exploration.Application.Tours;
using Exploration.Domain.Surveys;
using Shared.Domain.Exceptions;

namespace Exploration.Application.SurveyManagement;

public sealed class SurveyManagementService
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly ISurveyAnswerRepository _answerRepository;
    private readonly ITourRepository _tourRepository;
    private readonly SurveyRemover _surveyRemover;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SurveyManagementService(
        ISurveyRepository surveyRepository,
        ISurveyAnswerRepository answerRepository,
        ITourRepository tourRepository,
        SurveyRemover surveyRemover,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _surveyRepository = surveyRepository;
        _answerRepository = answerRepository;
        _tourRepository = tourRepository;
        _surveyRemover = surveyRemover;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<SurveyDto> CreateAsync(Guid authorId, CreateSurveyDto dto)
    {
        var survey = new Survey(authorId, dto.Name, dto.Description);

        _surveyRepository.Add(survey);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<SurveyDto>(survey);
    }

    public async Task PublishAsync(Guid surveyId, Guid authorId)
    {
        var survey = await GetOwnedSurveyAsync(surveyId, authorId);

        survey.Publish();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CloseAsync(Guid surveyId, Guid authorId)
    {
        var survey = await GetOwnedSurveyAsync(surveyId, authorId);

        survey.Close();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid surveyId, Guid authorId)
    {
        var survey = await GetOwnedSurveyAsync(surveyId, authorId);

        var toursFromSurvey = await _tourRepository.GetAllBySourceSurveyAsync(surveyId);
        _surveyRemover.EnsureCanBeDeleted(survey, toursFromSurvey);
        var answers = await _answerRepository.GetAllBySurveyAsync(surveyId);
        _answerRepository.RemoveRange(answers);
        _surveyRepository.Remove(survey);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Survey> GetOwnedSurveyAsync(Guid surveyId, Guid authorId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null || survey.AuthorId != authorId)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
        return survey;
    }
}
