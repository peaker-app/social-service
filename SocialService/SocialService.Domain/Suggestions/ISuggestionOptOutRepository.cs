namespace SocialService.Domain.Suggestions;

public interface ISuggestionOptOutRepository
{
    Task<SuggestionOptOut?> GetAsync(Guid userId, CancellationToken cancellationToken);

    void Add(SuggestionOptOut optOut);

    void Remove(SuggestionOptOut optOut);
}
