namespace Social.Contracts;

public interface ISocialApi
{
    // Null when the club does not exist.
    Task<ClubSummary?> GetClubAsync(Guid clubId);

    Task<List<ClubSummary>> GetClubsByOwnerAsync(Guid ownerId);

    // The clubs the user is a member of now, including the ones the user owns.
    Task<List<ClubSummary>> GetClubsByMemberAsync(Guid userId);
}
