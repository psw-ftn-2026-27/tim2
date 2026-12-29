namespace Games.Domain.PeakConquests;

// Starts from 1, so a request that leaves the difficulty out (0) is rejected instead of being read as Easy.
public enum PeakConquestDifficulty
{
    Easy = 1,
    Medium,
    Hard
}
