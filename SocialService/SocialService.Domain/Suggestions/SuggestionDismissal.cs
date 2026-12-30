using Common.Domain.Abstractions;
using Common.Domain.Results;

namespace SocialService.Domain.Suggestions;

public sealed class SuggestionDismissal : AggregateRoot
{
    private SuggestionDismissal()
    {
    }

    private SuggestionDismissal(Guid id, SuggestionDismissalDraft draft) : base(id)
    {
        UserId = draft.UserId;
        DismissedUserId = draft.DismissedUserId;
        DismissedAtUtc = draft.DismissedAtUtc;
    }

    public Guid UserId { get; private set; }

    public Guid DismissedUserId { get; private set; }

    public DateTime DismissedAtUtc { get; private set; }

    public static Result<SuggestionDismissal> Dismiss(SuggestionDismissalDraft draft) =>
        draft.UserId == draft.DismissedUserId
            ? Result.Failure<SuggestionDismissal>(SuggestionErrors.OwnProfile)
            : new SuggestionDismissal(Guid.CreateVersion7(), draft);
}
