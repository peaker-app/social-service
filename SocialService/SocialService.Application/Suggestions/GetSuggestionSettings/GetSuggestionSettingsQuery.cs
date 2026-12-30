using Common.Application.Messaging;

namespace SocialService.Application.Suggestions.GetSuggestionSettings;

public sealed record GetSuggestionSettingsQuery(Guid UserId) : IQuery<SuggestionSettingsResponse>;
