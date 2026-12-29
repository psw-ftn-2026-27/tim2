using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquests;

public interface IPeakConquestRepository
{
    Task<PeakConquest?> GetByIdAsync(Guid id);
    Task<PeakConquest?> GetPublishedByIdAsync(Guid id);
    void Add(PeakConquest conquest);
    void Remove(PeakConquest conquest);
}
