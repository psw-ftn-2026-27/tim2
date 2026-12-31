using Games.Application.SocialChallengeManagement;
using Games.Application.TraitorGameStatisticsViewing;

namespace Games.Application.SocialChallenges;

public interface ISocialChallengeReadRepository
{
    Task<SocialChallengeDto?> GetByIdAsync(Guid id);
    Task<List<TraitorChallengeNameDto>> GetAllOfferingTraitorAsync();
}
