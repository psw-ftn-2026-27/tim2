using Games.Application.PeakConquestRegistrations;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PeakConquestRegistrations;

internal sealed class PeakConquestRegistrationRepository : IPeakConquestRegistrationRepository
{
    private readonly GamesDbContext _dbContext;

    public PeakConquestRegistrationRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PeakConquestRegistration?> GetByIdAsync(Guid id)
    {
        return _dbContext.PeakConquestRegistrations.FirstOrDefaultAsync(registration => registration.Id == id);
    }

    public Task<List<PeakConquestRegistration>> GetByIdsAsync(List<Guid> ids)
    {
        return _dbContext.PeakConquestRegistrations
            .Where(registration => ids.Contains(registration.Id))
            .ToListAsync();
    }

    // Looks only at Status, like the unique index. Both callers need it for a published conquest, where that is
    // enough; for any other conquest, IsActive tells whether the registration still lasts.
    public Task<PeakConquestRegistration?> GetActiveOrCompletedAsync(Guid conquestId, Guid clubId)
    {
        return _dbContext.PeakConquestRegistrations.FirstOrDefaultAsync(registration =>
            registration.ConquestId == conquestId
            && registration.ClubId == clubId
            && (registration.Status == PeakConquestRegistrationStatus.Active
                || registration.Status == PeakConquestRegistrationStatus.Completed));
    }

    public Task<List<PeakConquestRegistration>> GetAwardedToPlayerSinceAsync(Guid playerId, DateTime since)
    {
        return _dbContext.PeakConquestRegistrations
            .Where(registration => registration.Attempts.Any(attempt =>
                attempt.SolvedAt >= since
                && attempt.Participants.Any(participant => participant.PlayerId == playerId && participant.EarnedXp != null)))
            .ToListAsync();
    }

    public Task<List<Guid>> GetAwardedPlayerIdsAsync(Guid challengeId)
    {
        return _dbContext.PeakConquestRegistrations
            .SelectMany(registration => registration.Attempts)
            .Where(attempt => attempt.ChallengeId == challengeId)
            .SelectMany(attempt => attempt.Participants)
            .Where(participant => participant.EarnedXp != null)
            .Select(participant => participant.PlayerId)
            .ToListAsync();
    }

    // The unique index allows a club one completed registration for a conquest, so no conquest is here twice.
    public Task<List<PeakConquestDifficulty>> GetCompletedDifficultiesAsync(Guid clubId)
    {
        return _dbContext.PeakConquestRegistrations
            .Where(registration => registration.ClubId == clubId && registration.Status == PeakConquestRegistrationStatus.Completed)
            .Join(
                _dbContext.PeakConquests,
                registration => registration.ConquestId,
                conquest => conquest.Id,
                (registration, conquest) => conquest.Difficulty)
            .ToListAsync();
    }

    public Task<bool> ExistsForConquestAsync(Guid conquestId)
    {
        return _dbContext.PeakConquestRegistrations.AnyAsync(registration => registration.ConquestId == conquestId);
    }

    public void Add(PeakConquestRegistration registration)
    {
        _dbContext.PeakConquestRegistrations.Add(registration);
    }
}
