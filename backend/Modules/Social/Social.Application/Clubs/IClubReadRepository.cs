using Shared.Domain;

namespace Social.Application.Clubs;

public interface IClubReadRepository
{
    Task<List<ClubDto>> GetByOwnerAsync(Guid ownerId);
    Task<List<ClubWithMembersDto>> GetWithMembersByOwnerAsync(Guid ownerId);
    Task<List<ClubWithMembersDto>> GetWithMembersByParticipantAsync(Guid userId);
    Task<PageResult<ClubDto>> GetAllAsync(int page, int pageSize);
    Task<PageResult<ClubDto>> GetJoinedAsync(Guid userId, int page, int pageSize);
    Task<PageResult<Guid>> GetMemberIdsAsync(Guid clubId, int page, int pageSize);
}
