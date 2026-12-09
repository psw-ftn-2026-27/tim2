namespace Exploration.Domain.SurveyAnswers;

public sealed class SurveyResultsCalculator
{
    // The answers are taken from the earliest given, so a tag spelled in different cases is shown as the earliest
    // answer spelled it, and of two areas holding the same number of answers the one around the earlier answer wins.
    public SurveyResults Calculate(List<SurveyAnswer> answers)
    {
        var orderedAnswers = answers.OrderBy(answer => answer.AnsweredAt).ToList();

        return new SurveyResults(
            orderedAnswers.Count,
            CountDifficultyVotes(orderedAnswers),
            CountTagVotes(orderedAnswers),
            CountTransports(orderedAnswers),
            orderedAnswers.Count(answer => answer.Choices.Transport is null),
            FindMostWantedArea(orderedAnswers));
    }

    private static List<DifficultyVote> CountDifficultyVotes(List<SurveyAnswer> answers)
    {
        return answers
            .SelectMany(answer => answer.Choices.Difficulties)
            .GroupBy(difficulty => difficulty)
            .Select(group => new DifficultyVote(group.Key, group.Count()))
            .OrderByDescending(vote => vote.VoteCount)
            .ThenBy(vote => vote.Difficulty)
            .ToList();
    }

    private static List<TagVote> CountTagVotes(List<SurveyAnswer> answers)
    {
        return answers
            .SelectMany(answer => answer.Choices.Tags)
            .GroupBy(tag => tag, StringComparer.OrdinalIgnoreCase)
            .Select(group => new TagVote(group.Key, group.Count()))
            .OrderByDescending(vote => vote.VoteCount)
            .ThenBy(vote => vote.Tag, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<TransportCount> CountTransports(List<SurveyAnswer> answers)
    {
        return answers
            .Where(answer => answer.Choices.Transport is not null)
            .GroupBy(answer => answer.Choices.Transport!.Value)
            .Select(group => new TransportCount(group.Key, group.Count()))
            .OrderByDescending(count => count.AnswerCount)
            .ThenBy(count => count.Transport)
            .ToList();
    }

    // Every answer is a candidate center. A later candidate replaces the best one only with strictly more answers,
    // so a tie keeps the earlier answer.
    private static MostWantedArea? FindMostWantedArea(List<SurveyAnswer> answers)
    {
        MostWantedArea? mostWanted = null;
        foreach (var candidate in answers)
        {
            var center = candidate.Choices.Location;
            var answerCount = answers.Count(answer => center.DistanceInMetersTo(answer.Choices.Location) <= MostWantedArea.RadiusInMeters);
            if (mostWanted is null || answerCount > mostWanted.AnswerCount)
            {
                mostWanted = new MostWantedArea(center, answerCount);
            }
        }
        return mostWanted;
    }
}
