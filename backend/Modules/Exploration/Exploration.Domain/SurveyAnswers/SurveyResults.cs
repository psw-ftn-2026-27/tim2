namespace Exploration.Domain.SurveyAnswers;

public sealed record SurveyResults(
    int AnswerCount,
    List<DifficultyVote> DifficultyVotes,
    List<TagVote> TagVotes,
    List<TransportCount> TransportCounts,
    int WithoutTransportCount,
    MostWantedArea? MostWantedArea)
{
    public const int MinimumAnswersForTourSuggestion = 5;
    public const int MaximumSuggestedTags = 3;

    // Every answer holds at least one difficulty, one tag and a location, so with enough answers there are votes and
    // a most wanted area to suggest from.
    public TourSuggestion? SuggestTour()
    {
        if (AnswerCount < MinimumAnswersForTourSuggestion || MostWantedArea is null)
        {
            return null;
        }

        var topVoteCount = DifficultyVotes.Max(vote => vote.VoteCount);
        var topDifficulties = DifficultyVotes
            .Where(vote => vote.VoteCount == topVoteCount)
            .Select(vote => vote.Difficulty)
            .Order()
            .ToList();
        var tiedDifficulties = topDifficulties.Count > 1 ? topDifficulties : [];

        // Tags are compared the same way they are counted, regardless of case.
        var tags = TagVotes
            .OrderByDescending(vote => vote.VoteCount)
            .ThenBy(vote => vote.Tag, StringComparer.OrdinalIgnoreCase)
            .Take(MaximumSuggestedTags)
            .Select(vote => vote.Tag)
            .ToList();

        return new TourSuggestion(topDifficulties[0], tiedDifficulties, tags, MostWantedArea);
    }
}
