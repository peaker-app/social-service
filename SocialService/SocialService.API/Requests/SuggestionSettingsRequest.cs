using SocialService.Application.Suggestions.UpdateSuggestionSettings;

namespace SocialService.API.Requests;

public sealed record SuggestionSettingsRequest(bool? SuggestMe)
{
    public UpdateSuggestionSettingsCommand ToCommand(Guid userId) => new(userId, SuggestMe);
}
