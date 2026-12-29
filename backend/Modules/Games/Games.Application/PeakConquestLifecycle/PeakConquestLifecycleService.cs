using Games.Application.PeakConquests;
using Games.Domain.PeakConquests;
using Shared.Domain.Exceptions;

namespace Games.Application.PeakConquestLifecycle;

public sealed class PeakConquestLifecycleService
{
    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PeakConquestLifecycleService(IPeakConquestRepository conquestRepository, IUnitOfWork unitOfWork)
    {
        _conquestRepository = conquestRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task PublishAsync(Guid conquestId, PublishPeakConquestDto dto)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.Publish(dto.LastSeenChangeAt);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RetireAsync(Guid conquestId)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.Retire();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveAsync(Guid conquestId)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.Archive();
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
}
