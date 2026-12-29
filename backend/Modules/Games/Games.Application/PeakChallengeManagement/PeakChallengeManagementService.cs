using Games.Application.Locations;
using Games.Application.PeakConquests;
using Games.Domain.Locations;
using Games.Domain.PeakConquests;
using Games.Domain.SocialChallengeContents;
using Shared.Domain.Exceptions;

namespace Games.Application.PeakChallengeManagement;

public sealed class PeakChallengeManagementService
{
    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PeakChallengeManagementService(IPeakConquestRepository conquestRepository, IUnitOfWork unitOfWork)
    {
        _conquestRepository = conquestRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task AddAsync(Guid conquestId, PeakChallengeContentDto dto)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.AddChallenge(ToContent(dto), DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UpdateAsync(Guid conquestId, Guid challengeId, PeakChallengeContentDto dto)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.UpdateChallenge(challengeId, ToContent(dto), DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MoveUpAsync(Guid conquestId, Guid challengeId)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.MoveChallengeUp(challengeId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MoveDownAsync(Guid conquestId, Guid challengeId)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.MoveChallengeDown(challengeId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveAsync(Guid conquestId, Guid challengeId)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.RemoveChallenge(challengeId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<PeakConquest> GetConquestAsync(Guid conquestId)
    {
        var conquest = await _conquestRepository.GetByIdAsync(conquestId);
        if (conquest is null)
        {
            throw new NotFoundException($"Peak conquest {conquestId} does not exist.");
        }
        return conquest;
    }

    private static SocialChallengeContent ToContent(PeakChallengeContentDto dto)
    {
        return new SocialChallengeContent(
            dto.Name,
            dto.Start,
            dto.Duration,
            dto.RequiredParticipants,
            dto.RangeInMeters,
            dto.Xp,
            dto.CompletionMessage,
            ToLocation(dto.Location));
    }

    private static Location? ToLocation(LocationDto? location)
    {
        return location is null
            ? null
            : new Location(location.Latitude, location.Longitude);
    }
}
