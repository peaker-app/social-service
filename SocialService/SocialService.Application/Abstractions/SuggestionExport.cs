using SocialService.Application.Suggestions;

namespace SocialService.Application.Abstractions;

public sealed record SuggestionExport(IReadOnlyList<DismissedSuggestionResponse> Dismissed, bool SuggestMe);
