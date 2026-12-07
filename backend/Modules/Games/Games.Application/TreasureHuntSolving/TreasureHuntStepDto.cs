namespace Games.Application.TreasureHuntSolving;

// Index 0 is the quiz, which has no photos, and 1 to N are the location challenges.
// ImageUrls holds the photos of the hidden points in their order and stays null while the step is locked.
public sealed record TreasureHuntStepDto(int Index, string Name, TreasureHuntStepState State, List<string>? ImageUrls);
