using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Suggestions;

namespace SocialService.Application.Suggestions.GetSuggestions;

internal sealed class GetSuggestionsQueryHandler(ISuggestionScorer scorer, ISuggestionReader reader)
    : IQueryHandler<GetSuggestionsQuery, IReadOnlyList<SuggestionResponse>>
{
    public async Task<Result<IReadOnlyList<SuggestionResponse>>> Handle(
        GetSuggestionsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Size is < 1 or > SuggestionLimits.MaxSize)
        {
            return Result.Failure<IReadOnlyList<SuggestionResponse>>(SuggestionErrors.SizeOutOfRange);
        }

        IReadOnlyList<ScoredCandidate> scored = await scorer.ScoreAsync(query.UserId, cancellationToken);
        IReadOnlyDictionary<Guid, bool> eligible = await reader.PublicityOfEligibleAsync(
            query.UserId,
            scored.Select(candidate => candidate.UserId).ToList(),
            cancellationToken);

        return scored
            .Where(candidate => eligible.ContainsKey(candidate.UserId))
            .Take(query.Size)
            .Select(candidate => ToResponse(candidate, eligible[candidate.UserId]))
            .ToList();
    }

    private static SuggestionResponse ToResponse(ScoredCandidate candidate, bool isPublic) =>
        isPublic
            ? new SuggestionResponse(candidate.UserId, candidate.PeaksInCommon, candidate.SameZone)
            : new SuggestionResponse(candidate.UserId, null, null);
}
