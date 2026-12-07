using Games.Application.HiddenPoints;
using Games.Application.Locations;
using Games.Application.Questions;
using Games.Application.QuizLocations;
using Games.Application.TreasureHuntManagement;
using Games.Application.TreasureHunts;
using Games.Domain.TreasureHunts;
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

    // The quiz and the location challenges come from the JSON columns of the one row and are mapped to DTOs here.
    public async Task<TreasureHuntDto?> GetByIdAsync(Guid id)
    {
        var row = await _dbContext.TreasureHunts
            .AsNoTracking()
            .Where(treasureHunt => treasureHunt.Id == id)
            .Select(treasureHunt => new TreasureHuntRow
            {
                Id = treasureHunt.Id,
                Name = treasureHunt.Name,
                Description = treasureHunt.Description,
                Xp = treasureHunt.Xp,
                Status = treasureHunt.Status,
                Quiz = treasureHunt.Quiz,
                LocationChallenges = treasureHunt.LocationChallenges.ToList()
            })
            .FirstOrDefaultAsync();

        return row is null
            ? null
            : new TreasureHuntDto(row.Id, row.Name, row.Description, row.Xp, row.Status, ToQuizDto(row.Quiz), ToLocationChallengeDtos(row.LocationChallenges));
    }

    private static HuntQuizDto ToQuizDto(HuntQuiz quiz)
    {
        return new HuntQuizDto(
            quiz.Name,
            quiz.Instructions,
            quiz.Questions.Items
                .Select(question => new QuestionDto(
                    question.Text,
                    question.Options.Select(option => new AnswerOptionDto(option.Text, option.IsCorrect)).ToList()))
                .ToList(),
            new QuizLocationDto(quiz.Location.Location.Latitude, quiz.Location.Location.Longitude, quiz.Location.RangeInMeters));
    }

    // The list keeps the order of the JSON array, so the ordinal numbers stay the same.
    private static List<HuntLocationChallengeDto> ToLocationChallengeDtos(List<HuntLocationChallenge> challenges)
    {
        return challenges
            .Select(challenge => new HuntLocationChallengeDto(
                challenge.Name,
                new LocationDto(challenge.Layout.StartLocation.Latitude, challenge.Layout.StartLocation.Longitude),
                challenge.Layout.HiddenPoints
                    .Select(point => new HiddenPointDto(point.ImageUrl, new LocationDto(point.Location.Latitude, point.Location.Longitude)))
                    .ToList()))
            .ToList();
    }

    private sealed class TreasureHuntRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string Description { get; init; } = null!;
        public int Xp { get; init; }
        public TreasureHuntStatus Status { get; init; }
        public HuntQuiz Quiz { get; init; } = null!;
        public List<HuntLocationChallenge> LocationChallenges { get; init; } = null!;
    }
}
