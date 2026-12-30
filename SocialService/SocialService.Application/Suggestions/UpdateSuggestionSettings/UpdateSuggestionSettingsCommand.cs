using Common.Application.Messaging;

namespace SocialService.Application.Suggestions.UpdateSuggestionSettings;

public sealed record UpdateSuggestionSettingsCommand(Guid UserId, bool? SuggestMe) : ICommand;
