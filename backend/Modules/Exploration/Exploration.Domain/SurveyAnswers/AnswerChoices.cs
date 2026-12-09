using Exploration.Domain.Locations;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.SurveyAnswers;

public sealed record AnswerChoices
{
    public List<TourDifficulty> Difficulties { get; private init; }
    public List<string> Tags { get; private init; }
    public Location Location { get; private init; }
    public TransportMode? Transport { get; private init; }

    private AnswerChoices()
    {
        Difficulties = null!;
        Tags = null!;
        Location = null!;
    }

    public AnswerChoices(List<TourDifficulty> difficulties, List<string> tags, Location location, TransportMode? transport)
    {
        if (difficulties.Count == 0)
        {
            throw new DomainException("An answer requires at least one difficulty.");
        }

        var nonEmptyTags = tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).ToList();
        if (nonEmptyTags.Count == 0)
        {
            throw new DomainException("An answer requires at least one tag.");
        }

        var repeatedTag = nonEmptyTags
            .GroupBy(tag => tag, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (repeatedTag is not null)
        {
            throw new DomainException($"The tag \"{repeatedTag.Key}\" is listed more than once.");
        }

        Difficulties = difficulties.Distinct().ToList();
        Tags = nonEmptyTags;
        Location = location;
        Transport = transport;
    }
}
