using Games.Application.HiddenPoints;
using Games.Application.Locations;
using Games.Application.Questions;
using Games.Application.QuizLocations;
using Games.Application.TreasureHuntManagement;
using Games.Application.TreasureHunts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.TreasureHunts;

internal sealed class TreasureHuntReadRepository : ITreasureHuntReadRepository
{
    private readonly GamesDbContext _dbContext;

    public TreasureHuntReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The challenge count is the quiz plus the length of the location challenge array, computed in the database.
    public async Task<PageResult<TreasureHuntSummaryDto>> GetAllAsync(int page, int pageSize)
    {
        var treasureHunts = _dbContext.TreasureHunts
            .OrderBy(treasureHunt => treasureHunt.Name)
            .ThenBy(treasureHunt => treasureHunt.Id);

        var totalCount = await treasureHunts.CountAsync();
        var items = await treasureHunts
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(treasureHunt => new TreasureHuntSummaryDto(
                treasureHunt.Id,
                treasureHunt.Name,
                treasureHunt.Status,
                1 + treasureHunt.LocationChallenges.Count))
            .ToListAsync();

        return new PageResult<TreasureHuntSummaryDto>(items, totalCount);
    }

    public Task<TreasureHuntDto?> GetByIdAsync(Guid id)
    {
        return _dbContext.TreasureHunts
            .Where(treasureHunt => treasureHunt.Id == id)
            .Select(treasureHunt => new TreasureHuntDto(
                treasureHunt.Id,
                treasureHunt.Name,
                treasureHunt.Description,
                treasureHunt.Xp,
                treasureHunt.Status,
                new HuntQuizDto(
                    treasureHunt.Quiz.Name,
                    treasureHunt.Quiz.Instructions,
                    treasureHunt.Quiz.Questions.Items
                        .Select(question => new QuestionDto(
                            question.Text,
                            question.Options
                                .Select(option => new AnswerOptionDto(option.Text, option.IsCorrect))
                                .ToList()))
                        .ToList(),
                    new QuizLocationDto(
                        treasureHunt.Quiz.Location.Location.Latitude,
                        treasureHunt.Quiz.Location.Location.Longitude,
                        treasureHunt.Quiz.Location.RangeInMeters)),
                treasureHunt.LocationChallenges
                    .Select(challenge => new HuntLocationChallengeDto(
                        challenge.Name,
                        new LocationDto(challenge.Layout.StartLocation.Latitude, challenge.Layout.StartLocation.Longitude),
                        challenge.Layout.HiddenPoints
                            .Select(point => new HiddenPointDto(point.ImageUrl, new LocationDto(point.Location.Latitude, point.Location.Longitude)))
                            .ToList()))
                    .ToList()))
            .FirstOrDefaultAsync();
    }
}
