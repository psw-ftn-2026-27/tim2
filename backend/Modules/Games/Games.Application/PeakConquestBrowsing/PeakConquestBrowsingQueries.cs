using Games.Application.PeakConquests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.PeakConquestBrowsing;

public sealed class PeakConquestBrowsingQueries
{
    private readonly IPeakConquestReadRepository _conquestReadRepository;
    private readonly IPeakConquestRepository _conquestRepository;

    public PeakConquestBrowsingQueries(IPeakConquestReadRepository conquestReadRepository, IPeakConquestRepository conquestRepository)
    {
        _conquestReadRepository = conquestReadRepository;
        _conquestRepository = conquestRepository;
    }

    public Task<PageResult<PublishedPeakConquestSummaryDto>> GetPublishedAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _conquestReadRepository.GetPublishedAsync(page, pageSize);
    }

    // A conquest that is not published gets the same answer as a missing one. The conquest is loaded because the
    // minimum team size is its own rule.
    public async Task<PublishedPeakConquestDto> GetPublishedByIdAsync(Guid id)
    {
        var conquest = await _conquestRepository.GetPublishedByIdAsync(id);
        var stored = await _conquestReadRepository.GetPublishedByIdAsync(id);
        if (conquest is null || stored is null)
        {
            throw new NotFoundException($"Peak conquest {id} is not available.");
        }

        return new PublishedPeakConquestDto(
            stored.Id,
            stored.Name,
            stored.Description,
            stored.Difficulty,
            conquest.MinimumTeamSize(),
            stored.Challenges);
    }
}
