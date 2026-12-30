using SocialService.Application.Suggestions;
using SocialService.Application.Suggestions.GetSuggestions;

namespace SocialService.API.Requests;

public sealed record SuggestionsQueryRequest(int Size = SuggestionLimits.DefaultSize)
{
    public GetSuggestionsQuery ToQuery(Guid userId) => new(userId, Size);
}
