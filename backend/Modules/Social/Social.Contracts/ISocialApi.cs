namespace Social.Contracts;

public interface ISocialApi
{
    // Null when the club does not exist.
    Task<ClubSummary?> GetClubAsync(Guid clubId);

    Task<List<ClubSummary>> GetClubsByOwnerAsync(Guid ownerId);

    // The clubs the user owns or is a member of.
    Task<List<ClubSummary>> GetClubsByParticipantAsync(Guid userId);
}
