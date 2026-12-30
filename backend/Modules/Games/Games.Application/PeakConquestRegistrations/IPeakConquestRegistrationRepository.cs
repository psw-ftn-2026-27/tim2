using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestRegistrations;

public interface IPeakConquestRegistrationRepository
{
    Task<PeakConquestRegistration?> GetByIdAsync(Guid id);
    Task<List<PeakConquestRegistration>> GetByIdsAsync(List<Guid> ids);
    Task<PeakConquestRegistration?> GetActiveOrCompletedAsync(Guid conquestId, Guid clubId);

    // The registrations with a challenge solved since then for which the player got XP.
    Task<List<PeakConquestRegistration>> GetAwardedToPlayerSinceAsync(Guid playerId, DateTime since);

    // The players who already got the XP of the challenge, in any registration of any club.
    Task<List<Guid>> GetAwardedPlayerIdsAsync(Guid challengeId);

    // The difficulty of every conquest the club has completed, one for each conquest. A retired or archived conquest
    // counts too.
    Task<List<PeakConquestDifficulty>> GetCompletedDifficultiesAsync(Guid clubId);
    Task<bool> ExistsForConquestAsync(Guid conquestId);
    void Add(PeakConquestRegistration registration);
}
