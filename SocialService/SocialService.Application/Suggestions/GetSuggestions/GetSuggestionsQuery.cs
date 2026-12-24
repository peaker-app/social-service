using Common.Application.Messaging;

namespace SocialService.Application.Suggestions.GetSuggestions;

public sealed record GetSuggestionsQuery(Guid UserId, int Size) : IQuery<IReadOnlyList<SuggestionResponse>>;
