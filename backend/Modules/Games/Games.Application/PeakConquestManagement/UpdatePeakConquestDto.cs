using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestManagement;

public sealed record UpdatePeakConquestDto(
    string Name,
    string Description,
    PeakConquestDifficulty Difficulty);
