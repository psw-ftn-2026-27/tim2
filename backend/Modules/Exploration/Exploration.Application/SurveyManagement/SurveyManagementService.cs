using AutoMapper;
using Exploration.Application.SurveyAnswers;
using Exploration.Application.Surveys;
using Exploration.Domain.Surveys;
using Shared.Domain.Exceptions;

namespace Exploration.Application.SurveyManagement;

public sealed class SurveyManagementService
{
    private readonly ISurveyRepository _surveyRepository;
    private readonly ISurveyAnswerRepository _answerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SurveyManagementService(
        ISurveyRepository surveyRepository,
        ISurveyAnswerRepository answerRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _surveyRepository = surveyRepository;
        _answerRepository = answerRepository;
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

        survey.EnsureCanBeDeleted();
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
