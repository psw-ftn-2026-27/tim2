using AutoMapper;
using Exploration.Application.Surveys;
using Exploration.Application.Tours;
using Exploration.Domain.SearchZones;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourAuthoring;

public sealed class TourAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly ISurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public TourAuthoringService(ITourRepository tourRepository, ISurveyRepository surveyRepository, IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _tourRepository = tourRepository;
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<TourDto> CreateAsync(Guid authorId, CreateTourDto dto)
    {
        if (dto.SourceSurveyId is not null)
        {
            await EnsureOwnedSurveyExistsAsync(dto.SourceSurveyId.Value, authorId);
        }

        var sourceZone = dto.SourceZone is null ? null : new SearchZone(dto.SourceZone.Row, dto.SourceZone.Column);
        var tour = new Tour(authorId, dto.Name, dto.Description, dto.Difficulty, dto.Tags, dto.SourceSurveyId, sourceZone);
        if (dto.RecommendedGroupSize is not null)
        {
            tour.ChangeRecommendedGroupSize(dto.RecommendedGroupSize.Min, dto.RecommendedGroupSize.Max);
        }
        if (dto.Price != 0)
        {
            tour.ChangePrice(dto.Price);
        }

        _tourRepository.Add(tour);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<TourDto>(tour);
    }

    public async Task AddTransportTimeAsync(Guid tourId, Guid authorId, TransportTimeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.AddTransportTime(dto.Transport, dto.Minutes);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeRecommendedGroupSizeAsync(Guid tourId, Guid authorId, RecommendedGroupSizeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.ChangeRecommendedGroupSize(dto.Min, dto.Max);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangePriceAsync(Guid tourId, Guid authorId, TourPriceDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.ChangePrice(dto.Price);
        await _unitOfWork.SaveChangesAsync();
    }

    // Another author's survey is reported as missing, so its existence is not revealed.
    private async Task EnsureOwnedSurveyExistsAsync(Guid surveyId, Guid authorId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null || survey.AuthorId != authorId)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
