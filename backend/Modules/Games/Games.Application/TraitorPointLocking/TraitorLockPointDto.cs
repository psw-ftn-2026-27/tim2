using Games.Application.QuizLocations;

namespace Games.Application.TraitorPointLocking;

// A point of the game as the traitor sees it. The name and the location stay empty only when the quiz no longer
// exists. MetersToRange is how much closer the traitor must come, 0 within the range, and empty without a saved
// position or without the quiz. LockStartsAt and LockEndsAt belong to the lock that is pending or lasts on the point,
// and IsLocked tells whether it lasts now. RefusalReason is empty when the point can be locked as far as the number
// of locks, the other locks and the end of the task phase go; the range is seen from MetersToRange.
public sealed record TraitorLockPointDto(
    Guid QuizId,
    string? Name,
    QuizLocationDto? Location,
    int? MetersToRange,
    DateTime? LockStartsAt,
    DateTime? LockEndsAt,
    bool IsLocked,
    string? RefusalReason);
