using Games.Domain.SocialChallengeContents;
using Shared.Domain;

namespace Games.Domain.PeakConquests;

// A social challenge inside a peak conquest. It has no status of its own and changes only through its conquest.
public sealed class PeakChallenge : Entity
{
    public int Number { get; private set; }
    public SocialChallengeContent Content { get; private set; }

    private PeakChallenge()
    {
        Content = null!;
    }

    internal PeakChallenge(SocialChallengeContent content)
        : base(Guid.NewGuid())
    {
        Content = content;
    }

    internal void ChangeContent(SocialChallengeContent content)
    {
        Content = content;
    }

    internal void AssignNumber(int number)
    {
        Number = number;
    }
}
