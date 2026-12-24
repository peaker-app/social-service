namespace SocialService.Domain.Suggestions;

public interface ISuggestionDismissalRepository
{
    Task AddIfMissingAsync(SuggestionDismissal dismissal, CancellationToken cancellationToken);

    Task<IReadOnlyList<SuggestionDismissal>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken);

    void Remove(SuggestionDismissal dismissal);
}
