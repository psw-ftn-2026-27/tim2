using Social.Application.Clubs;
using Social.Contracts;

namespace Social.Application;

public sealed class SocialApi : ISocialApi
{
    private readonly IClubRepository _clubRepository;
    private readonly IClubReadRepository _clubReadRepository;

    public SocialApi(IClubRepository clubRepository, IClubReadRepository clubReadRepository)
    {
        _clubRepository = clubRepository;
        _clubReadRepository = clubReadRepository;
    }

    public async Task<ClubSummary?> GetClubAsync(Guid clubId)
    {
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            return null;
        }

        return ToSummary(club.Id, club.Name, club.OwnerId, club.Members.Select(member => member.UserId));
    }

    public async Task<List<ClubSummary>> GetClubsByOwnerAsync(Guid ownerId)
    {
        var clubs = await _clubReadRepository.GetWithMembersByOwnerAsync(ownerId);

        return clubs.Select(club => ToSummary(club.Id, club.Name, club.OwnerId, club.MemberIds)).ToList();
    }

    public async Task<List<ClubSummary>> GetClubsByParticipantAsync(Guid userId)
    {
        var clubs = await _clubReadRepository.GetWithMembersByParticipantAsync(userId);

        return clubs.Select(club => ToSummary(club.Id, club.Name, club.OwnerId, club.MemberIds)).ToList();
    }

    // The owner is not stored among the members, so the owner is added to them here.
    private static ClubSummary ToSummary(Guid clubId, string name, Guid ownerId, IEnumerable<Guid> storedMemberIds)
    {
        return new ClubSummary(clubId, name, ownerId, [ownerId, .. storedMemberIds]);
    }
}
