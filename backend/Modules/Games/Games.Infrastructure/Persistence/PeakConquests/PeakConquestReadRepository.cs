using Games.Application.Locations;
using Games.Application.PeakConquestBrowsing;
using Games.Application.PeakConquestManagement;
using Games.Application.PeakConquests;
using Games.Domain.PeakConquestRegistrations;
using Games.Domain.PeakConquests;
using Games.Domain.TimeWindows;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.PeakConquests;

internal sealed class PeakConquestReadRepository : IPeakConquestReadRepository
{
    private readonly GamesDbContext _dbContext;

    public PeakConquestReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<PeakConquestSummaryDto>> GetAllAsync(int page, int pageSize)
    {
        var conquests = _dbContext.PeakConquests
            .OrderBy(conquest => conquest.Name)
            .ThenBy(conquest => conquest.Id);

        var totalCount = await conquests.CountAsync();
        var items = await conquests
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(conquest => new PeakConquestSummaryDto(
                conquest.Id,
                conquest.Name,
                conquest.Difficulty,
                conquest.Status,
                conquest.Challenges.Count,
                conquest.Challenges.Count(challenge => challenge.Content.Location == null)))
            .ToListAsync();

        return new PageResult<PeakConquestSummaryDto>(items, totalCount);
    }

    // The end of a window is computed in memory by TimeWindow, so the rows are loaded first and turned into the DTO after.
    public async Task<PeakConquestDto?> GetByIdAsync(Guid id)
    {
        var row = await _dbContext.PeakConquests
            .Where(conquest => conquest.Id == id)
            .Select(conquest => new PeakConquestRow
            {
                Id = conquest.Id,
                Name = conquest.Name,
                Description = conquest.Description,
                Difficulty = conquest.Difficulty,
                Status = conquest.Status,
                LastChangedAt = conquest.LastChangedAt,
                Challenges = conquest.Challenges
                    .OrderBy(challenge => challenge.Number)
                    .Select(challenge => new PeakChallengeRow
                    {
                        Id = challenge.Id,
                        Number = challenge.Number,
                        Name = challenge.Content.Name,
                        Start = challenge.Content.Window.Start,
                        Duration = challenge.Content.Window.Duration,
                        RequiredParticipants = challenge.Content.RequiredParticipants,
                        RangeInMeters = challenge.Content.RangeInMeters,
                        Xp = challenge.Content.Xp,
                        CompletionMessage = challenge.Content.CompletionMessage,
                        Location = challenge.Content.Location == null
                            ? null
                            : new LocationDto(challenge.Content.Location.Latitude, challenge.Content.Location.Longitude)
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        return row is null ? null : ToDto(row);
    }

    public async Task<PageResult<StoredPublishedPeakConquestSummaryDto>> GetPublishedAsync(
        int page, int pageSize, PeakConquestOrder order, Guid? clubId, List<PeakConquestDifficulty>? availableDifficulties)
    {
        var conquests = _dbContext.PeakConquests.Where(conquest => conquest.Status == PeakConquestStatus.Published);
        if (availableDifficulties is not null)
        {
            conquests = WhereAvailable(conquests, clubId, availableDifficulties);
        }

        var completedRegistrations = CompletedRegistrations();
        var clubRegistrations = ActiveOrCompletedRegistrations(clubId);
        var totalCount = await conquests.CountAsync();
        var items = await Sort(conquests, order)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(conquest => new StoredPublishedPeakConquestSummaryDto(
                conquest.Id,
                conquest.Name,
                conquest.Difficulty,
                conquest.Challenges.Count,
                completedRegistrations.Count(registration => registration.ConquestId == conquest.Id),
                clubRegistrations
                    .Where(registration => registration.ConquestId == conquest.Id)
                    .Select(registration => (PeakConquestRegistrationStatus?)registration.Status)
                    .FirstOrDefault()))
            .ToListAsync();

        return new PageResult<StoredPublishedPeakConquestSummaryDto>(items, totalCount);
    }

    // Keeps the conquests whose state is Available. The same rule as PeakConquestBrowsingQueries.ToState, so change them
    // together. It is here too, because the filter has to run before the rows are counted and split into pages.
    private IQueryable<PeakConquest> WhereAvailable(
        IQueryable<PeakConquest> conquests, Guid? clubId, List<PeakConquestDifficulty> availableDifficulties)
    {
        var clubRegistrations = ActiveOrCompletedRegistrations(clubId);
        return conquests.Where(conquest =>
            availableDifficulties.Contains(conquest.Difficulty)
            && !clubRegistrations.Any(registration => registration.ConquestId == conquest.Id));
    }

    private IQueryable<PeakConquest> Sort(IQueryable<PeakConquest> conquests, PeakConquestOrder order)
    {
        var completedRegistrations = CompletedRegistrations();
        var sorted = order switch
        {
            PeakConquestOrder.MostSolved => conquests
                .OrderByDescending(conquest => completedRegistrations.Count(registration => registration.ConquestId == conquest.Id))
                .ThenBy(conquest => conquest.Name),
            PeakConquestOrder.LeastSolved => conquests
                .OrderBy(conquest => completedRegistrations.Count(registration => registration.ConquestId == conquest.Id))
                .ThenBy(conquest => conquest.Name),
            _ => conquests.OrderBy(conquest => conquest.Name)
        };
        return sorted.ThenBy(conquest => conquest.Id);
    }

    // The unique index allows a club one completed registration for a conquest, so counting them counts the clubs.
    private IQueryable<PeakConquestRegistration> CompletedRegistrations()
    {
        return _dbContext.PeakConquestRegistrations
            .Where(registration => registration.Status == PeakConquestRegistrationStatus.Completed);
    }

    // The same index allows a club only one of these for a conquest.
    private IQueryable<PeakConquestRegistration> ActiveOrCompletedRegistrations(Guid? clubId)
    {
        return _dbContext.PeakConquestRegistrations
            .Where(registration => registration.ClubId == clubId
                && (registration.Status == PeakConquestRegistrationStatus.Active
                    || registration.Status == PeakConquestRegistrationStatus.Completed));
    }

    public async Task<StoredPublishedPeakConquestDto?> GetPublishedByIdAsync(Guid id)
    {
        var row = await _dbContext.PeakConquests
            .Where(conquest => conquest.Id == id && conquest.Status == PeakConquestStatus.Published)
            .Select(conquest => new { conquest.Id, conquest.Name, conquest.Description, conquest.Difficulty })
            .FirstOrDefaultAsync();
        if (row is null)
        {
            return null;
        }

        return new StoredPublishedPeakConquestDto(row.Id, row.Name, row.Description, row.Difficulty, await GetChallengesAsync(id));
    }

    // The completion messages are left out, because players see them only after solving. The end of a window is computed
    // in memory, as above. Every challenge of a conquest that was ever published has a location.
    public async Task<List<PlayerPeakChallengeDto>> GetChallengesAsync(Guid conquestId)
    {
        var rows = await _dbContext.PeakConquests
            .Where(conquest => conquest.Id == conquestId)
            .SelectMany(conquest => conquest.Challenges)
            .OrderBy(challenge => challenge.Number)
            .Select(challenge => new
            {
                challenge.Id,
                challenge.Number,
                challenge.Content.Name,
                challenge.Content.Window.Start,
                challenge.Content.Window.Duration,
                challenge.Content.RequiredParticipants,
                challenge.Content.RangeInMeters,
                challenge.Content.Xp,
                Location = new LocationDto(challenge.Content.Location!.Latitude, challenge.Content.Location.Longitude)
            })
            .ToListAsync();

        return rows
            .Select(row => new PlayerPeakChallengeDto(
                row.Id,
                row.Number,
                row.Name,
                row.Start,
                row.Duration,
                new TimeWindow(row.Start, row.Duration).End(),
                row.RequiredParticipants,
                row.RangeInMeters,
                row.Xp,
                row.Location))
            .ToList();
    }

    private static PeakConquestDto ToDto(PeakConquestRow row)
    {
        return new PeakConquestDto(
            row.Id,
            row.Name,
            row.Description,
            row.Difficulty,
            row.Status,
            row.LastChangedAt,
            row.Challenges.Select(ToDto).ToList());
    }

    private static PeakChallengeDto ToDto(PeakChallengeRow row)
    {
        return new PeakChallengeDto(
            row.Id,
            row.Number,
            row.Name,
            row.Start,
            row.Duration,
            new TimeWindow(row.Start, row.Duration).End(),
            row.RequiredParticipants,
            row.RangeInMeters,
            row.Xp,
            row.CompletionMessage,
            row.Location);
    }

    private sealed class PeakConquestRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string Description { get; init; } = null!;
        public PeakConquestDifficulty Difficulty { get; init; }
        public PeakConquestStatus Status { get; init; }
        public DateTime LastChangedAt { get; init; }
        public List<PeakChallengeRow> Challenges { get; init; } = null!;
    }

    private sealed class PeakChallengeRow
    {
        public Guid Id { get; init; }
        public int Number { get; init; }
        public string Name { get; init; } = null!;
        public TimeOnly Start { get; init; }
        public TimeSpan Duration { get; init; }
        public int RequiredParticipants { get; init; }
        public int RangeInMeters { get; init; }
        public int Xp { get; init; }
        public string CompletionMessage { get; init; } = null!;
        public LocationDto? Location { get; init; }
    }
}
