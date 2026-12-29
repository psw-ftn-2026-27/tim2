using Games.Domain.PeakConquests;

namespace Games.Application.PeakConquestManagement;

public sealed record CreatePeakConquestDto(
    string Name,
    string Description,
    PeakConquestDifficulty Difficulty);
