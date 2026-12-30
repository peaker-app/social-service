using Microsoft.Extensions.Caching.Memory;
using SocialService.Application.Abstractions;
using SocialService.Application.Suggestions;

namespace SocialService.Infrastructure.Suggestions;

internal sealed class CachedSuggestionScorer(SuggestionScorer inner, IMemoryCache cache) : ISuggestionScorer
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public async Task<IReadOnlyList<ScoredCandidate>> ScoreAsync(Guid userId, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(
            $"suggestions:{userId}",
            entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = Lifetime;

                return inner.ScoreAsync(userId, cancellationToken);
            }) ?? [];
}
