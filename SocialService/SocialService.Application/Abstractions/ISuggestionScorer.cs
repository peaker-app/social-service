using SocialService.Application.Suggestions;

namespace SocialService.Application.Abstractions;

public interface ISuggestionScorer
{
    Task<IReadOnlyList<ScoredCandidate>> ScoreAsync(Guid userId, CancellationToken cancellationToken);
}
