using Games.Application.HiddenPoints;
using Games.Application.Locations;
using Games.Application.Questions;
using Games.Application.QuizLocations;
using Games.Application.TreasureHunts;
using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.Questions;
using Games.Domain.QuizLocations;
using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntManagement;

public sealed class TreasureHuntManagementService
{
    private readonly ITreasureHuntRepository _treasureHuntRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TreasureHuntManagementService(ITreasureHuntRepository treasureHuntRepository, IUnitOfWork unitOfWork)
    {
        _treasureHuntRepository = treasureHuntRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(CreateTreasureHuntDto dto)
    {
        var treasureHunt = new TreasureHunt(dto.Name, dto.Description, dto.Xp, ToQuiz(dto.Quiz), ToLocationChallenges(dto.LocationChallenges));

        _treasureHuntRepository.Add(treasureHunt);
        await _unitOfWork.SaveChangesAsync();

        return treasureHunt.Id;
    }

    public async Task UpdateAsync(Guid treasureHuntId, UpdateTreasureHuntDto dto)
    {
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);

        treasureHunt.Update(dto.Name, dto.Description, dto.Xp, ToQuiz(dto.Quiz), ToLocationChallenges(dto.LocationChallenges));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid treasureHuntId)
    {
        var treasureHunt = await GetTreasureHuntAsync(treasureHuntId);

        treasureHunt.EnsureCanBeDeleted();
        _treasureHuntRepository.Remove(treasureHunt);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TreasureHunt> GetTreasureHuntAsync(Guid treasureHuntId)
    {
        var treasureHunt = await _treasureHuntRepository.GetByIdAsync(treasureHuntId);
        if (treasureHunt is null)
        {
            throw new NotFoundException($"Treasure hunt {treasureHuntId} does not exist.");
        }
        return treasureHunt;
    }

    // A missing quiz or location is passed on as null, so the domain rejects it with its own message instead of a crash here.
    private static HuntQuiz ToQuiz(HuntQuizDto? quiz)
    {
        return quiz is null
            ? null!
            : new HuntQuiz(quiz.Name, quiz.Instructions, new QuizQuestions(ToQuestions(quiz.Questions)), ToQuizLocation(quiz.Location));
    }

    private static List<Question> ToQuestions(List<QuestionDto>? questions)
    {
        return (questions ?? [])
            .Select(question => new Question(
                question.Text,
                (question.Options ?? [])
                    .Select(option => new AnswerOption(option.Text, option.IsCorrect))
                    .ToList()))
            .ToList();
    }

    private static QuizLocation ToQuizLocation(QuizLocationDto? location)
    {
        return location is null
            ? null!
            : new QuizLocation(new Location(location.Latitude, location.Longitude), location.RangeInMeters);
    }

    private static List<HuntLocationChallenge> ToLocationChallenges(List<HuntLocationChallengeDto>? challenges)
    {
        return (challenges ?? [])
            .Select(challenge => new HuntLocationChallenge(
                challenge.Name,
                new HiddenPointLayout(ToLocation(challenge.StartLocation), ToHiddenPoints(challenge.HiddenPoints))))
            .ToList();
    }

    private static List<HiddenPoint> ToHiddenPoints(List<HiddenPointDto>? hiddenPoints)
    {
        return (hiddenPoints ?? [])
            .Select(point => new HiddenPoint(point.ImageUrl, ToLocation(point.Location)))
            .ToList();
    }

    private static Location ToLocation(LocationDto? location)
    {
        return location is null ? null! : new Location(location.Latitude, location.Longitude);
    }
}
