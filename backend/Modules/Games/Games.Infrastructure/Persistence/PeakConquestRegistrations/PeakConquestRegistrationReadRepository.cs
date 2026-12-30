using Games.Application.PeakConquestRegistrations;
using Games.Application.RegistrationViewing;
using Games.Domain.PeakConquestRegistrations;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.PeakConquestRegistrations;

internal sealed class PeakConquestRegistrationReadRepository : IPeakConquestRegistrationReadRepository
{
    private readonly GamesDbContext _dbContext;

    public PeakConquestRegistrationReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<StoredRegistrationDto>> GetVisibleToAsync(
        Guid userId, List<Guid> clubIds, List<Guid> ownedClubIds, int page, int pageSize)
    {
        var registrations = _dbContext.PeakConquestRegistrations.Where(registration =>
            clubIds.Contains(registration.ClubId)
            && (ownedClubIds.Contains(registration.ClubId) || registration.ParticipantIds.Contains(userId)));

        var totalCount = await registrations.CountAsync();
        var pageOfRegistrations = registrations
            .OrderByDescending(registration => registration.RegisteredAt)
            .ThenBy(registration => registration.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize);
        var items = await ProjectToDtos(pageOfRegistrations).ToListAsync();

        return new PageResult<StoredRegistrationDto>(items, totalCount);
    }

    public Task<StoredRegistrationDto?> GetByIdAsync(Guid id)
    {
        return ProjectToDtos(_dbContext.PeakConquestRegistrations.Where(registration => registration.Id == id)).FirstOrDefaultAsync();
    }

    public Task<List<Guid>> GetAwardedChallengeIdsAsync(Guid userId, Guid conquestId)
    {
        return _dbContext.PeakConquestRegistrations
            .Where(registration => registration.ConquestId == conquestId)
            .SelectMany(registration => registration.Attempts)
            .Where(attempt => attempt.Participants.Any(participant => participant.PlayerId == userId && participant.EarnedXp != null))
            .Select(attempt => attempt.ChallengeId)
            .ToListAsync();
    }

    // A completed registration is the club's badge for the conquest.
    public Task<List<ClubBadgeDto>> GetClubBadgesAsync(Guid clubId)
    {
        return (from registration in _dbContext.PeakConquestRegistrations
                join conquest in _dbContext.PeakConquests on registration.ConquestId equals conquest.Id
                where registration.ClubId == clubId && registration.Status == PeakConquestRegistrationStatus.Completed
                orderby registration.CompletedAt descending, registration.Id
                select new ClubBadgeDto(conquest.Name, conquest.Difficulty, registration.CompletedAt!.Value))
            .ToListAsync();
    }

    // Sorted here once more, because a join does not have to keep the order of the page.
    private IQueryable<StoredRegistrationDto> ProjectToDtos(IQueryable<PeakConquestRegistration> registrations)
    {
        return from registration in registrations
               join conquest in _dbContext.PeakConquests on registration.ConquestId equals conquest.Id
               orderby registration.RegisteredAt descending, registration.Id
               select new StoredRegistrationDto(
                   registration.Id,
                   registration.ClubId,
                   conquest.Id,
                   conquest.Name,
                   conquest.Difficulty,
                   conquest.Status,
                   registration.RegisteredAt);
    }
}
