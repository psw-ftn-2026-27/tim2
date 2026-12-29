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

    // The aggregate keeps the owner apart from the members, so the owner is added to them here.
    public async Task<ClubSummary?> GetClubAsync(Guid clubId)
    {
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            return null;
        }

        List<Guid> memberIds = [club.OwnerId, .. club.Members.Select(member => member.UserId)];
        return new ClubSummary(club.Id, club.Name, club.OwnerId, memberIds);
    }

    // The list of an owner's clubs does not carry the members, so each club is loaded; an owner has only a few.
    public async Task<List<ClubSummary>> GetClubsByOwnerAsync(Guid ownerId)
    {
        var clubs = new List<ClubSummary>();
        foreach (var ownedClub in await _clubReadRepository.GetByOwnerAsync(ownerId))
        {
            var club = await GetClubAsync(ownedClub.Id);
            if (club is not null)
            {
                clubs.Add(club);
            }
        }
        return clubs;
    }
}
