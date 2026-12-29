using Games.Application.PeakConquests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.PeakConquestManagement;

public sealed class PeakConquestManagementQueries
{
    private readonly IPeakConquestReadRepository _conquestReadRepository;

    public PeakConquestManagementQueries(IPeakConquestReadRepository conquestReadRepository)
    {
        _conquestReadRepository = conquestReadRepository;
    }

    public Task<PageResult<PeakConquestSummaryDto>> GetAllAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _conquestReadRepository.GetAllAsync(page, pageSize);
    }

    public async Task<PeakConquestDto> GetByIdAsync(Guid id)
    {
        var conquest = await _conquestReadRepository.GetByIdAsync(id);
        if (conquest is null)
        {
            throw new NotFoundException($"Peak conquest {id} does not exist.");
        }

        return conquest;
    }
}
