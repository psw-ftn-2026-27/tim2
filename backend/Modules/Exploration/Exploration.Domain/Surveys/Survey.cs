using Exploration.Domain.SurveyAnswers;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Surveys;

public sealed class Survey : AggregateRoot
{
    public Guid AuthorId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public SurveyStatus Status { get; private set; }
    public bool IsSuggestionAnnounced { get; private set; }

    private Survey()
    {
        Name = null!;
        Description = null!;
    }

    public Survey(Guid authorId, string name, string description)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A survey requires a name.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A survey requires a description.");
        }

        AuthorId = authorId;
        Name = name;
        Description = description;
        Status = SurveyStatus.Draft;
    }

    public void Publish()
    {
        if (Status != SurveyStatus.Draft && Status != SurveyStatus.Closed)
        {
            throw new DomainException("Only a draft or a closed survey can be published.");
        }

        Status = SurveyStatus.Published;
    }

    public void Close()
    {
        if (Status != SurveyStatus.Published)
        {
            throw new DomainException("Only a published survey can be closed.");
        }

        Status = SurveyStatus.Closed;
    }

    public void EnsureAcceptsAnswers()
    {
        if (Status != SurveyStatus.Published)
        {
            throw new DomainException("Only a published survey accepts answers.");
        }
    }

    // Returns whether the author should now be told that a tour can be suggested. They are told at most once per survey
    // (P4), so the survey remembers it even if answers are deleted later.
    public bool AnnounceSuggestion(int answerCount)
    {
        if (IsSuggestionAnnounced || answerCount < SurveyResults.MinimumAnswersForTourSuggestion)
        {
            return false;
        }

        IsSuggestionAnnounced = true;
        return true;
    }

    public void EnsureCanBeDeleted()
    {
        if (Status != SurveyStatus.Closed)
        {
            throw new DomainException("Only a closed survey can be deleted.");
        }
    }
}
