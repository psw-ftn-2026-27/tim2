using AutoMapper;
using Exploration.Application.SurveyManagement;
using Exploration.Application.Tours;
using Exploration.Domain.Surveys;
using Exploration.Domain.Tours;

namespace Exploration.Application;

public sealed class ExplorationMapperProfile : Profile
{
    public ExplorationMapperProfile()
    {
        CreateMap<Tour, TourDto>();
        CreateMap<TransportTime, TransportTimeDto>();
        CreateMap<RecommendedGroupSize, RecommendedGroupSizeDto>();
        CreateMap<Survey, SurveyDto>();
    }
}
