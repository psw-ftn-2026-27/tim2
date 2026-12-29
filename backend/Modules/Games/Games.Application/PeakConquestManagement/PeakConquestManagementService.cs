using Games.Application.PeakConquests;
using Games.Domain.PeakConquests;
using Shared.Domain.Exceptions;

namespace Games.Application.PeakConquestManagement;

public sealed class PeakConquestManagementService
{
    private readonly IPeakConquestRepository _conquestRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PeakConquestManagementService(IPeakConquestRepository conquestRepository, IUnitOfWork unitOfWork)
    {
        _conquestRepository = conquestRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(CreatePeakConquestDto dto)
    {
        var conquest = new PeakConquest(dto.Name, dto.Description, dto.Difficulty, DateTime.UtcNow);

        _conquestRepository.Add(conquest);
        await _unitOfWork.SaveChangesAsync();

        return conquest.Id;
    }

    public async Task UpdateAsync(Guid conquestId, UpdatePeakConquestDto dto)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.Update(dto.Name, dto.Description, dto.Difficulty, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid conquestId)
    {
        var conquest = await GetConquestAsync(conquestId);

        conquest.EnsureCanBeDeleted();
        _conquestRepository.Remove(conquest);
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
